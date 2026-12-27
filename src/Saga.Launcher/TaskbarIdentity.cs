using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace Saga.Launcher;

// Explorer can keep the implicit group icon even after the executable is replaced.
// Supply the same explicit identity as the installer and an icon source of its own.
internal static class TaskbarIdentity
{
    internal const string IconFileName = "SagaClub-Shield.ico";
    const string InstalledId = "L2SagaClub.Launcher";
    static readonly Guid AppModel = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
    static readonly uint[] Keys = { 2, 3, 4, 5 };

    internal static void Attach(Window window)
    {
        string executable = Assembly.GetExecutingAssembly().Location;
        string directory = Path.GetDirectoryName(executable)!;
        string id = InstalledId;
        if (InstalledUninstaller.Find(directory) == null)
        {
            // A pinned portable copy must reopen the launcher in that same client.
            using var hash = SHA256.Create();
            byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(executable.ToUpperInvariant()));
            id += ".Portable." + BitConverter.ToString(bytes, 0, 12).Replace("-", "");
        }
        SetCurrentProcessExplicitAppUserModelID(id);
        string icon = Path.Combine(directory, IconFileName);
        string[] values = { "\"" + executable + "\"", (File.Exists(icon) ? icon : executable) + ",0", "L2 Saga Club", id };
        window.SourceInitialized += (_, _) =>
        {
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            var source = HwndSource.FromHwnd(hwnd);
            if (source == null) return;
            SetProperties(hwnd, values);
            source.AddHook(ClearOnDestroy);
        };
    }

    static IntPtr ClearOnDestroy(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == 0x0002) SetProperties(hwnd, null); // WM_DESTROY
        return IntPtr.Zero;
    }

    static void SetProperties(IntPtr hwnd, string[]? values)
    {
        Guid iid = typeof(IPropertyStore).GUID;
        if (SHGetPropertyStoreForWindow(hwnd, ref iid, out IPropertyStore store) < 0) return;
        try
        {
            // Set the relaunch information before the ID, which makes it visible to Explorer.
            for (int i = 0; i < Keys.Length; i++)
            {
                var key = new PropertyKey { Format = AppModel, Id = Keys[i] };
                var value = new PropertyVariant();
                if (values != null)
                {
                    value.Type = 31; // VT_LPWSTR (zero is VT_EMPTY on cleanup)
                    value.Pointer = Marshal.StringToCoTaskMemUni(values[i]);
                }
                try { store.SetValue(ref key, ref value); }
                finally { Marshal.FreeCoTaskMem(value.Pointer); }
            }
        }
        finally { Marshal.ReleaseComObject(store); }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PropertyKey { public Guid Format; public uint Id; }

    [StructLayout(LayoutKind.Sequential)]
    struct PropertyVariant
    {
        public ushort Type;
        ushort reserved1, reserved2, reserved3;
        public IntPtr Pointer;
        IntPtr unionPadding;
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropertyVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key, ref PropertyVariant value);
        [PreserveSig] int Commit();
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int SetCurrentProcessExplicitAppUserModelID(string appId);
    [DllImport("shell32.dll", ExactSpelling = true)]
    static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);
}
