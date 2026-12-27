using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Saga.Launcher;

internal enum GameUninstallError { InvalidPath, ProtectedPath, ReparsePoint, NotRecognizedGame, Changed, AccessDenied, DeleteFailed }

internal sealed class GameUninstallException : IOException
{
    public GameUninstallError Code { get; }
    public GameUninstallException(GameUninstallError code, string message, Exception? inner = null) : base(message, inner) { Code = code; }
}

internal sealed class GameUninstallPlan
{
    public string Root { get; }
    public string LauncherDirectory { get; }
    public int FileCount => Entries.Count(e => !e.IsDirectory);
    public long TotalBytes => Entries.Where(e => !e.IsDirectory).Sum(e => e.Length);
    internal List<GameUninstaller.Entry> Entries { get; }
    internal GameUninstallPlan(string root, string launcherDirectory, List<GameUninstaller.Entry> entries)
    { Root = root; LauncherDirectory = launcherDirectory; Entries = entries; }
}

// This class never confirms consent or chooses a folder. Its caller must display
// the exact Plan.Root and obtain explicit consent before invoking Delete.
internal static class GameUninstaller
{
    internal const string MarkerName = ".l2saga-installation";
    const string MarkerHeader = "L2 SAGA CLUB GAME DIRECTORY v1\n";
    static readonly StringComparer Paths = StringComparer.OrdinalIgnoreCase;
    static readonly HashSet<string> GameDirectories = new(StringComparer.OrdinalIgnoreCase)
    { "system", "Animations", "L2text", "L2text_classic", "Maps", "music", "Replay", "Screenshot", "Sounds", "StaticMeshes", "SysTextures", "Textures", "Video", "Voice", "voice server" };
    static readonly HashSet<string> PartialRootFiles = new(StringComparer.OrdinalIgnoreCase)
    { MarkerName, ".saga-updater.lock", "LEIA-ME (PT-BR).txt", "READ-ME (EN).txt" };

    internal sealed class Entry
    {
        public string Path { get; }
        public bool IsDirectory { get; }
        public long Length { get; }
        internal NativeInfo Info { get; }
        internal Entry(string path, NativeInfo info)
        { Path = path; Info = info; IsDirectory = (info.Attributes & (uint)FileAttributes.Directory) != 0; Length = ((long)info.SizeHigh << 32) | info.SizeLow; }
    }

    public static GameUninstallPlan Prepare(string root, string launcherDirectory)
    {
        try
        {
            string game = ValidateRoot(root, launcherDirectory);
            string launcher = Normalize(launcherDirectory);
            List<Entry> entries = Scan(game);
            if (!Recognized(game, entries)) throw Failure(GameUninstallError.NotRecognizedGame, "The selected folder is not a recognizable L2 Saga Club game installation.");
            return new GameUninstallPlan(game, launcher, entries);
        }
        catch (GameUninstallException) { throw; }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
        { throw Failure(GameUninstallError.AccessDenied, "The game folder could not be inspected. Check its permissions and close applications using it.", ex); }
    }

    public static void MarkInstallation(string root)
    {
        string game = ValidateRoot(root, AppContext.BaseDirectory);
        var locks = new List<SafeFileHandle>();
        try
        {
            foreach (string path in Chain(game))
            {
                CheckChain(path);
                SafeFileHandle handle = Open(path, false, false, !Paths.Equals(path, game));
                try { ReadInfo(handle); locks.Add(handle); }
                catch { handle.Dispose(); throw; }
            }
            if (HasMarker(game)) return;
            List<Entry> entries = Scan(game);
            // Only a genuinely empty folder or a recognizable existing game can
            // be marked. A marker never converts arbitrary contents into a game.
            if (entries.Count != 1 && !FullGame(game, entries))
                throw Failure(GameUninstallError.NotRecognizedGame, "Only an empty game folder or an existing game installation can be marked.");
            CheckChain(game);
            WriteMarker(game);
        }
        finally { foreach (SafeFileHandle handle in locks) handle.Dispose(); }
    }

    public static void Delete(GameUninstallPlan plan, Action<int, int>? progress = null)
    {
        if (plan == null) throw new ArgumentNullException(nameof(plan));
        var directoryHandles = new Dictionary<string, SafeFileHandle>(Paths);
        var ancestorHandles = new List<SafeFileHandle>();
        int completed = 0;
        try
        {
            ValidateRoot(plan.Root, plan.LauncherDirectory);
            // Keep ancestors and all game directories open without delete sharing.
            // Their names cannot be swapped for junctions during file deletion.
            foreach (string ancestor in Chain(plan.Root).TakeWhile(p => !Paths.Equals(p, plan.Root)))
                ancestorHandles.Add(Open(ancestor, false, false));
            foreach (Entry directory in plan.Entries.Where(e => e.IsDirectory).OrderBy(e => e.Path.Length))
            {
                CheckChain(directory.Path);
                SafeFileHandle handle = Open(directory.Path, true, false);
                try { Match(directory, ReadInfo(handle), false); directoryHandles.Add(directory.Path, handle); }
                catch { handle.Dispose(); throw; }
            }
            // Validate the entire set again before the first deletion. Newly added,
            // replaced or modified files require a new plan and fresh confirmation.
            List<Entry> current = Scan(plan.Root);
            if (current.Count != plan.Entries.Count) throw Changed();
            var byPath = current.ToDictionary(e => e.Path, Paths);
            foreach (Entry entry in plan.Entries)
            {
                if (!byPath.TryGetValue(entry.Path, out Entry? found)) throw Changed();
                Match(entry, found.Info, !entry.IsDirectory);
            }
            if (!Recognized(plan.Root, current)) throw Changed();
            var workingEntries = new List<Entry>(plan.Entries);
            string markerPath = Path.Combine(plan.Root, MarkerName);
            if (!HasMarker(plan.Root))
            {
                // The validated complete root and every directory are already
                // held open by this operation, so do not reacquire conflicting locks.
                WriteMarker(plan.Root);
                using (SafeFileHandle marker = Open(markerPath, false, true)) workingEntries.Add(new Entry(markerPath, ReadInfo(marker)));
            }
            int total = workingEntries.Count;
            progress?.Invoke(0, total);
            foreach (Entry entry in workingEntries.Where(e => !e.IsDirectory && !Paths.Equals(e.Path, markerPath)).OrderBy(e => Paths.Equals(e.Path, Path.Combine(plan.Root, "system", "l2.exe")) ? 1 : 0))
            {
                RequireInside(plan.Root, entry.Path);
                CheckChain(Path.GetDirectoryName(entry.Path)!);
                using (SafeFileHandle handle = Open(entry.Path, true, false, false))
                {
                    NativeInfo info = ReadInfo(handle);
                    Match(entry, info, true);
                    DeleteHandle(handle, info);
                }
                progress?.Invoke(++completed, total);
            }
            foreach (Entry entry in plan.Entries.Where(e => e.IsDirectory && !Paths.Equals(e.Path, plan.Root)).OrderByDescending(e => e.Path.Length))
            {
                RequireInside(plan.Root, entry.Path);
                CheckChain(entry.Path);
                SafeFileHandle handle = directoryHandles[entry.Path];
                NativeInfo info = ReadInfo(handle);
                Match(entry, info, false);
                // A non-empty directory fails here. We never recursively delete
                // unplanned files or follow a replacement link.
                DeleteHandle(handle, info);
                handle.Dispose();
                directoryHandles.Remove(entry.Path);
                progress?.Invoke(++completed, total);
            }
            // Keep the path-bound marker until all game content and subfolders
            // are gone, allowing a later retry after a locked file or failure.
            Entry markerEntry = workingEntries.Single(e => Paths.Equals(e.Path, markerPath));
            CheckChain(plan.Root);
            if (Directory.GetFileSystemEntries(plan.Root).Any(p => !Paths.Equals(p, markerPath))) throw Changed();
            using (SafeFileHandle marker = Open(markerPath, true, false, false))
            {
                NativeInfo info = ReadInfo(marker); Match(markerEntry, info, true); DeleteHandle(marker, info);
            }
            progress?.Invoke(++completed, total);
            SafeFileHandle rootHandle = directoryHandles[plan.Root];
            NativeInfo rootInfo = ReadInfo(rootHandle);
            Match(plan.Entries.Single(e => Paths.Equals(e.Path, plan.Root)), rootInfo, false);
            DeleteHandle(rootHandle, rootInfo);
            rootHandle.Dispose(); directoryHandles.Remove(plan.Root);
            progress?.Invoke(++completed, total);
        }
        catch (GameUninstallException) { throw; }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is Win32Exception)
        { throw Failure(GameUninstallError.DeleteFailed, "Some game files could not be removed. Close the game and applications using this folder, then try again.", ex); }
        finally
        {
            foreach (SafeFileHandle handle in directoryHandles.Values) handle.Dispose();
            foreach (SafeFileHandle handle in ancestorHandles) handle.Dispose();
        }
    }

    static string ValidateRoot(string root, string launcherDirectory)
    {
        string game = Normalize(root);
        string launcher = Normalize(launcherDirectory);
        string drive = Path.GetPathRoot(game)!;
        if (Paths.Equals(game.TrimEnd('\\'), drive.TrimEnd('\\')))
            throw Failure(GameUninstallError.ProtectedPath, "A drive root cannot be removed.");
        if (new DriveInfo(drive).DriveType != DriveType.Fixed)
            throw Failure(GameUninstallError.ProtectedPath, "Choose a game folder on a local fixed drive.");
        if (!Directory.Exists(game)) throw Failure(GameUninstallError.InvalidPath, "The selected game folder does not exist.");
        CheckChain(game);
        RequireCanonicalRoot(game);
        if (IsAtOrAbove(game, launcher) || IsAtOrAbove(launcher, game))
            throw Failure(GameUninstallError.ProtectedPath, "The game and launcher must be in separate folders.");
        var forbiddenTrees = new[] { KnownFolder(Environment.SpecialFolder.Windows), KnownFolder(Environment.SpecialFolder.ProgramFiles), KnownFolder(Environment.SpecialFolder.ProgramFilesX86), Environment.GetEnvironmentVariable("ProgramW6432") ?? "" };
        foreach (string tree in forbiddenTrees.Where(p => !string.IsNullOrWhiteSpace(p)))
            if (IsAtOrAbove(game, Normalize(tree)) || IsAtOrAbove(Normalize(tree), game))
                throw Failure(GameUninstallError.ProtectedPath, "Windows and Program Files folders cannot be removed.");
        var known = new[] { Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.Favorites, Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.CommonDocuments, Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.Programs, Environment.SpecialFolder.Startup, Environment.SpecialFolder.Templates };
        foreach (Environment.SpecialFolder folder in known)
        {
            string path = KnownFolder(folder);
            if (!string.IsNullOrWhiteSpace(path) && IsAtOrAbove(game, Normalize(path)))
                throw Failure(GameUninstallError.ProtectedPath, "A Windows user folder or its parent cannot be removed.");
        }
        string profile = KnownFolder(Environment.SpecialFolder.UserProfile);
        string? profiles = string.IsNullOrWhiteSpace(profile) ? null : Path.GetDirectoryName(Normalize(profile));
        if (profiles != null && IsAtOrAbove(profiles, game))
        {
            string relative = game.Substring(profiles.Length).Trim('\\');
            string[] parts = relative.Split('\\');
            if (parts.Length <= 1 || (parts.Length == 2 && new[] { "Desktop", "Documents", "Downloads", "Music", "Pictures", "Videos", "AppData", "Favorites", "OneDrive", "Saved Games", "Contacts", "Links", "Searches" }.Contains(parts[1], Paths)))
                throw Failure(GameUninstallError.ProtectedPath, "A Windows user folder cannot be removed.");
        }
        return game;
    }

    static void RequireCanonicalRoot(string root)
    {
        // Lexical checks alone cannot identify 8.3 names or substituted drives.
        // The same target must have the exact DOS path that will be confirmed.
        // Reject aliases instead of silently expanding a destructive target.
        using (SafeFileHandle handle = Open(root, false, true))
        {
            ReadInfo(handle);
            var finalPath = new StringBuilder(512);
            uint length = GetFinalPathNameByHandle(handle, finalPath, (uint)finalPath.Capacity, 0);
            if (length >= finalPath.Capacity && length < 32768)
            {
                finalPath = new StringBuilder((int)length + 1);
                length = GetFinalPathNameByHandle(handle, finalPath, (uint)finalPath.Capacity, 0);
            }
            if (length == 0 || length >= finalPath.Capacity)
                throw Failure(GameUninstallError.InvalidPath, "The physical game folder path could not be confirmed.", new Win32Exception(Marshal.GetLastWin32Error()));
            string actual = finalPath.ToString();
            if (actual.StartsWith(@"\\?\", StringComparison.Ordinal)) actual = actual.Substring(4);
            if (!Paths.Equals(root, Normalize(actual)))
                throw Failure(GameUninstallError.InvalidPath, "Select the game folder using its full original path, not a short name or substituted drive.");
        }
    }

    static string KnownFolder(Environment.SpecialFolder folder)
    {
        string path = Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);
        if (!string.IsNullOrWhiteSpace(path)) return path;
        // Restricted execution environments can return an empty shell-folder
        // result. The standard profile fallback still protects its top level.
        if (folder == Environment.SpecialFolder.UserProfile) return Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
        if (folder == Environment.SpecialFolder.Windows) return Environment.GetEnvironmentVariable("SystemRoot") ?? "";
        if (folder == Environment.SpecialFolder.ProgramFiles) return Environment.GetEnvironmentVariable("ProgramFiles") ?? "";
        if (folder == Environment.SpecialFolder.ProgramFilesX86) return Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? "";
        return "";
    }

    static string Normalize(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length < 3 || !char.IsLetter(path[0]) || path[1] != ':' || (path[2] != '\\' && path[2] != '/') || path.Substring(2).Contains(':'))
            throw Failure(GameUninstallError.InvalidPath, "Use an absolute local drive path; network and device paths are not supported.");
        try
        {
            string full = Path.GetFullPath(path.Replace('/', '\\'));
            if (full.Substring(3).Split('\\').Any(p => p.EndsWith(".", StringComparison.Ordinal) || p.EndsWith(" ", StringComparison.Ordinal)))
                throw Failure(GameUninstallError.InvalidPath, "Ambiguous Windows paths are not supported.");
            return full.Length > 3 ? full.TrimEnd('\\') : full;
        }
        catch (GameUninstallException) { throw; }
        catch (Exception ex) { throw Failure(GameUninstallError.InvalidPath, "The game folder path is invalid.", ex); }
    }
    static bool IsAtOrAbove(string parent, string child) => Paths.Equals(parent, child) || child.StartsWith(parent.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
    static void RequireInside(string root, string path)
    {
        if (!Paths.Equals(path, Normalize(path)) || !IsAtOrAbove(root, path)) throw Failure(GameUninstallError.InvalidPath, "An entry is outside the confirmed game folder.");
    }
    static IEnumerable<string> Chain(string path)
    {
        var stack = new Stack<string>();
        string? current = path;
        while (current != null) { stack.Push(current); current = Path.GetDirectoryName(current); }
        return stack;
    }
    static void CheckChain(string path)
    {
        foreach (string item in Chain(path))
        {
            FileAttributes attrs = File.GetAttributes(item);
            if ((attrs & FileAttributes.ReparsePoint) != 0) throw Failure(GameUninstallError.ReparsePoint, "Linked folders are not supported. No link target will be removed.");
            if ((attrs & FileAttributes.Directory) == 0) throw Changed();
        }
    }
    static List<Entry> Scan(string root)
    {
        var entries = new List<Entry>();
        var pending = new Stack<string>(); pending.Push(root);
        while (pending.Count > 0)
        {
            string path = pending.Pop(); RequireInside(root, path); CheckChain(Path.GetDirectoryName(path)!);
            using (SafeFileHandle handle = Open(path, false, true))
            {
                NativeInfo info = ReadInfo(handle); ValidateInfo(info);
                var entry = new Entry(path, info); entries.Add(entry);
                if (entry.IsDirectory)
                    foreach (string child in Directory.GetFileSystemEntries(path)) pending.Push(child);
            }
        }
        return entries;
    }
    static bool FullGame(string root, List<Entry> entries)
    {
        var dirs = new HashSet<string>(entries.Where(e => e.IsDirectory).Select(e => e.Path), Paths);
        return dirs.Contains(Path.Combine(root, "system")) && dirs.Contains(Path.Combine(root, "SysTextures")) &&
            (dirs.Contains(Path.Combine(root, "Textures")) || dirs.Contains(Path.Combine(root, "Maps"))) &&
            entries.Any(e => !e.IsDirectory && Paths.Equals(e.Path, Path.Combine(root, "system", "l2.exe")));
    }
    static bool Recognized(string root, List<Entry> entries)
    {
        if (FullGame(root, entries)) return true;
        if (!HasMarker(root)) return false;
        foreach (Entry entry in entries.Where(e => !Paths.Equals(e.Path, root) && Paths.Equals(Path.GetDirectoryName(e.Path), root)))
            if (entry.IsDirectory ? !GameDirectories.Contains(Path.GetFileName(entry.Path)) : !PartialRootFiles.Contains(Path.GetFileName(entry.Path))) return false;
        return true;
    }
    static bool HasMarker(string root)
    {
        string marker = Path.Combine(root, MarkerName);
        if (!File.Exists(marker)) return false;
        if ((File.GetAttributes(marker) & FileAttributes.ReparsePoint) != 0) throw Failure(GameUninstallError.ReparsePoint, "The game marker cannot be a link.");
        var info = new FileInfo(marker);
        return info.Length < 2048 && string.Equals(File.ReadAllText(marker, Encoding.UTF8), MarkerHeader + root, StringComparison.OrdinalIgnoreCase);
    }
    static void WriteMarker(string root)
    {
        using (var stream = new FileStream(Path.Combine(root, MarkerName), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            byte[] bytes = Encoding.UTF8.GetBytes(MarkerHeader + root);
            stream.Write(bytes, 0, bytes.Length);
        }
    }
    static void ValidateInfo(NativeInfo info)
    {
        if ((info.Attributes & (uint)FileAttributes.ReparsePoint) != 0) throw Failure(GameUninstallError.ReparsePoint, "Links and junctions cannot be removed as game content.");
        if ((info.Attributes & (uint)FileAttributes.Directory) == 0 && info.NumberOfLinks != 1)
            throw Failure(GameUninstallError.ReparsePoint, "Hard-linked game files must be removed manually.");
    }
    static void Match(Entry expected, NativeInfo actual, bool checkContent)
    {
        ValidateInfo(actual);
        NativeInfo before = expected.Info;
        if (before.VolumeSerial != actual.VolumeSerial || before.FileIndexHigh != actual.FileIndexHigh || before.FileIndexLow != actual.FileIndexLow || ((before.Attributes ^ actual.Attributes) & (uint)FileAttributes.Directory) != 0 ||
            (checkContent && (before.SizeHigh != actual.SizeHigh || before.SizeLow != actual.SizeLow || before.LastWrite.High != actual.LastWrite.High || before.LastWrite.Low != actual.LastWrite.Low))) throw Changed();
    }
    static SafeFileHandle Open(string path, bool delete, bool shareDelete, bool shareWrite = true)
    {
        uint access = 0x80u | (delete ? 0x10000u | 0x100u : 0u); // READ_ATTRIBUTES, DELETE, WRITE_ATTRIBUTES
        SafeFileHandle handle = CreateFile(path, access, 1u | (shareWrite ? 2u : 0u) | (shareDelete ? 4u : 0u), IntPtr.Zero, 3, 0x02000000u | 0x00200000u, IntPtr.Zero);
        if (handle.IsInvalid) { int error = Marshal.GetLastWin32Error(); handle.Dispose(); throw Failure(GameUninstallError.AccessDenied, "Cannot safely open: " + path, new Win32Exception(error)); }
        return handle;
    }
    static NativeInfo ReadInfo(SafeFileHandle handle)
    {
        if (!GetFileInformationByHandle(handle, out NativeInfo info)) throw new Win32Exception(Marshal.GetLastWin32Error());
        ValidateInfo(info); return info;
    }
    static void DeleteHandle(SafeFileHandle handle, NativeInfo info)
    {
        if ((info.Attributes & (uint)FileAttributes.ReadOnly) != 0)
        {
            var basic = new BasicInfo { Attributes = info.Attributes & ~(uint)FileAttributes.ReadOnly };
            if (basic.Attributes == 0) basic.Attributes = (uint)FileAttributes.Normal;
            if (!SetFileBasicInfo(handle, 0, ref basic, (uint)Marshal.SizeOf(typeof(BasicInfo)))) throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        var disposition = new Disposition { Delete = 1 };
        if (!SetFileDisposition(handle, 4, ref disposition, 1)) throw new Win32Exception(Marshal.GetLastWin32Error());
    }
    static GameUninstallException Changed() => Failure(GameUninstallError.Changed, "The game folder changed after confirmation. Close the game and updater, then start uninstall again.");
    static GameUninstallException Failure(GameUninstallError code, string message, Exception? inner = null) => new(code, message, inner);

    [StructLayout(LayoutKind.Sequential)] internal struct NativeTime { public uint Low, High; }
    [StructLayout(LayoutKind.Sequential)] internal struct NativeInfo { public uint Attributes; public NativeTime Creation, LastAccess, LastWrite; public uint VolumeSerial, SizeHigh, SizeLow, NumberOfLinks, FileIndexHigh, FileIndexLow; }
    [StructLayout(LayoutKind.Sequential)] struct BasicInfo { public long Creation, LastAccess, LastWrite, Change; public uint Attributes; }
    [StructLayout(LayoutKind.Sequential)] struct Disposition { public byte Delete; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] static extern bool GetFileInformationByHandle(SafeFileHandle handle, out NativeInfo info);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder path, uint length, uint flags);
    [DllImport("kernel32.dll", EntryPoint = "SetFileInformationByHandle", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] static extern bool SetFileBasicInfo(SafeFileHandle handle, int infoClass, ref BasicInfo info, uint size);
    [DllImport("kernel32.dll", EntryPoint = "SetFileInformationByHandle", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] static extern bool SetFileDisposition(SafeFileHandle handle, int infoClass, ref Disposition info, uint size);
}
