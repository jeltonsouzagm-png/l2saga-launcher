using System.Security.Cryptography;

namespace Saga.Updater;

internal static class PortableFiles
{
    public static long Clamp(long value, long minimum, long maximum) => Math.Max(minimum, Math.Min(maximum, value));
    public static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "");

    public static async Task<string> HashAsync(Stream input, CancellationToken token)
    {
        using var hash = SHA256.Create();
        var buffer = new byte[128 * 1024];
        int read;
        while ((read = await input.ReadAsync(buffer, 0, buffer.Length, token).ConfigureAwait(false)) != 0)
            hash.TransformBlock(buffer, 0, read, buffer, 0);
        hash.TransformFinalBlock(new byte[0], 0, 0);
        return Hex(hash.Hash!);
    }

    public static void Commit(string temporary, string destination)
    {
        // Both paths are on the same volume. Never delete the old destination first:
        // replacement must remain atomic and a failure must retain the installed file.
        if (File.Exists(destination)) File.Replace(temporary, destination, null);
        else File.Move(temporary, destination);
    }

    public static bool EndsInSeparator(string path) => path.Length > 0 &&
        (path[path.Length - 1] == Path.DirectorySeparatorChar || path[path.Length - 1] == Path.AltDirectorySeparatorChar);

    public static string TrimEndingSeparator(string path)
    {
        int rootLength = (Path.GetPathRoot(path) ?? "").Length;
        while (path.Length > rootLength && EndsInSeparator(path)) path = path.Substring(0, path.Length - 1);
        return path;
    }

    public static bool IsFullyQualified(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path)) return false;
        if (Path.DirectorySeparatorChar != '\\') return path.StartsWith("/", StringComparison.Ordinal);
        if (path.Length >= 3 && char.IsLetter(path[0]) && path[1] == ':' && (path[2] == '\\' || path[2] == '/')) return true;
        // UNC paths must name both server and share; reject device namespaces.
        if (!path.StartsWith("\\\\", StringComparison.Ordinal) || path.StartsWith("\\\\?\\", StringComparison.Ordinal) ||
            path.StartsWith("\\\\.\\", StringComparison.Ordinal)) return false;
        var parts = path.Substring(2).Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2;
    }
}
