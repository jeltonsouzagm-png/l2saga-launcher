using System.IO;
using System.Net;
using System.Windows;

namespace Saga.Launcher;
public partial class App : Application
{
    private Mutex? instance;
    protected override void OnStartup(StartupEventArgs e)
    {
        // TLS 1.2 is available on .NET Framework 4.6.1/Windows 7 SP1. Keep normal certificate validation.
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        System.Windows.Forms.Application.EnableVisualStyles();
        base.OnStartup(e);
        // Dedicated uninstall mode must precede normal settings, shortcuts and automatic updates.
        if (e.Args.Contains("--uninstall-game"))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Shutdown(UninstallFlow.Run(e.Args));
            return;
        }
        if (e.Args.Contains("--preview-uninstall"))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            int outputAt = Array.IndexOf(e.Args, "--preview-uninstall");
            int localeAt = Array.IndexOf(e.Args, "--language");
            if (outputAt + 1 >= e.Args.Length) { Shutdown(1); return; }
            UninstallFlow.Preview(Path.GetFullPath(e.Args[outputAt + 1]),
                localeAt >= 0 && localeAt + 1 < e.Args.Length ? e.Args[localeAt + 1] : "en");
            Shutdown();
            return;
        }
        bool preview = e.Args.Contains("--preview") || e.Args.Contains("--inspect-ui");
        int languageAt = Array.IndexOf(e.Args, "--language");
        string? previewLanguage = preview && languageAt >= 0 && languageAt + 1 < e.Args.Length ? e.Args[languageAt + 1] : null;
        try { Localizer.Apply(preview ? previewLanguage : PlayerSettings.Load().Language); }
        catch (Exception ex) { SettingsFailed(ex); return; }
        instance = new Mutex(true, "Local\\L2SagaClub.Launcher" + (preview ? ".Preview" : ""), out bool created);
        if (!created) { MessageBox.Show(Localizer.T("InstanceAlreadyOpen"), "L2 SAGA CLUB"); Shutdown(); return; }
        DispatcherUnhandledException += (_, a) =>
        {
            if (!preview) PlayerSettings.Log(a.Exception);
            MessageBox.Show(Localizer.T("AppUnexpectedError"), "L2 SAGA CLUB"); a.Handled = true;
        };
        MainWindow window;
        try { window = new MainWindow(preview, previewLanguage); }
        catch (Exception ex) { SettingsFailed(ex); return; }
        MainWindow = window;
        TaskbarIdentity.Attach(window);
        window.Show();
        if (e.Args.Contains("--preview"))
        {
            if (e.Args.Contains("--settings")) window.SettingsOverlay.Visibility = Visibility.Visible;
            int at = Array.IndexOf(e.Args, "--preview");
            string path = at + 1 < e.Args.Length ? Path.GetFullPath(e.Args[at + 1]) : Path.GetFullPath("preview.png");
            window.Dispatcher.InvokeAsync(async () => {
                await Task.Delay(1200); window.UpdateLayout();
                var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(window);
                var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using (var output = File.Create(path)) encoder.Save(output);
                Shutdown();
            });
        }
    }
    void SettingsFailed(Exception exception)
    {
        PlayerSettings.Log(exception);
        MessageBox.Show(Localizer.T("BundledSettingsError"), "L2 SAGA CLUB", MessageBoxButton.OK, MessageBoxImage.Error);
        Shutdown(1);
    }
    protected override void OnExit(ExitEventArgs e) { instance?.Dispose(); base.OnExit(e); }
}
