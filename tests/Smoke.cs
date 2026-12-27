using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.IO.Compression;
using Saga.Launcher;
using Saga.Updater;
// The WPF dispatcher must never start the installed launcher, create a
// desktop shortcut, acquire the live mutex or read the user's profile.
class Feed : HttpMessageHandler
{
    public int fetched;
    public bool paused;
    static string Hash(byte[] content) { using (var s=SHA256.Create()) return BitConverter.ToString(s.ComputeHash(content)).Replace("-",""); }
    public static byte[] Gz(byte[] data) {
        var o=new MemoryStream();
        using (var s = new GZipStream(o,CompressionMode.Compress,true)) s.Write(data,0,data.Length);
        return o.ToArray();
    }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) {
        if(request.RequestUri.Host!="downloads.l2saga.club")throw new InvalidOperationException();
        await Task.Delay(paused?8000:70,token).ConfigureAwait(false);
        var raw=Encoding.ASCII.GetBytes("TEXT ONLY FOR LOCAL TESTING");
        byte[] compressed=Gz(raw);
        string json="{\"version\":2,\"release\":\"local-test\",\"files\":[{\"path\":\"system/l2.exe\",\"size\":"+raw.Length+",\"sha256\":\""+Hash(raw)+"\",\"download\":{\"path\":\"data.gz\",\"size\":"+compressed.Length+",\"sha256\":\""+Hash(compressed)+"\",\"encoding\":\"gzip\"}}]}";
        if(request.RequestUri.AbsolutePath=="/manifest.json")
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json,Encoding.UTF8,"application/json")};
        if(request.RequestUri.AbsolutePath!="/data.gz") throw new InvalidOperationException("Unexpected route");
        Interlocked.Increment(ref fetched);
        return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(compressed)};
    }
}
public sealed class Smoke:MarshalByRefObject {
    static MainWindow w;
    const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static FieldInfo Field(string n){return typeof(MainWindow).GetField(n,flags);}
    static object Call(string n,params object[] pars){return typeof(MainWindow).GetMethod(n,flags).Invoke(w,pars);}
    static T Element<T>(string id) where T:FrameworkElement {return (T)w.FindName(id);}
    static void Click(string id){ Click(Element<Button>(id));}
    static void Click(Button b){
        if(!b.IsEnabled||b.Visibility!=Visibility.Visible)throw new InvalidOperationException("Disabled action: "+b.Name);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
    }
    static void Must(bool success,string what){ if(!success)throw new Exception("FAILED "+what);Console.WriteLine("PASS "+what); }
    static T Child<T>(DependencyObject node) where T:DependencyObject {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++) {
            var el=VisualTreeHelper.GetChild(node,i);
            if(el is T)return (T)el;
            var next=Child<T>(el); if(next!=null)return next;
        }
        return null;
    }
    static void Layout(){
        var view=(FrameworkElement)w.Content;
        var size=new Size(w.Width,w.Height);view.Measure(size);view.Arrange(new Rect(size));view.UpdateLayout();
    }
    static int Page(){return (int)Field("page").GetValue(w);}
    static bool Busy(){return (bool)Field("busy").GetValue(w);}
    static async Task Settled(){
        for (int i=0;i<400 && Busy();i++) await Task.Delay(30);
        if(Busy())throw new TimeoutException("Update did not settle.");
        Layout();
    }
    static async Task RunScenario() {
        string tmp=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string scratch=Path.Combine(tmp,"Client QA");
        string profiles=Path.Combine(tmp,"profiles");
        var http=new Feed();
        var launcherOptions=new LauncherConfig(Path.Combine(tmp,"launcher.ini"));
        string prefs=Path.Combine(tmp,"install-options.ini");
        Must(launcherOptions.CanCheckOnStartup(tmp),"portable check follows the launcher INI");
        File.WriteAllText(prefs,"[Preferences]\r\nAutoCheck=false\r\n");
        Must(!launcherOptions.CanCheckOnStartup(tmp),"installer opt-out wins over default");
        File.WriteAllText(prefs,"[Preferences]\r\nAutoCheck=true\r\n");
        Must(launcherOptions.CanCheckOnStartup(tmp),"explicit installer opt-in");
        string ini=Path.Combine(tmp,"manual.ini");
        File.WriteAllText(ini,"[Update]\r\nAutoCheck=false\r\nManifestUrl=https://example.org/m\r\nBaseUrl=https://example.org/\r\n");
        Must(!new LauncherConfig(ini).CanCheckOnStartup(tmp),"server opt-out wins over installer opt-in");
        Must(!LauncherConfig.IsWebUrl("http://example.org/") && !LauncherConfig.IsWebUrl("https://user@example.org/") && LauncherConfig.IsWebUrl("https://example.org/"),"only HTTPS without embedded credentials");
        using(var client=new HttpClient(new Feed())) {
            bool refused=false;
            try { await new UpdateEngine(client).GetInstallationSizeAsync(new Uri("http://downloads.l2saga.club/manifest.json"),new Uri("http://downloads.l2saga.club/")); }
            catch(ArgumentException){refused=true;}
            Must(refused,"updater rejects plain HTTP before requesting the feed");
        }
        Directory.CreateDirectory(scratch);
        string options=Path.Combine(scratch,"system","Option.ini");
        string exe=Path.Combine(scratch,"system","l2.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(options));
        File.WriteAllText(options,"unchanged");
        Directory.CreateDirectory(Path.Combine(scratch,"SysTextures"));
        Directory.CreateDirectory(Path.Combine(scratch,"Maps"));
        var load=typeof(PlayerSettings).GetMethod("LoadForDirectory",BindingFlags.NonPublic|BindingFlags.Static);
        PlayerSettings a=(PlayerSettings)load.Invoke(null,new object[]{scratch,profiles});
        Must(!a.IsBundledClient && a.GameRoot=="","no bundled client from incomplete structure");
        w=new MainWindow(true, "pt-BR");
        var owner=new Window();
        new System.Windows.Interop.WindowInteropHelper(owner).EnsureHandle();
        var driveType=typeof(MainWindow).Assembly.GetType("Saga.Launcher.DriveSelectionDialog", true);
        var drive=(Window)Activator.CreateInstance(driveType,new object[]{owner, long.MaxValue, true});
        var drivePanel=(FrameworkElement)drive.Content;
        drivePanel.Measure(new Size(620,650));
        drivePanel.Arrange(new Rect(0,0,620,650));
        drivePanel.UpdateLayout();
        var install=(Button)driveType.GetField("install",flags).GetValue(drive);
        Must(!install.IsEnabled && install.Style!=null && ((TextBlock)install.Content).Text.Length>0,"drive dialog blocked with insufficient space");
        drive.Close();
        owner.Close();
        ((HttpClient)Field("http").GetValue(w)).Dispose();
        Field("http").SetValue(w,new HttpClient(http));
        Field("cacheDirectory").SetValue(w,Path.Combine(tmp,"cache"));
        Field("createGameFolder").SetValue(w,new Func<long,string>(size=>scratch));
        Layout();
        Must(Element<TextBlock>("PlayLabel").Text=="BAIXAR","initial installation");
        Click("GuideButton");Layout(); Must(Page()==-1,"guide open");
        var list=Element<ItemsControl>("GuideList");
        Must(list.Items.Count==7,"all seven entries");
        Click(Child<Button>(list.ItemContainerGenerator.ContainerFromIndex(2)));
        Must(Page()==1,"entry opens correct article");
        Click("BackButton");Must(Page()==-1,"back to guide");
        Click("BackButton");Must(Page()==-2,"back to main");
        Click((Button)Element<StackPanel>("Dots").Children[2]);
        Click("ReadButton");Must(Page()==4,"third slide opens groups");
        var cfg=(PlayerSettings)Field("settings").GetValue(w);
        cfg.Language="en";Call("ApplyLanguage");
        Must(Element<TextBlock>("PageTitle").Text=="Parties and clans","guide retained on language switch");
        Click("BackButton");
        Click("MoreButton");Must(Element<Border>("QuickMenu").Visibility==Visibility.Visible,"quick menu");
        Click("MoreButton");
        Click("PlayButton");Must(Busy(),"Download wired");
        await Settled();
        Must(File.Exists(exe)&&File.ReadAllText(exe)=="TEXT ONLY FOR LOCAL TESTING" && http.fetched==1,"download, gzip and SHA-256");
        Must(Element<TextBlock>("PlayLabel").Text=="PLAY"&&Element<TextBlock>("ProgressCaption").Text=="Ready to play","ready after download");
        PlayerSettings b=(PlayerSettings)load.Invoke(null,new object[]{scratch,profiles});
        Must(b.IsBundledClient && b.GameRoot==scratch,"recognize client in arbitrary path with spaces");
        Click("CheckButton");await Settled();
        Must(http.fetched==1,"no redownload on unchanged files");
        File.WriteAllText(exe,"CHANGED CONTENT");
        Click("MoreButton");Click("QuickCheck");await Settled();
        Must(http.fetched==2&&File.ReadAllText(exe)=="TEXT ONLY FOR LOCAL TESTING","download modified file only");
        DateTime previous=File.GetLastWriteTimeUtc(exe);
        File.WriteAllText(exe,new string('a',(int)new FileInfo(exe).Length));File.SetLastWriteTimeUtc(exe,previous);
        Call("SetSettings",true);
        Must(!Element<Grid>("MainSurface").IsEnabled && Element<Button>("RepairButton").IsEnabled,"settings modal");
        Click("RepairButton");await Settled();
        Must(http.fetched==3&&File.ReadAllText(exe)=="TEXT ONLY FOR LOCAL TESTING","full verification repairs same-size file");
        http.paused=true;
        Click("CheckButton");Must(Busy()&&!Element<Button>("RepairButton").IsEnabled,"busy disables repair");
        Click("CancelButton");await Settled();
        Must(Element<TextBlock>("ProgressCaption").Text=="Interrupted","cancel");
        http.paused=false;
        Click("CheckButton");await Settled();
        Must(http.fetched==3 && Element<TextBlock>("PlayLabel").Text=="PLAY","resume");
        Must(File.ReadAllText(options)=="unchanged","player settings preserved");
        w.Close();
    }
    [STAThread] static int Main(){
        var child=AppDomain.CreateDomain("qa",null,AppDomain.CurrentDomain.SetupInformation);
        var runner=(Smoke)child.CreateInstanceAndUnwrap(typeof(Smoke).Assembly.FullName,typeof(Smoke).FullName);
        return runner.Run();
    }
    public int Run(){
        Application.ResourceAssembly=typeof(MainWindow).Assembly;
        var app=new Application();
        app.Resources=new ResourceDictionary { Source=new Uri("/SagaLauncher;component/SagaTheme.xaml",UriKind.Relative) };
        app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
        int exit=1;
        var frame=new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(new Action(async ()=>{
            try {await RunScenario();exit=0;}catch(Exception e){Console.Error.WriteLine(e);}finally{frame.Continue=false;}
        }));
        Dispatcher.PushFrame(frame);return exit;
    }
}
