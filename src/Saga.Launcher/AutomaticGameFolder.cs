using System;
using System.Collections.Generic;
using System.IO;
using System.Security;

namespace Saga.Launcher;

internal enum AutomaticGameFolderFailure { NoFixedDrive, InsufficientSpace, NoWritableFolder }

internal sealed class InsufficientGameSpaceException : IOException
{
    public long RequiredBytes { get; }
    public long AvailableBytes { get; }

    public InsufficientGameSpaceException(long requiredBytes, long availableBytes)
        : base("The selected drive does not have enough free space for the game.")
    {
        RequiredBytes = requiredBytes;
        AvailableBytes = availableBytes;
    }
}

internal sealed class AutomaticGameFolderException : IOException
{
    public AutomaticGameFolderFailure Reason { get; }
    public long RequiredBytes { get; }
    public long AvailableBytes { get; }

    public AutomaticGameFolderException(AutomaticGameFolderFailure reason, long requiredBytes, long availableBytes)
        : base("No suitable automatic game folder could be created.")
    {
        Reason = reason;
        RequiredBytes = requiredBytes;
        AvailableBytes = availableBytes;
    }
}

// The injectable drive description keeps tests on scratch directories, without creating C:\L2SagaClub.
internal sealed class AutomaticGameDrive
{
    public string Name { get; }
    public string RootPath { get; }
    public bool IsFixed { get; }
    public bool IsReady { get; }
    public Func<long> AvailableFreeSpace { get; }

    public AutomaticGameDrive(string name, string rootPath, Func<long> availableFreeSpace, bool isFixed = true, bool isReady = true)
    {
        Name = name;
        RootPath = rootPath;
        AvailableFreeSpace = availableFreeSpace;
        IsFixed = isFixed;
        IsReady = isReady;
    }
}

internal static class AutomaticGameFolder
{
    private const long MinimumMargin = 2L * 1024 * 1024 * 1024;

    public static long RequiredFreeBytes(long contentBytes)
    {
        if (contentBytes < 0) throw new ArgumentOutOfRangeException(nameof(contentBytes));
        long tenPercent = contentBytes / 10 + (contentBytes % 10 == 0 ? 0 : 1);
        return checked(contentBytes + Math.Max(MinimumMargin, tenPercent));
    }

    public static void EnsureSpace(string path, long contentBytes)
    {
        EnsureSpace(path, contentBytes, candidate => new DriveInfo(Path.GetPathRoot(GameFolder.Normalize(candidate))).AvailableFreeSpace);
    }

    internal static void EnsureSpace(string path, long contentBytes, Func<string, long> availableSpace)
    {
        long required = RequiredFreeBytes(contentBytes);
        long available = availableSpace(path);
        if (available < required) throw new InsufficientGameSpaceException(required, available);
    }

    // requiredBytes already includes the margin returned by RequiredFreeBytes.
    public static string Create(long requiredBytes)
    {
        return Create(requiredBytes, GetDrives(), UserFolder(), GameFolder.EnsureWritable);
    }

    internal static IReadOnlyList<AutomaticGameDrive> GetDrives()
    {
        var drives = new List<AutomaticGameDrive>();
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType == DriveType.Fixed && drive.IsReady)
                    drives.Add(new AutomaticGameDrive(drive.Name, drive.RootDirectory.FullName, () => drive.AvailableFreeSpace));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
        }
        drives.Sort(CompareDrives);
        return drives.AsReadOnly();
    }

    private static string UserFolder()
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return string.IsNullOrWhiteSpace(profile) ? "" : Path.Combine(profile, "L2SagaClub", "Game");
    }

    public static string CreateOnDrive(long requiredBytes, AutomaticGameDrive drive)
    {
        return CreateOnDrive(requiredBytes, drive, UserFolder(), GameFolder.EnsureWritable);
    }

    internal static string CreateOnDrive(long requiredBytes, AutomaticGameDrive drive, string userFolder, Action<string> ensureWritable)
    {
        if (drive is null) throw new ArgumentNullException(nameof(drive));
        return CreateFromDrives(requiredBytes, new[] { drive }, userFolder, ensureWritable);
    }

    internal static string Create(long requiredBytes, IEnumerable<AutomaticGameDrive> availableDrives, string userFolder, Action<string> ensureWritable)
    {
        var automaticDrives = new List<AutomaticGameDrive>();
        foreach (AutomaticGameDrive drive in availableDrives)
            if (DrivePriority(drive.Name) < 2) automaticDrives.Add(drive);
        return CreateFromDrives(requiredBytes, automaticDrives, userFolder, ensureWritable);
    }

    private static string CreateFromDrives(long requiredBytes, IEnumerable<AutomaticGameDrive> availableDrives, string userFolder, Action<string> ensureWritable)
    {
        if (requiredBytes < 0) throw new ArgumentOutOfRangeException(nameof(requiredBytes));
        var drives = new List<AutomaticGameDrive>();
        foreach (AutomaticGameDrive drive in availableDrives)
            if (drive.IsFixed && drive.IsReady) drives.Add(drive);
        drives.Sort(CompareDrives);

        long mostAvailable = 0;
        foreach (AutomaticGameDrive drive in drives)
        {
            try
            {
                long available = drive.AvailableFreeSpace();
                mostAvailable = Math.Max(mostAvailable, available);
                if (available < requiredBytes) continue;
                string standardFolder = Path.Combine(drive.RootPath, "L2SagaClub");
                string? result = TryCreate(standardFolder, requiredBytes, drive, ensureWritable);
                if (result != null) return result;

                // A redirected user profile is considered only on the matching fixed drive.
                if (!string.IsNullOrWhiteSpace(userFolder) && IsOnDrive(userFolder, drive.RootPath))
                {
                    result = TryCreate(userFolder, requiredBytes, drive, ensureWritable);
                    if (result != null) return result;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
        }

        // Refresh the failure details if another application consumed space while probing.
        bool spaceReadSucceeded = false;
        mostAvailable = 0;
        foreach (AutomaticGameDrive drive in drives)
        {
            try
            {
                mostAvailable = Math.Max(mostAvailable, drive.AvailableFreeSpace());
                spaceReadSucceeded = true;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
        }
        AutomaticGameFolderFailure reason = drives.Count == 0 ? AutomaticGameFolderFailure.NoFixedDrive
            : spaceReadSucceeded && mostAvailable < requiredBytes ? AutomaticGameFolderFailure.InsufficientSpace
            : AutomaticGameFolderFailure.NoWritableFolder;
        throw new AutomaticGameFolderException(reason, requiredBytes, mostAvailable);
    }

    private static string? TryCreate(string preferred, long requiredBytes, AutomaticGameDrive drive, Action<string> ensureWritable)
    {
        try
        {
            string normalized = GameFolder.Normalize(preferred);
            EnsureNoReparsePoints(Path.GetDirectoryName(normalized)!);
            for (int suffix = 1; suffix <= 1000; suffix++)
            {
                string candidate = suffix == 1 ? normalized : normalized + " " + suffix;
                // Never reuse an unknown installation or alter its files.
                EnsureNoReparsePoints(candidate);
                if (File.Exists(candidate) || DirectoryHasContents(candidate)) continue;
                if (drive.AvailableFreeSpace() < requiredBytes) return null;
                ensureWritable(candidate);
                EnsureNoReparsePoints(candidate);
                if (!DirectoryHasContents(candidate)) return candidate;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (SecurityException) { }
        return null;
    }

    private static bool DirectoryHasContents(string path)
    {
        if (!Directory.Exists(path)) return false;
        using (IEnumerator<string> entries = Directory.EnumerateFileSystemEntries(path).GetEnumerator()) return entries.MoveNext();
    }

    internal static void EnsureNoReparsePoints(string path)
    {
        EnsureNoReparsePoints(path, File.GetAttributes);
    }

    internal static void EnsureNoReparsePoints(string path, Func<string, FileAttributes> getAttributes)
    {
        string? current = GameFolder.Normalize(path);
        while (!string.IsNullOrEmpty(current))
        {
            try
            {
                if ((getAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("The automatic game folder cannot use a redirected directory.");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            current = Path.GetDirectoryName(current);
        }
    }

    private static bool IsOnDrive(string path, string root)
    {
        string prefix = GameFolder.Normalize(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return GameFolder.Normalize(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    private static int DrivePriority(string name)
    {
        if (name.StartsWith("C:", StringComparison.OrdinalIgnoreCase)) return 0;
        if (name.StartsWith("D:", StringComparison.OrdinalIgnoreCase)) return 1;
        return 2;
    }

    private static int CompareDrives(AutomaticGameDrive a, AutomaticGameDrive b)
    {
        int priority = DrivePriority(a.Name).CompareTo(DrivePriority(b.Name));
        return priority != 0 ? priority : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
    }
}
