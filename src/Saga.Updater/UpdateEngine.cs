using System.Net;
using System.Net.Http;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace Saga.Updater;

/// <summary>Incremental, SHA-256 verified patching. Supply an HttpClient whose handler has
/// AllowAutoRedirect=false and AutomaticDecompression=None; this engine validates gzip itself.</summary>
public sealed class UpdateEngine
{
    private const int MaximumManifestBytes = 32 * 1024 * 1024;
    private const int MaximumFiles = 100_000;
    private static readonly JsonSerializerSettings JsonOptions = new()
    {
        TypeNameHandling = TypeNameHandling.None, DateParseHandling = DateParseHandling.None,
        MetadataPropertyHandling = MetadataPropertyHandling.Ignore, MaxDepth = 64
    };
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    private readonly HttpClient _http;
    private readonly int _parallelism;
    private readonly Action<string>? _validateDestination;
    private readonly SemaphoreSlim _operation = new(1, 1);
    private readonly SemaphoreSlim _cacheWrite = new(1, 1);

    /// <param name="validateDestination">Optional host policy for an absolute resolved file
    /// destination. Throw to reject the manifest or update; never silently skip a file.
    /// The callback must be thread-safe because it is also checked by download workers.</param>
    public UpdateEngine(HttpClient http, int parallelism = 4, Action<string>? validateDestination = null)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _parallelism = Math.Max(1, Math.Min(8, parallelism));
        _validateDestination = validateDestination;
    }

    /// <summary>Reads a fresh, validated manifest and returns the full client's decoded size.
    /// This does not create a game folder or download game files. Recheck the actual update
    /// plan before installing, since the publication can change after this request.</summary>
    public async Task<long> GetInstallationSizeAsync(Uri manifestUri, Uri baseUri,
        CancellationToken cancellationToken = default)
    {
        await _operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            baseUri = ValidateManifestLocation(manifestUri, baseUri);
            var manifest = await ReadManifestAsync(manifestUri, baseUri, cancellationToken).ConfigureAwait(false);
            long size = 0;
            foreach (var file in manifest.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try { size = checked(size + file.Size); }
                catch (OverflowException ex) { throw new InvalidDataException("Tamanho total inválido.", ex); }
            }
            return size;
        }
        finally { _operation.Release(); }
    }

    public async Task<UpdatePlan> CheckAsync(Uri manifestUri, Uri baseUri, string gameRoot, string cachePath,
        bool fullVerify = false, IProgress<UpdateProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        await _operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            baseUri = ValidateManifestLocation(manifestUri, baseUri);
            gameRoot = SafePaths.GetRoot(gameRoot);
            if (!Directory.Exists(gameRoot)) throw new DirectoryNotFoundException("A pasta do jogo não existe.");
            cachePath = SafePaths.ValidateCache(cachePath, gameRoot);
            using var rootLock = AcquireRootLock(gameRoot);

            progress?.Report(new(UpdatePhase.Checking, "Conectando ao servidor", 0, 0, 0, 0));
            var manifest = await ReadManifestAsync(manifestUri, baseUri, cancellationToken).ConfigureAwait(false);
            var files = manifest.Files;
            var downloadEndpoint = manifest.DownloadEndpoint;
            // Validate the complete snapshot before touching any destination or cached result.
            foreach (var file in files) ResolveDestination(gameRoot, file.Path);
            var scope = gameRoot.ToUpperInvariant() + "\n" + baseUri.AbsoluteUri + "\n" + manifestUri.AbsoluteUri;
            var cache = await ReadCacheAsync(cachePath, scope, cancellationToken).ConfigureAwait(false);
            if (fullVerify)
            {
                cache.Files.Clear();
                // Persist invalidation before hashing: interrupted full verification must not
                // leave formerly trusted metadata that could hide a detected corrupt file.
                await SaveCacheAsync(cachePath, cache, CancellationToken.None).ConfigureAwait(false);
            }
            var paths = new HashSet<string>(files.Select(f => f.Path), StringComparer.OrdinalIgnoreCase);
            foreach (var stale in cache.Files.Keys.Where(key => !paths.Contains(key)).ToArray()) cache.Files.Remove(stale);
            var pending = new List<FileUpdate>();
            try
            {
                var checkedCount = 0;
                foreach (var file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var target = ResolveDestination(gameRoot, file.Path);
                    bool valid = false;
                    if (File.Exists(target))
                    {
                        var info = new FileInfo(target);
                        if (info.Length == file.Size)
                        {
                            if (!fullVerify && cache.Files.TryGetValue(file.Path, out var entry) &&
                                entry.Sha256.Equals(file.Sha256, StringComparison.OrdinalIgnoreCase) &&
                                entry.Size == info.Length && entry.LastWriteUtcTicks == info.LastWriteTimeUtc.Ticks)
                            {
                                valid = true;
                            }
                            else
                            {
                                var initialTime = info.LastWriteTimeUtc.Ticks;
                                // Remove the stale entry before work that can fail or be cancelled.
                                cache.Files.Remove(file.Path);
                                using var input = new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read,
                                    128 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
                                var hash = await PortableFiles.HashAsync(input, cancellationToken).ConfigureAwait(false);
                                info.Refresh();
                                valid = info.Exists && info.Length == file.Size && info.LastWriteTimeUtc.Ticks == initialTime &&
                                    hash.Equals(file.Sha256, StringComparison.OrdinalIgnoreCase);
                            }
                        }
                        if (valid) cache.Files[file.Path] = new(file.Sha256, info.Length, info.LastWriteTimeUtc.Ticks);
                    }
                    if (!valid)
                    {
                        cache.Files.Remove(file.Path);
                        pending.Add(file);
                    }
                    progress?.Report(new(UpdatePhase.Checking, file.Path, ++checkedCount, files.Count, 0, 0));
                }
            }
            finally
            {
                await SaveCacheAsync(cachePath, cache, CancellationToken.None).ConfigureAwait(false);
            }
            var plan = new UpdatePlan(this, gameRoot, cachePath, baseUri, downloadEndpoint, cache, pending.AsReadOnly(), files.Count);
            if (plan.IsUpToDate) progress?.Report(new(UpdatePhase.Complete, "Arquivos verificados", files.Count, files.Count, 0, 0));
            return plan;
        }
        finally { _operation.Release(); }
    }

    public async Task ApplyAsync(UpdatePlan plan, IProgress<UpdateProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        if (!ReferenceEquals(plan.Owner, this)) throw new ArgumentException("O plano pertence a outra sessão de atualização.", nameof(plan));
        await _operation.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            SafePaths.AssertNoReparsePoints(plan.GameRoot);
            SafePaths.ValidateCache(plan.CachePath, plan.GameRoot);
            using var rootLock = AcquireRootLock(plan.GameRoot);
            // Revalidate the whole pending set before workers can download or replace
            // anything, even when the host policy changed after CheckAsync returned.
            foreach (var file in plan.FilesToDownload) ResolveDestination(plan.GameRoot, file.Path);
            int completed = 0;
            long transferred = 0;
            long networkTransferred = 0;
            var progressLock = new object();
            void ReportProgress(UpdatePhase phase, string path)
            {
                // Serialize snapshots so concurrent file callbacks cannot deliver an older
                // network counter after a newer one. Network bytes never roll back on retry.
                lock (progressLock)
                    progress?.Report(new(phase, path, Volatile.Read(ref completed), plan.FilesToDownload.Count,
                        PortableFiles.Clamp(Interlocked.Read(ref transferred), 0, plan.TotalBytes), plan.TotalBytes)
                        { NetworkBytesTransferred = Interlocked.Read(ref networkTransferred) });
            }
            var failures = new System.Collections.Concurrent.ConcurrentQueue<Exception>();
            ReportProgress(UpdatePhase.Downloading, "Preparando atualização");
            int nextFile = -1;
            async Task Worker()
            {
                var token = cancellationToken;
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    int index = Interlocked.Increment(ref nextFile);
                    if (index >= plan.FilesToDownload.Count) return;
                    var file = plan.FilesToDownload[index];
                    try
                    {
                        var target = ResolveDestination(plan.GameRoot, file.Path);
                        var parent = Path.GetDirectoryName(target)!;
                        Directory.CreateDirectory(parent);
                        SafePaths.AssertNoReparsePoints(target);
                        var verifiedEntry = await DownloadWithRetryAsync(plan, file, target, bytes =>
                        {
                            Interlocked.Add(ref transferred, bytes);
                            ReportProgress(UpdatePhase.Downloading, file.Path);
                        }, bytes => Interlocked.Add(ref networkTransferred, bytes), token).ConfigureAwait(false);
                        await _cacheWrite.WaitAsync(CancellationToken.None).ConfigureAwait(false);
                        try
                        {
                            plan.Cache.Files[file.Path] = verifiedEntry;
                            await SaveCacheAsync(plan.CachePath, plan.Cache, CancellationToken.None).ConfigureAwait(false);
                        }
                        finally { _cacheWrite.Release(); }
                        Interlocked.Increment(ref completed);
                        ReportProgress(UpdatePhase.Downloading, file.Path);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                    catch (Exception ex) when (ex is IOException or HttpRequestException or UnauthorizedAccessException or InvalidDataException)
                    {
                        failures.Enqueue(new IOException($"Não foi possível atualizar {file.Path}: {ex.Message}", ex));
                    }
                }
            }
            // A fixed worker count avoids allocating one Task for every manifest file.
            var workers = Enumerable.Range(0, Math.Min(_parallelism, plan.FilesToDownload.Count))
                .Select(_ => Task.Run(Worker, cancellationToken)).ToArray();
            await Task.WhenAll(workers).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (!failures.IsEmpty) throw new AggregateException("Alguns arquivos não puderam ser atualizados. Tente novamente.", failures);
            ReportProgress(UpdatePhase.Complete, "Atualização concluída");
        }
        finally { _operation.Release(); }
    }

    private string ResolveDestination(string gameRoot, string relative)
    {
        string target = SafePaths.Resolve(gameRoot, relative);
        _validateDestination?.Invoke(target);
        return target;
    }

    private static Uri ValidateManifestLocation(Uri manifestUri, Uri baseUri)
    {
        SafePaths.ValidateHttp(manifestUri, nameof(manifestUri));
        SafePaths.ValidateHttp(baseUri, nameof(baseUri));
        if (!string.IsNullOrEmpty(baseUri.Query)) throw new ArgumentException("BaseUrl não pode conter query string.", nameof(baseUri));
        if (!SafePaths.SameOrigin(manifestUri, baseUri)) throw new ArgumentException("O índice e os arquivos devem usar o mesmo servidor.");
        return new Uri(baseUri.AbsoluteUri.TrimEnd('/') + "/");
    }

    private async Task<ManifestSnapshot> ReadManifestAsync(Uri uri, Uri baseUri, CancellationToken token)
    {
        using var response = await GetResponseAsync(uri, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > MaximumManifestBytes) throw new InvalidDataException("O índice de atualização excede o limite permitido.");
        using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        using var data = new MemoryStream();
        var buffer = new byte[64 * 1024];
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        // Framework HTTP streams do not consistently interrupt an in-flight read when
        // its token is cancelled. Closing the response also unblocks those older streams.
        using var abort = timeout.Token.Register(() => AbortResponse(response));
        try
        {
            while (true)
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(60));
                var read = await stream.ReadAsync(buffer, 0, buffer.Length, timeout.Token).ConfigureAwait(false);
                if (read == 0) break;
                if (data.Length + read > MaximumManifestBytes) throw new InvalidDataException("O índice de atualização excede o limite permitido.");
                data.Write(buffer, 0, read);
            }
        }
        catch (Exception ex) when (timeout.IsCancellationRequested && ex is OperationCanceledException or IOException or ObjectDisposedException)
        {
            token.ThrowIfCancellationRequested();
            throw new IOException("O servidor demorou para enviar o índice.", ex);
        }
        try
        {
            return ManifestParser.Parse(Utf8.GetString(data.GetBuffer(), 0, (int)data.Length), uri, baseUri, JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or DecoderFallbackException)
        {
            throw new InvalidDataException("O servidor retornou um índice JSON inválido.", ex);
        }
    }
    private async Task<CacheEntry> DownloadWithRetryAsync(UpdatePlan plan, FileUpdate file, string target,
        Action<long> report, Action<long> reportNetwork, CancellationToken token)
    {
        for (var attempt = 0; ; attempt++)
        {
            token.ThrowIfCancellationRequested();
            _validateDestination?.Invoke(target);
            string temporary = target + ".saga-" + Guid.NewGuid().ToString("N") + ".download";
            long received = 0;
            bool committed = false;
            try
            {
                SafePaths.AssertNoReparsePoints(target);
                var download = file.Download;
                using var response = await GetResponseAsync(SafePaths.DownloadUri(plan.DownloadEndpoint, plan.BaseUri, file), token,
                    acceptGzip: download is null, acceptIdentity: download is not null).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                var encodings = response.Content.Headers.ContentEncoding.ToArray();
                bool gzip = encodings.Length == 1 && encodings[0].Equals("gzip", StringComparison.OrdinalIgnoreCase);
                if (download is not null && encodings.Length > 0 &&
                    !(encodings.Length == 1 && encodings[0].Equals("identity", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("O servidor alterou a codificação HTTP do objeto de atualização.");
                if (encodings.Length > 0 && !gzip && !(encodings.Length == 1 && encodings[0].Equals("identity", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("O servidor retornou uma compressão não suportada.");
                if (response.Content.Headers.ContentLength is long length &&
                    (download is not null ? length != download.Size : !gzip && length != file.Size))
                    throw new InvalidDataException("O tamanho retornado pelo servidor não corresponde ao índice.");
                if (download is not null) gzip = download.Encoding == "gzip";
                using (var wire = new TransferReadStream(await response.Content.ReadAsStreamAsync().ConfigureAwait(false), reportNetwork,
                    download?.Size, download?.Sha256))
                using (var source = gzip ? new GZipStream(wire, CompressionMode.Decompress, leaveOpen: true) : (Stream)wire)
                using (var destination = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    128 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan))
                using (var hash = SHA256.Create())
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                using (var abort = timeout.Token.Register(() => AbortResponse(response)))
                {
                    var buffer = new byte[128 * 1024];
                    uint crc = uint.MaxValue;
                    try
                    {
                        while (true)
                        {
                            timeout.CancelAfter(TimeSpan.FromSeconds(60));
                            var read = await source.ReadAsync(buffer, 0, buffer.Length, timeout.Token).ConfigureAwait(false);
                            if (read == 0) break;
                            if (received > file.Size - read) throw new InvalidDataException("O download ultrapassou o tamanho informado.");
                            await destination.WriteAsync(buffer, 0, read, timeout.Token).ConfigureAwait(false);
                            hash.TransformBlock(buffer, 0, read, buffer, 0);
                            if (gzip) crc = GzipTrailer.AppendCrc(crc, buffer, read);
                            received += read;
                            report(read);
                        }
                        if (gzip)
                        {
                            // GZipStream can accept an EOF with a missing trailer. Require an
                            // ending CRC/size trailer consistent with the decoded output too;
                            // SHA-256 and the full size remain the content integrity guarantee.
                            timeout.CancelAfter(TimeSpan.FromSeconds(60));
                            if (await wire.ReadAsync(buffer, 0, 1, timeout.Token).ConfigureAwait(false) != 0)
                                throw new InvalidDataException("Dados extras após o arquivo gzip.");
                            GzipTrailer.Validate(wire, ~crc, received);
                        }
                        wire.ValidateIntegrity();
                        hash.TransformFinalBlock(new byte[0], 0, 0);
                        if (received != file.Size || !PortableFiles.Hex(hash.Hash!).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("A integridade SHA-256 do download não corresponde ao índice.");
                        await destination.FlushAsync(token).ConfigureAwait(false);
                        destination.Flush(flushToDisk: true);
                    }
                    catch (Exception ex) when (timeout.IsCancellationRequested && ex is OperationCanceledException or IOException or ObjectDisposedException)
                    {
                        token.ThrowIfCancellationRequested();
                        throw new IOException("O servidor interrompeu a transferência por mais de 60 segundos.", ex);
                    }
                }
                token.ThrowIfCancellationRequested();
                SafePaths.AssertNoReparsePoints(target);
                // Capture metadata from the verified temporary file. Reading it from the final
                // path after replacement could accidentally trust a concurrent modification.
                var verified = new FileInfo(temporary);
                var entry = new CacheEntry(file.Sha256, verified.Length, verified.LastWriteTimeUtc.Ticks);
                _validateDestination?.Invoke(target);
                PortableFiles.Commit(temporary, target);
                committed = true;
                return entry;
            }
            catch (Exception ex) when (attempt < 2 && !token.IsCancellationRequested && ex is IOException or HttpRequestException or InvalidDataException)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250 * Math.Pow(3, attempt)), token).ConfigureAwait(false);
            }
            finally
            {
                if (!committed) report(-received);
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private async Task<HttpResponseMessage> GetResponseAsync(Uri uri, CancellationToken token, bool acceptGzip = false, bool acceptIdentity = false)
    {
        var origin = uri;
        for (var redirects = 0; redirects <= 5; redirects++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            if (acceptGzip) request.Headers.AcceptEncoding.Add(new("gzip"));
            if (acceptIdentity) request.Headers.AcceptEncoding.Add(new("identity"));
            request.Headers.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
            using var headersTimeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            headersTimeout.CancelAfter(TimeSpan.FromSeconds(60));
            HttpResponseMessage response;
            try { response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, headersTimeout.Token).ConfigureAwait(false); }
            catch (OperationCanceledException ex) when (!token.IsCancellationRequested)
            {
                throw new HttpRequestException("O servidor não respondeu dentro do prazo. Tente novamente.", ex);
            }
            if (response.RequestMessage?.RequestUri is Uri final && !SafePaths.SameOrigin(origin, final))
            {
                response.Dispose();
                throw new HttpRequestException("O servidor redirecionou para uma origem diferente.");
            }
            if (response.StatusCode is HttpStatusCode.MovedPermanently or HttpStatusCode.Redirect or HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect or (HttpStatusCode)308)
            {
                var location = response.Headers.Location;
                response.Dispose();
                if (location is null) throw new HttpRequestException("Redirecionamento sem endereço de destino.");
                uri = location.IsAbsoluteUri ? location : new Uri(uri, location);
                SafePaths.ValidateHttp(uri, nameof(uri));
                if (!SafePaths.SameOrigin(origin, uri)) throw new HttpRequestException("Redirecionamento para outro servidor não é permitido.");
                continue;
            }
            return response;
        }
        throw new HttpRequestException("O servidor retornou redirecionamentos em excesso.");
    }

    private static void AbortResponse(HttpResponseMessage response)
    {
        try { response.Dispose(); }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
    }

    private static async Task<CacheDocument> ReadCacheAsync(string path, string scope, CancellationToken token)
    {
        try
        {
            if (File.Exists(path) && new FileInfo(path).Length <= MaximumManifestBytes)
            {
                token.ThrowIfCancellationRequested();
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var reader = new StreamReader(stream, Utf8);
                var text = await reader.ReadToEndAsync().ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                var result = JsonConvert.DeserializeObject<CacheDocument>(text, JsonOptions);
                if (result is { Version: 1 } && result.Scope == scope && result.Files is not null && result.Files.Count <= MaximumFiles)
                {
                    var entries = new Dictionary<string, CacheEntry>(StringComparer.OrdinalIgnoreCase);
                    foreach (var pair in result.Files)
                    {
                        var key = pair.Key;
                        var entry = pair.Value;
                        if (entry is not null && entry.Sha256 is { Length: 64 } && entry.Sha256.All(Uri.IsHexDigit) && !entries.ContainsKey(key)) entries.Add(key, entry);
                    }
                    result.Files = entries;
                    return result;
                }
            }
        }
        catch (JsonException) { }
        catch (DecoderFallbackException) { }
        catch (IOException) { }
        return new() { Scope = scope };
    }

    private static FileStream AcquireRootLock(string root)
    {
        var path = Path.Combine(root, ".saga-updater.lock");
        SafePaths.AssertNoReparsePoints(path);
        try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); }
        catch (IOException ex) { throw new IOException("Outra atualização está usando esta pasta do jogo. Aguarde a conclusão e tente novamente.", ex); }
    }

    private static async Task SaveCacheAsync(string path, CacheDocument cache, CancellationToken token)
    {
        SafePaths.AssertNoReparsePoints(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        SafePaths.AssertNoReparsePoints(path);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var bytes = Utf8.GetBytes(JsonConvert.SerializeObject(cache, JsonOptions));
                await stream.WriteAsync(bytes, 0, bytes.Length, token).ConfigureAwait(false);
                await stream.FlushAsync(token).ConfigureAwait(false);
            }
            SafePaths.AssertNoReparsePoints(path);
            PortableFiles.Commit(temporary, path);
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (IOException) { }
        }
    }
}
