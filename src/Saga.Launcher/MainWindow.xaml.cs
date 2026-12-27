using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Saga.Updater;

namespace Saga.Launcher;
public partial class MainWindow : Window
{
    static readonly string ReleaseVersion = typeof(App).Assembly.GetName().Version.ToString(3);
    readonly LauncherConfig config = new(Path.Combine(AppContext.BaseDirectory, "launcher.ini"));
    readonly PlayerSettings settings;
    readonly bool preview;
    readonly DiagnosticLog diagnostics = new(PlayerSettings.DataDirectory);
    readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };
    readonly Stopwatch transferClock = new();
    // Keep filesystem policy separate from the UI; integration checks substitute scratch-only delegates.
    Func<long, string> createGameFolder = AutomaticGameFolder.Create;
    Func<long, bool, string?> chooseGameDrive;
    Action<string, long> ensureGameSpace = AutomaticGameFolder.EnsureSpace;
    string cacheDirectory = Path.Combine(PlayerSettings.DataDirectory, "cache");
    CancellationTokenSource? operation;
    bool busy, closeAfterCancel, initializing = true, gameVerified;
    DateTime lastProgress;
    string headingKey = "WelcomeHeading", statusKey = "PrepareJourney", detailKey = "ChooseFolderHint";
    UpdateProgress? currentProgress;
    int? verifiedCount;

    public MainWindow(bool isPreview = false, string? languageOverride = null)
    {
        preview = isPreview;
        chooseGameDrive = (required, insufficientSpace) =>
        {
            var dialog = new DriveSelectionDialog(this, required, insufficientSpace);
            return dialog.ShowDialog() == true ? dialog.SelectedPath : null;
        };
        settings = preview ? new PlayerSettings() : PlayerSettings.Load();
        settings.Language = Localizer.Normalize(languageOverride ?? settings.Language);
        Localizer.Apply(settings.Language);
        InitializeComponent();
        if (!preview)
        {
            double scale = Math.Min(1, Math.Min((SystemParameters.WorkArea.Width - 24) / Width, (SystemParameters.WorkArea.Height - 24) / Height));
            Width *= scale; Height *= scale;
        }
        ChronicleLabel.Text = Spaced(config.Get("Server.Chronicle", "INTERLUDE"));
        Title = Localizer.Display(config.Get("Server.Name", "L2 Saga Club"));
        VersionLabel.Text = "v" + ReleaseVersion;
        http.DefaultRequestHeaders.UserAgent.ParseAdd("L2SagaClubLauncher/" + ReleaseVersion);
        foreach (ComboBoxItem item in LanguageSelector.Items)
            if (string.Equals(item.Tag as string, settings.Language, StringComparison.Ordinal)) LanguageSelector.SelectedItem = item;
        ApplyLanguage();
        RefreshFolder();
        if (!string.IsNullOrWhiteSpace(settings.GameRoot) && config.HasFeed)
            SetStatus("WelcomeHeading", "AlmostReady", "CheckBeforePlay");
        Loaded += async (_, _) =>
        {
            initializing = false;
            if (preview) return;
            RecordDiagnostic("launcher-start", new { Version = ReleaseVersion, ProcessBits = IntPtr.Size * 8, settings.IsBundledClient });
            if (settings.IsBundledClient)
            {
                try { settings.Save(); }
                catch (Exception ex) { ShowMessage("FolderSaveError", ex); return; }
            }
            if (Directory.Exists(settings.GameRoot) && config.CanCheckOnStartup(AppContext.BaseDirectory))
                await UpdateAsync(false, false);
        };
        Closing += OnClosing;
        Closed += (_, _) => http.Dispose();
    }

    void ApplyLanguage()
    {
        Localizer.Apply(settings.Language);
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(Localizer.Culture.IetfLanguageTag);
        LocalizePortal();
        RefreshFolder(updateStatus: false);
        SetBusy(busy);
    }

    void Language_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || !IsLoaded || LanguageSelector.SelectedItem is not ComboBoxItem item) return;
        settings.Language = Localizer.Normalize(item.Tag as string);
        ApplyLanguage();
        if (!preview)
        {
            try { settings.Save(); }
            catch (Exception ex) { ShowMessage("LanguageSaveError", ex); }
        }
    }

    void RefreshFolder(bool updateStatus = true)
    {
        bool selected = !string.IsNullOrWhiteSpace(settings.GameRoot);
        SettingsFolder.Text = selected ? Localizer.Display(settings.GameRoot) : Localizer.T("NoneFolder");
        OpenGameFolderButton.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
        PlayLabel.Text = Localizer.T(gameVerified ? "Play" : selected ? "ContinueDownload" : "Start");
        System.Windows.Automation.AutomationProperties.SetName(PlayButton, PlayLabel.Text);
        FirstFolderButton.Visibility = selected ? Visibility.Collapsed : Visibility.Visible;
        CheckButton.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
        QuickCheck.Visibility = selected && !busy ? Visibility.Visible : Visibility.Collapsed;
        QuickOpen.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
        MoreButton.IsEnabled = !busy || selected;
        if (selected && !config.HasFeed)
        {
            if (updateStatus && !busy) SetStatus("WelcomeHeading", "FeedPendingStatus", "FeedPendingDetail");
            try { OfflineButton.Visibility = File.Exists(GameExe()) ? Visibility.Visible : Visibility.Collapsed; }
            catch { OfflineButton.Visibility = Visibility.Collapsed; }
        }
    }

    void SetStatus(string heading, string status, string detail)
    {
        headingKey = heading; statusKey = status; detailKey = detail; currentProgress = null;
        DetailText.ToolTip = null;
        RenderStatus();
    }

    void RenderStatus()
    {
        bool failed = headingKey is "UpdateFailed" or "UpdateInterrupted" ||
            detailKey is "MissingExecutableDetail" or "FeedPendingDetail";
        bool ready = gameVerified && headingKey == "FilesUpdated" && !busy;
        StateDot.Fill = failed ? Brushes.LightSalmon : ready ? new SolidColorBrush(Color.FromRgb(143,196,137)) : (Brush)FindResource("Accent");
        FolderTools.Visibility = busy || failed ? Visibility.Collapsed : Visibility.Visible;
        StatusPanel.Visibility = busy || failed ? Visibility.Visible : Visibility.Collapsed;
        StatusText.Foreground = failed ? Brushes.LightSalmon : (Brush)FindResource("TextPrimary");
        DetailText.TextWrapping = busy ? TextWrapping.NoWrap : TextWrapping.Wrap;
        PercentText.Text = SpeedText.Text = VolumeText.Text = "";
        FileProgress.Visibility = Visibility.Collapsed;
        if (currentProgress is not null && busy && !closeAfterCancel) RenderProgress(currentProgress);
        else
        {
            StatusText.Text = Localizer.T(closeAfterCancel && busy ? "ClosingSafe" : statusKey);
            DetailText.Text = Localizer.T(detailKey);
            DetailText.ToolTip = DetailText.Text;
            StatusText.ToolTip = StatusText.Text;
            ProgressCaption.Text = ready ? PortalContent.Label("state") : busy ? PortalContent.Label("updating") :
                failed ? PortalContent.Label(headingKey == "UpdateInterrupted" ? "interrupted" : "error") :
                string.IsNullOrWhiteSpace(settings.GameRoot) ? PortalContent.Label("first") : PortalContent.Label("verify");
            Summary.ToolTip = verifiedCount is int count ? Localizer.T("FilesCheckedCount", count) : DetailText.Text;
        }
    }

    string GameExe()
    {
        if (string.IsNullOrWhiteSpace(settings.GameRoot)) return "";
        string root = Path.GetFullPath(settings.GameRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string relative = config.Get("Game.Executable", "system/l2.exe").Replace('/', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(relative)) throw new InvalidDataException(Localizer.T("InvalidExecutableRelative"));
        string target = Path.GetFullPath(Path.Combine(root, relative));
        if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(Localizer.T("InvalidExecutablePath"));
        return target;
    }

    bool SelectFolder()
    {
        if (busy) return false;
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = Localizer.T("SelectFolderTitle"),
            ShowNewFolderButton = true
        };
        if (Directory.Exists(settings.GameRoot)) dialog.SelectedPath = settings.GameRoot;
        if (dialog.ShowDialog(new DialogOwner(this)) != System.Windows.Forms.DialogResult.OK) return false;
        string selected;
        try
        {
            selected = GameFolder.Normalize(dialog.SelectedPath);
            if (Path.GetFileName(selected).Equals("system", StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(selected, "l2.exe"))) selected = GameFolder.Normalize(Directory.GetParent(selected)!.FullName);
            if (GameFolder.IsRoot(selected)) { ShowMessage("ChooseSubfolder"); return false; }
            if (selected.Equals(GameFolder.Normalize(AppContext.BaseDirectory), StringComparison.OrdinalIgnoreCase) && !settings.IsBundledRoot(selected))
            { ShowMessage("SeparateGameFolder"); return false; }
            GameFolder.EnsureWritable(selected);
        }
        catch (Exception ex) { ShowMessage("WriteFolderError", ex); return false; }
        string previousRoot = settings.GameRoot;
        settings.GameRoot = selected;
        try { if (!preview) settings.Save(); }
        catch (Exception ex)
        {
            settings.GameRoot = previousRoot;
            ShowMessage("FolderSaveError", ex);
            return false;
        }
        verifiedCount = null;
        gameVerified = false;
        RefreshFolder();
        SetSettings(false);
        SetStatus("WelcomeHeading", "AlmostReady", "CheckBeforePlay");
        return true;
    }

    async Task UpdateAsync(bool fullVerify, bool playAfter)
    {
        if (busy) return;
        if (!config.HasFeed) { RefreshFolder(); SetSettings(true); return; }
        busy = true; closeAfterCancel = false; verifiedCount = null;
        operation = new CancellationTokenSource();
        operation.CancelAfter(TimeSpan.FromHours(12));
        SetBusy(true); OfflineButton.Visibility = Visibility.Collapsed;
        SetStatus(fullVerify ? "FullVerification" : "PreparingJourney", "CheckingFiles", "CheckingServer");
        DownloadProgress.IsIndeterminate = true;
        transferClock.Restart(); lastProgress = DateTime.MinValue;
        bool completed = false;
        try
        {
            // Save the local association before any update, including when AutoCheck is off.
            if (!preview && settings.IsBundledClient) settings.Save();
            var engine = new UpdateEngine(http, config.ParallelDownloads);
            if (string.IsNullOrWhiteSpace(settings.GameRoot))
            {
                SetStatus("PreparingJourney", "PreparingInstallation", "ChoosingDrive");
                long clientBytes = await engine.GetInstallationSizeAsync(new Uri(config.Get("Update.ManifestUrl")),
                    new Uri(config.Get("Update.BaseUrl")), operation.Token);
                long requiredBytes = AutomaticGameFolder.RequiredFreeBytes(clientBytes);
                string? selected;
                try { selected = await Task.Run(() => createGameFolder(requiredBytes), operation.Token); }
                catch (AutomaticGameFolderException ex)
                {
                    operation.Token.ThrowIfCancellationRequested();
                    DownloadProgress.IsIndeterminate = false;
                    selected = chooseGameDrive(requiredBytes, ex.Reason == AutomaticGameFolderFailure.InsufficientSpace);
                    if (selected is null) throw new OperationCanceledException();
                    DownloadProgress.IsIndeterminate = true;
                }
                operation.Token.ThrowIfCancellationRequested();
                string previousRoot = settings.GameRoot;
                settings.GameRoot = selected;
                try { if (!preview) settings.Save(); }
                catch (Exception ex)
                {
                    settings.GameRoot = previousRoot;
                    SetStatus("UpdateFailed", "TryAgain", "FolderSaveError");
                    ShowMessage("FolderSaveError", ex);
                    return;
                }
                RefreshFolder(updateStatus: false);
            }
            else
            {
                // Keep existing installations on their saved drive, including interrupted downloads.
                // A disconnected drive must never cause a second installation elsewhere.
                string root = Path.GetPathRoot(Path.GetFullPath(settings.GameRoot)) ?? "";
                if (!Directory.Exists(root))
                {
                    SetStatus("UpdateFailed", "TryAgain", "SavedDriveUnavailable");
                    ShowMessage("SavedDriveUnavailable");
                    return;
                }
                GameFolder.EnsureWritable(settings.GameRoot);
            }
            if (GameBlocksOperation("CloseGameForUpdate"))
            {
                SetStatus("UpdateInterrupted", "ContinueLater", "CloseGameForUpdate");
                return;
            }
            gameVerified = false;
            // An empty dedicated game folder is marked before downloads so partial installs can
            // also be removed. Legacy/shared folders keep working but are never blindly claimed.
            var protectLauncher = LauncherUpdateProtection.Create(settings.GameRoot, AppContext.BaseDirectory,
                Path.GetFileName(typeof(App).Assembly.Location));
            if (!preview && protectLauncher is null)
            {
                try { GameUninstaller.MarkInstallation(settings.GameRoot); }
                catch (Exception ex) { RecordDiagnostic("game-marker-skipped", new { ErrorType = ex.GetType().Name }); }
            }
            SetStatus(fullVerify ? "FullVerification" : "PreparingJourney", "CheckingFiles", "CheckingServer");
            string cacheKey;
            using (var hash = SHA256.Create())
                cacheKey = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(settings.GameRoot).ToUpperInvariant()))).Replace("-", "").Substring(0, 24);
            string cachePath = Path.Combine(cacheDirectory, cacheKey + ".json");
            engine = new UpdateEngine(http, config.ParallelDownloads, protectLauncher);
            var progress = new Progress<UpdateProgress>(OnProgress);
            RecordDiagnostic("verification-start", new { GameRoot = settings.GameRoot, FullVerify = fullVerify, PlayAfter = playAfter });
            var plan = await engine.CheckAsync(new Uri(config.Get("Update.ManifestUrl")), new Uri(config.Get("Update.BaseUrl")), settings.GameRoot, cachePath, fullVerify, progress, operation.Token);
            RecordDiagnostic("update-plan", new { GameRoot = settings.GameRoot, TotalFiles = plan.TotalFiles, PendingFiles = plan.FilesToDownload.Count });
            foreach (var file in plan.FilesToDownload)
                RecordDiagnostic("file-planned", new { file.Path, file.Size, file.Sha256 });
            if (!plan.IsUpToDate)
            {
                // Check the actual pending plan too: a release may change after drive selection.
                // Temporary decoded files coexist with the old files until replacement.
                ensureGameSpace(settings.GameRoot, plan.TotalBytes);
                transferClock.Restart();
                await engine.ApplyAsync(plan, progress, operation.Token);
            }
            RecordDiagnostic("update-completed", new { UpdatedFiles = plan.FilesToDownload.Count });
            operation.Token.ThrowIfCancellationRequested();
            DownloadProgress.IsIndeterminate = false; DownloadProgress.Value = 100;
            bool executable = File.Exists(GameExe());
            gameVerified = executable;
            verifiedCount = plan.TotalFiles;
            SetStatus("FilesUpdated", executable ? "AdenAwaits" : "FilesChecked", executable ? "ReadyDetail" : "MissingExecutableDetail");
            completed = true;
        }
        catch (AutomaticGameFolderException ex)
        {
            string key = ex.Reason == AutomaticGameFolderFailure.InsufficientSpace ? "AutomaticSpaceError" : "AutomaticFolderError";
            SetStatus("UpdateFailed", "InstallationUnavailable", key);
            PlayerSettings.Log(ex);
            MessageBox.Show(this, Localizer.T(key) + "\n\n" + Localizer.T("RequiredSpace", Bytes(ex.RequiredBytes)), Title);
        }
        catch (InsufficientGameSpaceException ex)
        {
            SetStatus("UpdateFailed", "InstallationUnavailable", "SelectedSpaceError");
            PlayerSettings.Log(ex);
            MessageBox.Show(this, Localizer.T("SelectedSpaceError") + "\n\n" + Localizer.T("SpaceAvailableRequired", Bytes(ex.AvailableBytes), Bytes(ex.RequiredBytes)), Title);
        }
        catch (OperationCanceledException) { RecordDiagnostic("update-cancelled", new { }); SetStatus("UpdateInterrupted", "ContinueLater", "ResumeDetail"); }
        catch (Exception ex)
        {
            RecordDiagnostic("update-failed", new { ErrorType = ex.GetType().Name });
            SetStatus("UpdateFailed", "TryAgain", FriendlyErrorKey(ex));
            try { OfflineButton.Visibility = File.Exists(GameExe()) ? Visibility.Visible : Visibility.Collapsed; } catch { }
            PlayerSettings.Log(ex);
        }
        finally
        {
            busy = false; operation?.Dispose(); operation = null; SetBusy(false); RefreshFolder(updateStatus: false); DownloadProgress.IsIndeterminate = false;
            if (closeAfterCancel) Close();
        }
        if (completed && playAfter && !closeAfterCancel) LaunchGame();
    }

    void OnProgress(UpdateProgress progress)
    {
        if (!busy || operation?.IsCancellationRequested == true || progress.Phase == UpdatePhase.Complete) return;
        currentProgress = progress;
        if ((DateTime.UtcNow - lastProgress).TotalMilliseconds < 90) return;
        lastProgress = DateTime.UtcNow;
        RenderProgress(progress);
    }

    void RenderProgress(UpdateProgress progress)
    {
        bool downloading = progress.Phase == UpdatePhase.Downloading;
        StatusText.Text = PortalContent.Label(downloading ? "updating" : "checking");
        StatusText.ToolTip = Localizer.T(headingKey);
        DetailText.Text = progress.CurrentFile switch
        {
            "Conectando ao servidor" => Localizer.T("ConnectingServer"),
            "Preparando atualização" => Localizer.T("PreparingDownload"),
            "Arquivos verificados" or "Atualização concluída" => Localizer.T("FilesChecked"),
            "" => Localizer.T("CheckingServer"),
            _ => Localizer.Display(progress.CurrentFile)
        };
        DetailText.ToolTip = DetailText.Text;
        DownloadProgress.IsIndeterminate = progress.TotalFiles == 0 && !downloading;
        DownloadProgress.Value = downloading ? (progress.TotalBytes > 0 ? 100.0 * progress.BytesTransferred / progress.TotalBytes : 0)
            : (progress.TotalFiles > 0 ? 100.0 * progress.CompletedFiles / progress.TotalFiles : 0);
        double fraction = progress.TotalFiles > 0 ? 100.0 * progress.CompletedFiles / progress.TotalFiles : 0;
        FileProgress.Visibility = downloading && progress.TotalFiles > 0 ? Visibility.Visible : Visibility.Collapsed;
        FileProgress.Value = fraction;
        Summary.ToolTip = FileProgress.ToolTip = Localizer.T("FilesProgress", progress.CompletedFiles, progress.TotalFiles);
        ProgressCaption.Text = progress.TotalFiles > 0 ? string.Format(Localizer.Culture, "{0:N0} / {1:N0}", progress.CompletedFiles, progress.TotalFiles) : PortalContent.Label("updating");
        PercentText.Text = DownloadProgress.IsIndeterminate ? "" : ((int)DownloadProgress.Value).ToString(Localizer.Culture) + "%";
        VolumeText.Text = downloading ? Bytes(progress.BytesTransferred) + " / " + Bytes(progress.TotalBytes)
            : Localizer.T(headingKey == "FullVerification" ? "FullVerification" : "QuickCheck");
        SpeedText.Text = downloading ? Bytes((long)(progress.NetworkBytesTransferred / Math.Max(0.1, transferClock.Elapsed.TotalSeconds))) + Localizer.T("PerSecond") : "";
        SpeedText.ToolTip = downloading ? Localizer.T("ReceivedProgress", Bytes(progress.NetworkBytesTransferred)) : null;
    }

    static string Bytes(long value) => value >= 1073741824 ? (value / 1073741824d).ToString("0.00", Localizer.Culture) + " " + Localizer.T("UnitGb")
        : value >= 1048576 ? (value / 1048576d).ToString("0.0", Localizer.Culture) + " " + Localizer.T("UnitMb")
        : value >= 1024 ? (value / 1024d).ToString("0.0", Localizer.Culture) + " " + Localizer.T("UnitKb")
        : value.ToString(Localizer.Culture) + " " + Localizer.T("UnitBytes");

    static string FriendlyErrorKey(Exception error)
    {
        IEnumerable<Exception> exceptions = error is AggregateException aggregate ? aggregate.Flatten().InnerExceptions : new[] { error };
        var chain = new List<Exception>();
        foreach (var exception in exceptions)
            for (Exception? current = exception; current is not null; current = current.InnerException) chain.Add(current);
        if (chain.Any(e => e is UnauthorizedAccessException)) return "PermissionError";
        if (chain.Any(e => e is InvalidDataException)) return "InvalidServerData";
        if (chain.Any(e => e is HttpRequestException)) return "ConnectionError";
        return chain.Any(e => e is IOException) ? "FileUpdateError" : "UnexpectedError";
    }

    void SetBusy(bool value)
    {
        PlayButton.IsEnabled = !value;
        PlayButton.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
        ChooseFolderButton.IsEnabled = !value; RepairButton.IsEnabled = !value; UninstallButton.IsEnabled = !value;
        CancelButton.Visibility = TransferPanel.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        GoldButtonFace.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
        MoreButton.Background = value ? (Brush)FindResource("Rule") : Brushes.Transparent;
        FirstFolderButton.IsEnabled = CheckButton.IsEnabled = QuickSelect.IsEnabled = !value;
        QuickCheck.Visibility = value || string.IsNullOrWhiteSpace(settings.GameRoot) ? Visibility.Collapsed : Visibility.Visible;
        MoreButton.IsEnabled = !value || !string.IsNullOrWhiteSpace(settings.GameRoot);
        SetMenu(false);
        RenderStatus();
    }

    void ShowMessage(string key, Exception? error = null)
    {
        if (error is not null) PlayerSettings.Log(error);
        MessageBox.Show(this, Localizer.T(key), Title);
    }

    void RecordDiagnostic(string eventName, object details)
    {
        if (!preview) diagnostics.Write(eventName, details);
    }

    bool GameBlocksOperation(string runningMessage)
    {
        try
        {
            var state = GameProcessDetector.Check(GameExe());
            if (state == GameProcessState.NotRunning) return false;
            ShowMessage(state == GameProcessState.Running ? runningMessage : "GameProcessUnknown");
            return true;
        }
        catch (Exception ex) { ShowMessage("GameProcessUnknown", ex); return true; }
    }
    void LaunchGame()
    {
        try
        {
            string exe = GameExe();
            if (!File.Exists(exe)) { ShowMessage("MissingExecutable"); return; }
            if (GameBlocksOperation("AlreadyRunningGame")) return;
            string arguments = config.Get("Game.Arguments");
            // Only the argument length is recorded: custom deployments may use private values.
            RecordDiagnostic("launch-request", new { Executable = exe, WorkingDirectory = Path.GetDirectoryName(exe), ArgumentLength = arguments.Length, ProcessBits = IntPtr.Size * 8 });
            int? processId = GameLauncher.Start(exe, arguments);
            RecordDiagnostic("launch-started", new { ProcessId = processId, LauncherHandleReleased = true });
            WindowState = WindowState.Minimized;
        }
        catch (Exception ex) { RecordDiagnostic("launch-failed", new { ErrorType = ex.GetType().Name }); ShowMessage("LaunchGameError", ex); }
    }
    void OpenLink(string key)
    {
        string link = config.Get(key);
        if (!LauncherConfig.IsWebUrl(link)) { ShowMessage("LinkMissing"); return; }
        try { Process.Start(new ProcessStartInfo(link) { UseShellExecute = true }); }
        catch (Exception ex) { ShowMessage("OpenLinkError", ex); }
    }
    void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!busy) return;
        e.Cancel = true; closeAfterCancel = true; operation?.Cancel(); RenderStatus();
    }
    async void Play_Click(object sender, RoutedEventArgs e) => await UpdateAsync(false, gameVerified);
    async void Check_Click(object sender, RoutedEventArgs e)
    {
        SetMenu(false);
        if (sender == CancelButton) operation?.Cancel();
        else if (!busy) await UpdateAsync(false, false);
    }
    async void Repair_Click(object sender, RoutedEventArgs e) { SetSettings(false); await UpdateAsync(true, false); }
    void Uninstall_Click(object sender, RoutedEventArgs e)
    {
        if (preview) { ShowMessage("UninstallPreview"); return; }
        if (busy) { ShowMessage("UninstallBusy"); return; }
        if (!string.IsNullOrWhiteSpace(settings.GameRoot) && GameBlocksOperation("UninstallCloseGame")) return;
        string? uninstaller = InstalledUninstaller.Find(AppContext.BaseDirectory);
        if (uninstaller is null)
        {
            if (!settings.IsBundledRoot(settings.GameRoot) || !PortableUninstaller.CanRemoveTogether(settings.GameRoot, AppContext.BaseDirectory))
            { ShowMessage(settings.IsBundledClient ? "UninstallPortableOtherFolder" : "UninstallUnavailable"); return; }
            try
            {
                PortableUninstaller.Start(settings.GameRoot, settings.Language);
                Close();
            }
            catch (Exception ex) { ShowMessage("UninstallStartFailed", ex); }
            return;
        }
        try
        {
            using var process = Process.Start(new ProcessStartInfo(uninstaller, UninstallFlow.ArgumentsFor(settings))
            { UseShellExecute = true, WorkingDirectory = AppContext.BaseDirectory });
            if (process is null) throw new InvalidOperationException();
            Close();
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { /* The player canceled elevation. */ }
        catch (Exception ex) { ShowMessage("UninstallStartFailed", ex); }
    }
    void Offline_Click(object sender, RoutedEventArgs e)
    {
        if (!busy && MessageBox.Show(this, Localizer.T("OfflineConfirm"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes) LaunchGame();
    }
    void Website_Click(object sender, RoutedEventArgs e) => OpenLink("Server.WebsiteUrl");
    void Discord_Click(object sender, RoutedEventArgs e) => OpenLink("Server.DiscordUrl");
    void OpenGameFolder_Click(object sender, RoutedEventArgs e)
    {
        SetMenu(false);
        if (preview || string.IsNullOrWhiteSpace(settings.GameRoot))
        {
            ShowMessage("NoGameFolderToOpen");
            return;
        }
        try
        {
            string folder = GameFolder.Normalize(settings.GameRoot);
            if (!Directory.Exists(folder)) { ShowMessage("GameFolderUnavailable"); return; }
            // Open the saved game directory through Windows, without commands or arguments.
            using var explorer = Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true, Verb = "open" });
        }
        catch (Exception ex) { ShowMessage("OpenGameFolderError", ex); }
    }
    void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Close_Click(object sender, RoutedEventArgs e) => Close();
    void DragWindow(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
    void Settings_Click(object sender, RoutedEventArgs e) { RefreshFolder(); SetSettings(true); }
    void DismissSettings_Click(object sender, RoutedEventArgs e) => SetSettings(false);
    async void ChooseFolder_Click(object sender, RoutedEventArgs e) { SetMenu(false); if (SelectFolder() && config.HasFeed) await UpdateAsync(false, false); }

    sealed class DialogOwner : System.Windows.Forms.IWin32Window
    {
        public IntPtr Handle { get; }
        public DialogOwner(Window window) => Handle = new System.Windows.Interop.WindowInteropHelper(window).Handle;
    }
}
