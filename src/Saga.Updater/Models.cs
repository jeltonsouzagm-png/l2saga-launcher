namespace Saga.Updater;

public enum UpdatePhase { Checking, Downloading, Complete }

public sealed record UpdateProgress(UpdatePhase Phase, string CurrentFile, int CompletedFiles,
    int TotalFiles, long BytesTransferred, long TotalBytes)
{
    /// <summary>HTTP payload bytes read, including failed attempts; excludes HTTP headers.</summary>
    public long NetworkBytesTransferred { get; init; }
}

public sealed record FileUpdate(string Path, long Size, string Sha256)
{
    internal WireDownload? Download { get; init; }
}

internal sealed record WireDownload(string Path, string Encoding, long Size, string Sha256);

public sealed class UpdatePlan
{
    internal UpdatePlan(UpdateEngine owner, string gameRoot, string cachePath, Uri baseUri, Uri? downloadEndpoint,
        CacheDocument cache, IReadOnlyList<FileUpdate> files, int totalFiles)
    {
        Owner = owner;
        GameRoot = gameRoot;
        CachePath = cachePath;
        BaseUri = baseUri;
        DownloadEndpoint = downloadEndpoint;
        Cache = cache;
        FilesToDownload = files;
        TotalFiles = totalFiles;
        TotalBytes = files.Aggregate(0L, (sum, file) => checked(sum + file.Size));
    }

    public IReadOnlyList<FileUpdate> FilesToDownload { get; }
    public long TotalBytes { get; }
    public int TotalFiles { get; }
    public int CheckedFiles => TotalFiles;
    public bool IsUpToDate => FilesToDownload.Count == 0;
    internal UpdateEngine Owner { get; }
    internal string GameRoot { get; }
    internal string CachePath { get; }
    internal Uri BaseUri { get; }
    internal Uri? DownloadEndpoint { get; }
    internal CacheDocument Cache { get; }
}

internal sealed class ManifestDocument
{
    public int Version { get; set; }
    public string? DownloadEndpoint { get; set; }
    public List<ManifestFile>? Files { get; set; }
}

internal sealed class ManifestFile
{
    public string? Path { get; set; }
    public long Size { get; set; }
    public string? Sha256 { get; set; }
}

internal sealed class CacheDocument
{
    public int Version { get; set; } = 1;
    public string Scope { get; set; } = "";
    public Dictionary<string, CacheEntry> Files { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

internal sealed record CacheEntry(string Sha256, long Size, long LastWriteUtcTicks);
