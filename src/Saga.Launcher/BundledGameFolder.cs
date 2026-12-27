using System;
using System.Collections.Generic;
using System.IO;
using System.Security;

namespace Saga.Launcher;

// Recognizes only the documented package layouts. Detection is read-only and
// depends on the executable's directory, never the process working directory.
internal static class BundledGameFolder
{
    internal static string? Find(string launcherDirectory)
    {
        try
        {
            if (!IsLocalAbsolutePath(launcherDirectory)) return null;
            string directory = GameFolder.Normalize(launcherDirectory);
            if (!Directory.Exists(directory) || !HasPlainDirectoryChain(directory)) return null;
            if (IsClient(directory)) return directory;
            if (!string.Equals(Path.GetFileName(directory), "Launcher", StringComparison.OrdinalIgnoreCase)) return null;
            string? parent = Path.GetDirectoryName(directory);
            return parent != null && IsClient(parent) ? parent : null;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException ||
            ex is ArgumentException || ex is NotSupportedException)
        {
            return null;
        }
    }

    // A previously recognized package remains bound to its own directory when
    // files are missing, so repair never becomes an installation elsewhere.
    internal static string? Restore(string launcherDirectory, string rememberedRoot)
    {
        try
        {
            if (!IsLocalAbsolutePath(launcherDirectory) || !IsLocalAbsolutePath(rememberedRoot)) return null;
            string directory = GameFolder.Normalize(launcherDirectory);
            string root = GameFolder.Normalize(rememberedRoot);
            bool beside = string.Equals(root, directory, StringComparison.OrdinalIgnoreCase);
            bool parent = string.Equals(Path.GetFileName(directory), "Launcher", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(root, Path.GetDirectoryName(directory), StringComparison.OrdinalIgnoreCase);
            if ((!beside && !parent) || !AllowedRoot(root) || !HasPlainDirectoryChain(directory) || !HasPlainDirectoryChain(root)) return null;
            foreach (string name in new[] { "system", "SysTextures", "Textures", "Maps" })
                if (!MissingOrPlain(Path.Combine(root, name), directory: true)) return null;
            return MissingOrPlain(Path.Combine(root, "system", "l2.exe"), directory: false) ? root : null;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException ||
            ex is ArgumentException || ex is NotSupportedException)
        {
            return null;
        }
    }

    static bool MissingOrPlain(string path, bool directory)
    {
        try
        {
            FileAttributes attributes = File.GetAttributes(path);
            return (attributes & FileAttributes.ReparsePoint) == 0 && ((attributes & FileAttributes.Directory) != 0) == directory;
        }
        catch (FileNotFoundException) { return true; }
        catch (DirectoryNotFoundException) { return true; }
    }

    static bool IsClient(string root)
    {
        if (!AllowedRoot(root) || !HasPlainDirectoryChain(root)) return false;
        string system = Path.Combine(root, "system");
        string executable = Path.Combine(system, "l2.exe");
        if (!PlainDirectory(system) || !PlainFile(executable) || !PlainDirectory(Path.Combine(root, "SysTextures"))) return false;
        string textures = Path.Combine(root, "Textures");
        string maps = Path.Combine(root, "Maps");
        // An existing linked data folder is not a package we can safely adopt.
        if (ExistsAsLink(textures) || ExistsAsLink(maps)) return false;
        return PlainDirectory(textures) || PlainDirectory(maps);
    }

    static bool AllowedRoot(string root)
    {
        if (GameFolder.IsRoot(root)) return false;
        foreach (string path in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetEnvironmentVariable("ProgramW6432") ?? ""
        })
        {
            if (string.IsNullOrWhiteSpace(path)) continue;
            string protectedRoot = GameFolder.Normalize(path);
            if (AtOrAbove(root, protectedRoot) || AtOrAbove(protectedRoot, root)) return false;
        }
        foreach (Environment.SpecialFolder special in new[]
        {
            Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.DesktopDirectory,
            Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyMusic,
            Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos,
            Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.CommonDesktopDirectory,
            Environment.SpecialFolder.CommonDocuments, Environment.SpecialFolder.Favorites,
            Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.Programs, Environment.SpecialFolder.Startup
        })
        {
            string path = Environment.GetFolderPath(special);
            if (!string.IsNullOrWhiteSpace(path) && AtOrAbove(root, GameFolder.Normalize(path))) return false;
        }
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(profile)) profile = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
        if (!string.IsNullOrWhiteSpace(profile))
        {
            string? profiles = Path.GetDirectoryName(GameFolder.Normalize(profile));
            if (profiles != null && AtOrAbove(profiles, root))
            {
                string[] parts = root.Substring(profiles.Length).Trim('\\').Split('\\');
                if (parts.Length <= 1) return false;
                if (parts.Length == 2 && new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { "Desktop", "Documents", "Downloads", "Music", "Pictures", "Videos", "AppData", "Favorites", "OneDrive", "Saved Games", "Contacts", "Links", "Searches" }.Contains(parts[1])) return false;
            }
        }
        return true;
    }

    static bool IsLocalAbsolutePath(string value) => !string.IsNullOrWhiteSpace(value) && value.Length >= 3 &&
        char.IsLetter(value[0]) && value[1] == ':' && (value[2] == '\\' || value[2] == '/') && value.Substring(2).IndexOf(':') < 0;

    static bool AtOrAbove(string parent, string child) => string.Equals(parent, child, StringComparison.OrdinalIgnoreCase) ||
        child.StartsWith(parent.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);

    static bool HasPlainDirectoryChain(string path)
    {
        for (string? current = path; current != null; current = Path.GetDirectoryName(current))
            if (!PlainDirectory(current)) return false;
        return true;
    }

    static bool PlainDirectory(string path) => Directory.Exists(path) &&
        (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == FileAttributes.Directory;

    static bool PlainFile(string path) => File.Exists(path) &&
        (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0;

    static bool ExistsAsLink(string path)
    {
        try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }
}
