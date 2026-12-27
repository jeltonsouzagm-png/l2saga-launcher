namespace Saga.Updater;

internal static class SafePaths
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "CLOCK$", "CONIN$", "CONOUT$",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        "COM¹", "COM²", "COM³", "LPT¹", "LPT²", "LPT³"
    };

    public static string ValidateRelative(string? path)
    {
        if (path is null || string.IsNullOrWhiteSpace(path) || path.Length > 1024 || path.IndexOf('\\') >= 0 || path.StartsWith("/", StringComparison.Ordinal))
            throw new InvalidDataException("Caminho inválido no servidor de atualização.");
        if (path!.Equals(".saga-updater.lock", StringComparison.OrdinalIgnoreCase) || path.IndexOf(".saga-", StringComparison.OrdinalIgnoreCase) >= 0)
            throw new InvalidDataException("O índice contém um nome reservado pelo atualizador.");
        foreach (var part in path.Split('/'))
        {
            if (part.Length == 0 || part.Length > 255 || part is "." or ".." ||
                part.EndsWith(".", StringComparison.Ordinal) || part.EndsWith(" ", StringComparison.Ordinal) ||
                part.Any(c => c < 32 || "<>:\"|?*".IndexOf(c) >= 0) || Reserved.Contains(part.Split('.')[0].TrimEnd(' ')))
                throw new InvalidDataException($"Caminho inseguro no servidor: {path}");
        }
        return path;
    }

    public static string GetRoot(string root)
    {
        if (!PortableFiles.IsFullyQualified(root))
            throw new ArgumentException("Selecione uma pasta absoluta para o jogo.", nameof(root));
        var result = PortableFiles.TrimEndingSeparator(Path.GetFullPath(root));
        AssertNoReparsePoints(result);
        return result;
    }

    public static string Resolve(string root, string relative)
    {
        ValidateRelative(relative);
        var target = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
        if (!IsInside(target, root)) throw new InvalidDataException("O arquivo está fora da pasta do jogo.");
        AssertNoReparsePoints(target);
        return target;
    }

    public static bool IsInside(string path, string root) =>
        path.StartsWith(PortableFiles.EndsInSeparator(root) ? root : root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    public static string ValidateCache(string path, string gameRoot)
    {
        if (!PortableFiles.IsFullyQualified(path)) throw new ArgumentException("O cache precisa de um caminho absoluto.", nameof(path));
        var result = Path.GetFullPath(path);
        if (string.Equals(result, gameRoot, StringComparison.OrdinalIgnoreCase) || IsInside(result, gameRoot))
            throw new ArgumentException("O cache deve ficar fora da pasta do jogo.", nameof(path));
        AssertNoReparsePoints(result);
        return result;
    }

    // Check every existing ancestor, including the file itself: junctions and symbolic links
    // could otherwise redirect a legitimate manifest path outside the selected game folder.
    public static void AssertNoReparsePoints(string path)
    {
        string? current = Path.GetFullPath(path);
        while (current is not null)
        {
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException($"Links simbólicos e junções não são permitidos: {current}");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            current = Path.GetDirectoryName(current);
        }
    }

    public static void ValidateHttp(Uri uri, string name)
    {
        if (!uri.IsAbsoluteUri || uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment))
            throw new ArgumentException("O endereço deve usar HTTPS, sem credenciais ou fragmento.", name);
    }

    public static bool SameOrigin(Uri a, Uri b) =>
        a.Scheme.Equals(b.Scheme, StringComparison.OrdinalIgnoreCase) &&
        a.IdnHost.Equals(b.IdnHost, StringComparison.OrdinalIgnoreCase) && a.Port == b.Port;

    public static Uri FileUri(Uri baseUri, string path)
    {
        ValidateRelative(path);
        var result = new Uri(baseUri, string.Join("/", path.Split('/').Select(Uri.EscapeDataString)));
        if (!SameOrigin(baseUri, result) || !result.AbsolutePath.StartsWith(baseUri.AbsolutePath, StringComparison.Ordinal))
            throw new InvalidDataException("O arquivo aponta para fora do servidor configurado.");
        return result;
    }

    public static Uri DownloadEndpointUri(Uri manifestUri, string endpoint)
    {
        // Endpoint is a relative file path beneath the manifest's directory. Escaping
        // every segment prevents percent-encoded traversal and query injection.
        ValidateRelative(endpoint);
        if (endpoint.IndexOf('#') >= 0 || endpoint.IndexOf('%') >= 0)
            throw new InvalidDataException("O endpoint de download não pode conter fragmento ou escapes de URL.");
        var directory = new Uri(manifestUri, ".");
        return FileUri(directory, endpoint);
    }

    public static Uri DownloadUri(Uri? endpoint, Uri baseUri, FileUpdate file)
    {
        if (file.Download is not null) return FileUri(baseUri, file.Download.Path);
        if (endpoint is null) return FileUri(baseUri, file.Path);
        ValidateRelative(file.Path);
        return new Uri(endpoint.AbsoluteUri + "?path=" + Uri.EscapeDataString(file.Path) +
            "&sha256=" + Uri.EscapeDataString(file.Sha256));
    }
}
