using System;
using System.IO;

namespace Saga.Launcher;

internal static class GameFolder
{
    public static string Normalize(string path)
    {
        string full = Path.GetFullPath(path);
        string root = Path.GetPathRoot(full) ?? "";
        return full.Length > root.Length ? full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : full;
    }

    public static bool IsRoot(string path)
    {
        string full = Normalize(path);
        return string.Equals(full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            (Path.GetPathRoot(full) ?? "").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
    }

    public static void EnsureWritable(string path)
    {
        string folder = Normalize(path);
        if (IsRoot(folder)) throw new ArgumentException("Choose a game subfolder instead of a drive root.", nameof(path));
        Directory.CreateDirectory(folder);
        string probe = Path.Combine(folder, ".saga-write-" + Guid.NewGuid().ToString("N"));
        using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
    }
}
