using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Saga.Launcher;

// The installed Inno uninstaller calls this mode before removing its application files.
// It never starts the normal launcher, updater, game, or a shell command.
internal static class UninstallFlow
{
    internal static string ArgumentsFor(PlayerSettings settings)
    {
        string context = string.IsNullOrWhiteSpace(settings.GameRoot)
            ? "/SAGANOGAME=1"
            : "/SAGAGAMEROOT=" + Convert.ToBase64String(Encoding.UTF8.GetBytes(settings.GameRoot));
        return context + " /SAGALANGUAGE=" + Localizer.Normalize(settings.Language);
    }

    internal static int Run(string[] args)
    {
        try
        {
            var request = UninstallRequest.Parse(args);
            Localizer.Apply(request.Language);
            if (request.ParentProcessId is int parent &&
                !PortableUninstaller.WaitForLauncherExit(parent, request.ParentStartTicks!.Value))
            {
                MessageBox.Show(Localizer.T("UninstallCloseLauncher"), "L2 SAGA CLUB");
                return 2;
            }
            // The same mutex also prevents a new updater from opening while files are removed.
            using var instance = new Mutex(true, "Local\\L2SagaClub.Launcher", out bool created);
            if (!created)
            {
                MessageBox.Show(Localizer.T("UninstallCloseLauncher"), "L2 SAGA CLUB");
                return 2;
            }
            var dialog = new UninstallDialog(request, false);
            dialog.ShowDialog();
            return dialog.Completed ? 0 : 1;
        }
        catch (Exception)
        {
            MessageBox.Show(Localizer.T("UninstallFailed"), "L2 SAGA CLUB", MessageBoxButton.OK, MessageBoxImage.Error);
            return 3;
        }
    }

    internal static void Preview(string output, string? language)
    {
        Localizer.Apply(language);
        var dialog = new UninstallDialog(new UninstallRequest(@"C:\L2SagaClub", false, Localizer.CurrentLanguage), true);
        dialog.Loaded += async (_, _) =>
        {
            await Task.Delay(300);
            dialog.UpdateLayout();
            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)dialog.ActualWidth,
                (int)dialog.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(dialog);
            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using (var file = File.Create(output)) encoder.Save(file);
            dialog.Close();
        };
        dialog.ShowDialog();
    }
}

internal sealed class UninstallRequest
{
    internal string? GameRoot { get; }
    internal bool NoGame { get; }
    internal string Language { get; }
    internal int? ParentProcessId { get; }
    internal long? ParentStartTicks { get; }
    internal bool Portable => ParentProcessId.HasValue;

    internal UninstallRequest(string? root, bool noGame, string language, int? parentProcessId = null, long? parentStartTicks = null)
    { GameRoot = root; NoGame = noGame; Language = language; ParentProcessId = parentProcessId; ParentStartTicks = parentStartTicks; }

    internal static UninstallRequest Parse(string[] args)
    {
        string? root = null;
        string language = "en";
        bool noGame = false;
        int? parentProcessId = null;
        long? parentStartTicks = null;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string argument in args.Where(a => a.StartsWith("--", StringComparison.Ordinal)))
            if (!seen.Add(argument)) throw new ArgumentException("Duplicate uninstall option.");
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--uninstall-game": break;
                case "--no-game": noGame = true; break;
                case "--language":
                    if (++i >= args.Length || !new[] { "en", "pt-BR", "es", "ru" }.Contains(args[i]))
                        throw new ArgumentException("Invalid uninstall language.");
                    language = args[i]; break;
                case "--game-root-base64":
                    if (++i >= args.Length) throw new ArgumentException("Missing game folder.");
                    root = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(args[i]));
                    if (string.IsNullOrWhiteSpace(root) || root.Length > 32700 || root.IndexOf('\0') >= 0 ||
                        !Path.IsPathRooted(root) || (Path.GetPathRoot(root) ?? "").Length != 3)
                        throw new ArgumentException("Invalid game folder.");
                    break;
                case "--wait-for-launcher":
                    if (++i >= args.Length || !int.TryParse(args[i], NumberStyles.None, CultureInfo.InvariantCulture, out int parent) || parent <= 0)
                        throw new ArgumentException("Invalid launcher process.");
                    parentProcessId = parent; break;
                case "--launcher-start-ticks":
                    if (++i >= args.Length || !long.TryParse(args[i], NumberStyles.None, CultureInfo.InvariantCulture, out long ticks) || ticks <= 0 || ticks > DateTime.MaxValue.Ticks)
                        throw new ArgumentException("Invalid launcher creation time.");
                    parentStartTicks = ticks; break;
                default: throw new ArgumentException("Unknown uninstall option.");
            }
        }
        if (!seen.Contains("--uninstall-game") || (root is not null && noGame))
            throw new ArgumentException("Ambiguous uninstall context.");
        if (parentProcessId.HasValue != parentStartTicks.HasValue || (parentProcessId.HasValue && (root is null || noGame)))
            throw new ArgumentException("Incomplete portable uninstall context.");
        return new UninstallRequest(root, noGame, language, parentProcessId, parentStartTicks);
    }
}

internal sealed class UninstallDialog : Window
{
    readonly bool preview, portable;
    readonly TextBlock folder = new(), feedback = new();
    readonly CheckBox noGame = new(), acknowledge = new();
    readonly Button choose = new(), remove = new(), cancel = new();
    readonly ProgressBar progress = new();
    string? gameRoot;
    bool working;
    internal bool Completed { get; private set; }

    internal UninstallDialog(UninstallRequest request, bool preview)
    {
        this.preview = preview;
        portable = request.Portable;
        gameRoot = request.GameRoot is null ? null : GameFolder.Normalize(request.GameRoot);
        Title = "L2 SAGA CLUB — " + Localizer.T("UninstallTitle");
        Width = Math.Min(660, SystemParameters.WorkArea.Width - 32);
        MaxHeight = SystemParameters.WorkArea.Height - 32;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(25, 27, 23));
        Foreground = Brushes.White;
        FontFamily = (FontFamily)Application.Current.FindResource("SagaTextFont");
        FontSize = 13;
        Closing += (_, e) => { if (working) e.Cancel = true; };

        var panel = new StackPanel { Margin = new Thickness(28) };
        panel.Children.Add(Label(Localizer.T("UninstallTitle"), 23, heading: true));
        panel.Children.Add(Label(Localizer.T("UninstallConfirmHelp")));
        panel.Children.Add(Label(Localizer.T("GameFolderHeading"), 11, heading: true));
        folder.TextWrapping = TextWrapping.Wrap;
        // Preserve the exact spelling of the destructive target, unlike decorative labels.
        folder.FontFamily = (FontFamily)Application.Current.FindResource("SagaTextFont");
        folder.FontSize = 14;
        var pathBox = new Border { Background = new SolidColorBrush(Color.FromRgb(16, 18, 15)),
            CornerRadius = new CornerRadius(8), Padding = new Thickness(14), Child = folder, Margin = new Thickness(0, 0, 0, 12) };
        panel.Children.Add(pathBox);
        choose.Content = Localizer.T("UninstallChooseFolder");
        choose.HorizontalAlignment = HorizontalAlignment.Left;
        choose.Margin = new Thickness(0, 0, 0, 14);
        choose.Click += Choose_Click;
        // A portable helper removes precisely the client it was copied from;
        // changing folders would leave its original launcher behind.
        choose.Visibility = request.Portable ? Visibility.Collapsed : Visibility.Visible;
        panel.Children.Add(choose);

        noGame.Content = Label(Localizer.T("UninstallNoGame"));
        noGame.Foreground = Foreground;
        noGame.IsChecked = request.NoGame;
        // A known installation cannot be silently skipped. Windows Apps may have no user context.
        noGame.Visibility = request.GameRoot is null ? Visibility.Visible : Visibility.Collapsed;
        noGame.Checked += (_, _) => RefreshSelection();
        noGame.Unchecked += (_, _) => RefreshSelection();
        panel.Children.Add(noGame);
        acknowledge.Foreground = Foreground;
        acknowledge.Margin = new Thickness(0, 8, 0, 8);
        acknowledge.Checked += (_, _) => RefreshButtons();
        acknowledge.Unchecked += (_, _) => RefreshButtons();
        panel.Children.Add(acknowledge);

        feedback.TextWrapping = TextWrapping.Wrap;
        feedback.Foreground = new SolidColorBrush(Color.FromRgb(228, 199, 125));
        feedback.Margin = new Thickness(0, 4, 0, 12);
        panel.Children.Add(feedback);
        progress.Height = 6;
        progress.Margin = new Thickness(0, 0, 0, 16);
        progress.Visibility = Visibility.Collapsed;
        panel.Children.Add(progress);

        var buttons = new Grid();
        buttons.ColumnDefinitions.Add(new ColumnDefinition());
        buttons.ColumnDefinitions.Add(new ColumnDefinition());
        cancel.Content = Localizer.T("UninstallCancel");
        cancel.IsCancel = true;
        cancel.Margin = new Thickness(0, 0, 10, 0);
        cancel.Click += (_, _) => Close();
        buttons.Children.Add(cancel);
        remove.Content = new TextBlock { Text = Localizer.T("UninstallAction"), TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center };
        remove.Background = new SolidColorBrush(Color.FromRgb(79, 37, 32));
        remove.BorderBrush = new SolidColorBrush(Color.FromRgb(164, 93, 77));
        remove.Click += Remove_Click;
        Grid.SetColumn(remove, 1);
        buttons.Children.Add(remove);
        panel.Children.Add(buttons);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        System.Windows.Automation.AutomationProperties.SetName(remove, Localizer.T("UninstallAction"));
        RefreshSelection();
    }

    static TextBlock Label(string text, double size = 13, bool heading = false) => new()
    {
        Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
        FontFamily = (FontFamily)Application.Current.FindResource(heading ? "SagaHeadingFont" : "SagaTextFont"),
        Margin = new Thickness(0, 0, 0, 12)
    };

    void RefreshSelection()
    {
        acknowledge.IsChecked = false;
        bool empty = noGame.IsChecked == true;
        folder.Text = empty ? Localizer.T("UninstallNoGameHelp") : gameRoot ?? Localizer.T("UninstallUnknownFolder");
        acknowledge.Content = Label(Localizer.T(empty ? "UninstallConfirmNoGame" : "UninstallAcknowledgement"));
        feedback.Text = preview ? Localizer.T("UninstallPreview") : "";
        RefreshButtons();
    }

    void RefreshButtons()
    {
        choose.IsEnabled = !working && noGame.IsChecked != true;
        noGame.IsEnabled = !working;
        acknowledge.IsEnabled = !working;
        cancel.IsEnabled = !working;
        remove.IsEnabled = !working && acknowledge.IsChecked == true &&
            (noGame.IsChecked == true || !string.IsNullOrWhiteSpace(gameRoot));
    }

    void Choose_Click(object sender, RoutedEventArgs e)
    {
        if (preview) return;
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        { Description = Localizer.T("UninstallSelectFolder"), ShowNewFolderButton = false };
        if (Directory.Exists(gameRoot)) dialog.SelectedPath = gameRoot;
        if (dialog.ShowDialog(new WindowOwner(this)) != System.Windows.Forms.DialogResult.OK) return;
        if (string.IsNullOrWhiteSpace(dialog.SelectedPath)) return;
        gameRoot = GameFolder.Normalize(dialog.SelectedPath!);
        RefreshSelection();
    }

    async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (working || acknowledge.IsChecked != true) return;
        if (preview) { feedback.Text = Localizer.T("UninstallPreview"); return; }
        working = true;
        RefreshButtons();
        feedback.Text = Localizer.T("UninstallPreparing");
        progress.Visibility = Visibility.Visible;
        progress.IsIndeterminate = true;
        try
        {
            if (noGame.IsChecked != true)
            {
                if (string.IsNullOrWhiteSpace(gameRoot)) throw new InvalidDataException();
                string root = GameFolder.Normalize(gameRoot!);
                string drive = Path.GetPathRoot(root) ?? "";
                if (!Directory.Exists(drive))
                    throw new UninstallDisplayException("UninstallDriveUnavailable");
                bool exists;
                try
                {
                    exists = (File.GetAttributes(root) & FileAttributes.Directory) != 0;
                    if (!exists) throw new InvalidDataException();
                }
                catch (DirectoryNotFoundException) { exists = false; }
                catch (FileNotFoundException) { exists = false; }
                if (exists)
                {
                    var plan = await Task.Run(() => GameUninstaller.Prepare(root, AppContext.BaseDirectory));
                    EnsureGameClosed(root);
                    progress.IsIndeterminate = false;
                    var updates = new Progress<Tuple<int, int>>(p =>
                    {
                        progress.Maximum = Math.Max(1, p.Item2);
                        progress.Value = p.Item1;
                        feedback.Text = Localizer.T("UninstallProgress", p.Item1, p.Item2);
                    });
                    await Task.Run(() => GameUninstaller.Delete(plan, (done, total) =>
                        ((IProgress<Tuple<int, int>>)updates).Report(Tuple.Create(done, total))));
                }
                else if (MessageBox.Show(this, Localizer.T("UninstallMissingFolder"), Title,
                    MessageBoxButton.OKCancel, MessageBoxImage.Information, MessageBoxResult.Cancel) != MessageBoxResult.OK)
                    return;
            }
            Completed = true;
        }
        catch (UninstallDisplayException ex) { feedback.Text = Localizer.T(ex.Key); }
        catch (GameUninstallException ex)
        {
            bool invalid = ex.Code == GameUninstallError.InvalidPath || ex.Code == GameUninstallError.ProtectedPath ||
                ex.Code == GameUninstallError.ReparsePoint || ex.Code == GameUninstallError.NotRecognizedGame;
            feedback.Text = Localizer.T(portable && ex.Code == GameUninstallError.NotRecognizedGame
                ? "UninstallPortableRepairFirst" : invalid ? "UninstallInvalidFolder" : "UninstallFailed");
        }
        catch (Exception) { feedback.Text = Localizer.T("UninstallFailed"); }
        finally
        {
            working = false;
            progress.IsIndeterminate = false;
            acknowledge.IsChecked = false;
            RefreshButtons();
            if (Completed) Close();
        }
    }

    static void EnsureGameClosed(string root)
    {
        var config = new LauncherConfig(Path.Combine(AppContext.BaseDirectory, "launcher.ini"));
        string relative = config.Get("Game.Executable", "system/l2.exe").Replace('/', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(relative)) throw new InvalidDataException();
        string target = Path.GetFullPath(Path.Combine(root, relative));
        if (!target.StartsWith(root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) ||
            !target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
        foreach (string executable in new[] { Path.Combine(root, "system", "l2.exe"), target }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var state = GameProcessDetector.Check(executable);
            if (state != GameProcessState.NotRunning)
                throw new UninstallDisplayException(state == GameProcessState.Running ? "UninstallCloseGame" : "GameProcessUnknown");
        }
    }

    sealed class UninstallDisplayException : Exception
    {
        internal string Key { get; }
        internal UninstallDisplayException(string key) { Key = key; }
    }

    sealed class WindowOwner : System.Windows.Forms.IWin32Window
    {
        public IntPtr Handle { get; }
        internal WindowOwner(Window window) { Handle = new System.Windows.Interop.WindowInteropHelper(window).Handle; }
    }
}
