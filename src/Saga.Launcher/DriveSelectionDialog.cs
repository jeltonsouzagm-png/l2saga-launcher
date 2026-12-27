using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Saga.Launcher;

internal sealed class DriveSelectionDialog : Window
{
    readonly long requiredBytes;
    readonly ListBox drives = new();
    readonly TextBlock feedback = new();
    readonly Button install = new();
    public string? SelectedPath { get; private set; }

    public DriveSelectionDialog(Window owner, long requiredBytes, bool insufficientSpace)
    {
        this.requiredBytes = requiredBytes;
        Owner = owner;
        Title = "L2 SAGA CLUB";
        Width = Math.Min(620, SystemParameters.WorkArea.Width - 32);
        MaxHeight = SystemParameters.WorkArea.Height - 32;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Background = new SolidColorBrush(Color.FromRgb(25, 27, 23));
        Foreground = Brushes.White;
        FontFamily = (FontFamily)Application.Current.FindResource("SagaTextFont");
        FontSize = 12;

        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(Label(Localizer.T("DriveChoiceTitle"), 22, heading: true));
        panel.Children.Add(Label(Localizer.T(insufficientSpace ? "DriveChoiceSpaceHelp" : "DriveChoiceHelp")));
        panel.Children.Add(Label(Localizer.T("RequiredSpace", Gigabytes(requiredBytes))));
        drives.Height = 160;
        drives.Margin = new Thickness(0, 4, 0, 12);
        drives.Background = new SolidColorBrush(Color.FromRgb(16, 18, 15));
        drives.BorderBrush = new SolidColorBrush(Color.FromRgb(130, 112, 68));
        drives.SelectionChanged += (_, _) => install.IsEnabled = drives.SelectedItem is ListBoxItem item && item.IsEnabled;
        panel.Children.Add(drives);
        feedback.TextWrapping = TextWrapping.Wrap;
        feedback.Foreground = new SolidColorBrush(Color.FromRgb(228, 199, 125));
        feedback.Margin = new Thickness(0, 0, 0, 12);
        panel.Children.Add(feedback);

        var buttons = new Grid();
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
        var refresh = new Button { Content = Localizer.T("RefreshDrives"), Padding = new Thickness(8, 12, 8, 12), Margin = new Thickness(0, 0, 8, 0) };
        refresh.Click += (_, _) => Reload();
        buttons.Children.Add(refresh);
        var cancel = new Button { Content = Localizer.T("CancelInstall"), IsCancel = true, Padding = new Thickness(8, 12, 8, 12), Margin = new Thickness(0, 0, 8, 0) };
        Grid.SetColumn(cancel, 1);
        buttons.Children.Add(cancel);
        install.Content = new TextBlock { Text = Localizer.T("InstallOnDrive"), Foreground = new SolidColorBrush(Color.FromRgb(32, 28, 19)) };
        System.Windows.Automation.AutomationProperties.SetName(install, Localizer.T("InstallOnDrive"));
        System.Windows.Automation.AutomationProperties.SetName(drives, Localizer.T("DriveChoiceTitle"));
        install.Style = (Style)owner.FindResource("GoldButton");
        install.Padding = new Thickness(8, 12, 8, 12);
        install.IsDefault = true;
        install.IsEnabled = false;
        install.Click += Install_Click;
        Grid.SetColumn(install, 2);
        buttons.Children.Add(install);
        panel.Children.Add(buttons);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Reload();
    }

    static TextBlock Label(string text, double size = 12, bool heading = false) => new()
    {
        Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap,
        FontFamily = (FontFamily)Application.Current.FindResource(heading ? "SagaHeadingFont" : "SagaTextFont"),
        Margin = new Thickness(0, 0, 0, 14)
    };

    static string Gigabytes(long bytes) => (bytes / 1073741824d).ToString("0.00", Localizer.Culture) + " " + Localizer.T("UnitGb");

    void Reload()
    {
        drives.Items.Clear();
        install.IsEnabled = false;
        bool eligible = false;
        try
        {
            foreach (var drive in AutomaticGameFolder.GetDrives())
            {
                long free;
                try { free = drive.AvailableFreeSpace(); }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                bool enough = free >= requiredBytes;
                eligible |= enough;
                var text = new TextBlock
                {
                    Text = Localizer.T("DriveAvailableSpace", drive.Name.TrimEnd('\\'), Gigabytes(free)) +
                        (enough ? "" : "  ·  " + Localizer.T("DriveTooSmall")),
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = enough ? Brushes.White : new SolidColorBrush(Color.FromRgb(145, 145, 133))
                };
                drives.Items.Add(new ListBoxItem { Content = text, Tag = drive, IsEnabled = enough, Padding = new Thickness(10, 9, 10, 9) });
            }
            feedback.Text = Localizer.T(eligible ? "SelectDriveHint" : "NoEligibleDrive");
        }
        catch (Exception)
        {
            feedback.Text = Localizer.T("DriveListError");
        }
    }

    void Install_Click(object sender, RoutedEventArgs e)
    {
        if (drives.SelectedItem is not ListBoxItem item || !item.IsEnabled || item.Tag is not AutomaticGameDrive drive) return;
        try
        {
            SelectedPath = AutomaticGameFolder.CreateOnDrive(requiredBytes, drive);
            DialogResult = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            SelectedPath = null;
            Reload();
            feedback.Text = Localizer.T("DriveCreationFailed");
        }
    }
}
