using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Saga.Launcher;

// A bundled launcher cannot remove its own running executable. A copy outside
// the client presents the same explicit confirmation and uses the guarded game
// uninstaller; neither elevation nor shell deletion commands are needed.
internal static class PortableUninstaller
{
    static readonly string[] HelperFiles =
    {
        "SagaLauncher.exe", "SagaLauncher.exe.config", "Saga.Updater.dll",
        "Newtonsoft.Json.dll", "launcher.ini", "THIRD-PARTY-NOTICES.txt"
    };

    internal static bool CanRemoveTogether(string gameRoot, string launcherDirectory)
    {
        try
        {
            if (!LocalPath(gameRoot) || !LocalPath(launcherDirectory)) return false;
            string game = GameFolder.Normalize(gameRoot);
            string launcher = GameFolder.Normalize(launcherDirectory);
            if (GameFolder.IsRoot(game)) return false;
            return Same(game, launcher) ||
                (string.Equals(Path.GetFileName(launcher), "Launcher", StringComparison.OrdinalIgnoreCase) &&
                 Same(game, Path.GetDirectoryName(launcher) ?? ""));
        }
        catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is NotSupportedException)
        { return false; }
    }

    internal static void Start(string gameRoot, string language)
    {
        string root = GameFolder.Normalize(gameRoot);
        string helper = PrepareHelper(root, AppContext.BaseDirectory, Path.GetTempPath());
        using var current = Process.GetCurrentProcess();
        string arguments = "--uninstall-game --game-root-base64 " +
            Convert.ToBase64String(Encoding.UTF8.GetBytes(root)) + " --language " + Localizer.Normalize(language) +
            " --wait-for-launcher " + current.Id.ToString(CultureInfo.InvariantCulture) +
            " --launcher-start-ticks " + current.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);
        RequirePlainDirectoryChain(helper);
        using var process = Process.Start(new ProcessStartInfo(Path.Combine(helper, "SagaLauncher.exe"), arguments)
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = helper
        });
        if (process is null) throw new InvalidOperationException("The portable uninstaller could not be started.");
    }

    // Separated for scratch-only tests: this prepares files but never starts a
    // program, invokes the deletion engine, or changes the original client.
    internal static string PrepareHelper(string gameRoot, string launcherDirectory, string temporaryDirectory)
    {
        string root = GameFolder.Normalize(gameRoot);
        string launcher = GameFolder.Normalize(launcherDirectory);
        if (!CanRemoveTogether(root, launcher)) throw new InvalidDataException("The launcher is not inside this client.");
        RequirePlainDirectoryChain(root);
        RequirePlainDirectoryChain(launcher);
        RequireCanonicalDirectory(root);
        RequireCanonicalDirectory(launcher);
        if (!LocalPath(temporaryDirectory)) throw new InvalidDataException("A local temporary folder is required.");
        string temporary = GameFolder.Normalize(temporaryDirectory);
        RequirePlainDirectoryChain(temporary);
        RequireCanonicalDirectory(temporary);
        string helper = Path.Combine(temporary, "L2SagaClub-Uninstall-" + Guid.NewGuid().ToString("N"));
        if (AtOrAbove(root, helper) || AtOrAbove(helper, root))
            throw new InvalidDataException("The uninstall helper must be outside the game folder.");

        // Inspect the entire known payload before creating the helper. Never
        // copy arbitrary DLLs or other files from the player's game folder.
        foreach (string name in HelperFiles) RequirePlainFile(Path.Combine(launcher, name));
        if (Directory.Exists(helper) || File.Exists(helper)) throw new IOException("Temporary folder already exists.");
        Directory.CreateDirectory(helper);
        RequirePlainDirectoryChain(helper);
        foreach (string name in HelperFiles)
        {
            RequirePlainDirectoryChain(launcher);
            RequirePlainDirectoryChain(helper);
            string source = Path.Combine(launcher, name);
            RequirePlainFile(source);
            using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var output = new FileStream(Path.Combine(helper, name), FileMode.CreateNew, FileAccess.Write, FileShare.None))
                input.CopyTo(output);
        }
        RequirePlainDirectoryChain(helper);
        foreach (string name in HelperFiles) RequirePlainFile(Path.Combine(helper, name));
        RequireCanonicalDirectory(helper);
        return helper;
    }

    internal static bool WaitForLauncherExit(int processId, long startTicks, int milliseconds = 10000)
    {
        using var current = Process.GetCurrentProcess();
        if (processId <= 0 || processId == current.Id || startTicks <= 0 || milliseconds < 0 || milliseconds > 10000)
            return false;
        try
        {
            using var process = Process.GetProcessById(processId);
            // A reused PID belongs to another process; the requested launcher
            // already exited. Do not wait for, signal, or terminate that process.
            if (process.StartTime.ToUniversalTime().Ticks != startTicks) return true;
            return process.WaitForExit(milliseconds);
        }
        catch (ArgumentException) { return true; } // The original process exited.
        catch (InvalidOperationException) { return true; }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }

    static bool LocalPath(string value) => !string.IsNullOrWhiteSpace(value) && value.Length >= 3 &&
        char.IsLetter(value[0]) && value[1] == ':' && (value[2] == '\\' || value[2] == '/') && value.Substring(2).IndexOf(':') < 0;
    static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    static bool AtOrAbove(string parent, string child) => Same(parent, child) || child.StartsWith(parent.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
    static void RequirePlainFile(string path)
    {
        if (!File.Exists(path) || (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new InvalidDataException("The portable launcher files are missing or linked.");
    }
    static void RequirePlainDirectoryChain(string path)
    {
        for (string? current = path; current != null; current = Path.GetDirectoryName(current))
            if (!Directory.Exists(current) || (File.GetAttributes(current) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
                throw new InvalidDataException("The portable launcher folder is missing or linked.");
    }

    static void RequireCanonicalDirectory(string path)
    {
        // A substituted drive can otherwise make a helper appear outside the
        // game while physically residing inside it. Keep the user's exact path
        // or reject the alias instead of changing a destructive target.
        using var handle = CreateFile(path, 0x80, 7, IntPtr.Zero, 3, 0x02000000 | 0x00200000, IntPtr.Zero);
        if (handle.IsInvalid) throw new IOException("The physical launcher folder cannot be verified.");
        var buffer = new StringBuilder(32768);
        uint length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, 0);
        if (length == 0 || length >= buffer.Capacity) throw new IOException("The physical launcher folder cannot be verified.");
        string actual = buffer.ToString();
        if (actual.StartsWith(@"\\?\", StringComparison.Ordinal)) actual = actual.Substring(4);
        if (!Same(GameFolder.Normalize(actual), path)) throw new InvalidDataException("Use the original full launcher folder path.");
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string fileName, uint access, uint share, IntPtr security,
        uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle file, StringBuilder path, uint length, uint flags);
}
