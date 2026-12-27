using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Saga.Updater;

internal sealed class ManifestSnapshot(List<FileUpdate> files, Uri? downloadEndpoint)
{
    public List<FileUpdate> Files { get; } = files;
    public Uri? DownloadEndpoint { get; } = downloadEndpoint;
}

internal static class ManifestParser
{
    private const int MaximumFiles = 100_000;
    private static readonly Regex JsonNumber = new(@"\A-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?\z", RegexOptions.CultureInvariant);

    public static ManifestSnapshot Parse(string json, Uri manifestUri, Uri baseUri, JsonSerializerSettings options)
    {
        using var input = new StringReader(json);
        using var reader = new JsonTextReader(input) { DateParseHandling = DateParseHandling.None, MaxDepth = 64 };
        var document = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        if (reader.Read()) throw new JsonException("Dados adicionais após o índice.");
        var version = document["version"];
        bool v2 = version?.Type == JTokenType.Integer && version.ToString() == "2";
        if (v2) return ParseV2(document, json, baseUri);

        // Preserve the original v1 schema and endpoint behavior for existing PHP feeds.
        var legacy = JsonConvert.DeserializeObject<ManifestDocument>(json, options) ?? throw new JsonException();
        if (legacy.Version != 1 || legacy.Files is null || legacy.Files.Count > MaximumFiles)
            throw new InvalidDataException("Formato ou quantidade de arquivos inválidos no índice.");
        var endpoint = legacy.DownloadEndpoint is null ? null : SafePaths.DownloadEndpointUri(manifestUri, legacy.DownloadEndpoint);
        var result = new List<FileUpdate>(legacy.Files.Count);
        foreach (var file in legacy.Files)
        {
            if (file is null) throw new InvalidDataException("Entrada vazia no índice.");
            var path = SafePaths.ValidateRelative(file.Path);
            ValidateSizeAndHash(file.Size, file.Sha256, path);
            SafePaths.FileUri(baseUri, path);
            result.Add(new(path, file.Size, file.Sha256!.ToUpperInvariant()));
        }
        ValidateSnapshot(result);
        return new(result, endpoint);
    }

    private static ManifestSnapshot ParseV2(JObject document, string json, Uri baseUri)
    {
        ValidateJsonSyntax(json);
        RequireFields(document, "version", "release", "files");
        var release = RequireString(document, "release");
        if (release.Length == 0 || release.Length > 256 || release.Any(char.IsControl))
            throw new InvalidDataException("Identificação de publicação inválida no índice.");
        if (document["files"] is not JArray files || files.Count > MaximumFiles)
            throw new InvalidDataException("Quantidade de arquivos inválida no índice.");
        var result = new List<FileUpdate>(files.Count);
        long wireTotal = 0;
        foreach (var item in files)
        {
            if (item is not JObject file) throw new InvalidDataException("Entrada vazia ou inválida no índice.");
            RequireFields(file, "path", "size", "sha256", "download");
            var path = SafePaths.ValidateRelative(RequireString(file, "path"));
            long size = RequireSize(file, "size");
            var sha = RequireString(file, "sha256");
            ValidateSizeAndHash(size, sha, path);
            if (file["download"] is not JObject download) throw new InvalidDataException("Objeto de download ausente.");
            RequireFields(download, "path", "encoding", "size", "sha256");
            var wirePath = SafePaths.ValidateRelative(RequireString(download, "path"));
            if (wirePath.IndexOf('%') >= 0 || wirePath.IndexOf('#') >= 0)
                throw new InvalidDataException("O caminho do objeto não pode conter escapes ou fragmento de URL.");
            SafePaths.FileUri(baseUri, wirePath);
            var encoding = RequireString(download, "encoding");
            long wireSize = RequireSize(download, "size");
            var wireSha = RequireString(download, "sha256");
            ValidateSizeAndHash(wireSize, wireSha, wirePath);
            if (encoding != "gzip" && encoding != "identity")
                throw new InvalidDataException("A compressão do objeto não é suportada.");
            if ((encoding == "gzip" && wireSize < 18) ||
                (encoding == "identity" && (wireSize != size || !wireSha.Equals(sha, StringComparison.OrdinalIgnoreCase))))
                throw new InvalidDataException("Metadados inconsistentes no objeto de download.");
            try { wireTotal = checked(wireTotal + wireSize); }
            catch (OverflowException ex) { throw new InvalidDataException("Tamanho total dos objetos inválido.", ex); }
            result.Add(new(path, size, sha.ToUpperInvariant())
            {
                Download = new(wirePath, encoding, wireSize, wireSha.ToUpperInvariant())
            });
        }
        ValidateSnapshot(result);
        return new(result, null);
    }

    private static void RequireFields(JObject value, params string[] fields)
    {
        var expected = new HashSet<string>(fields, StringComparer.Ordinal);
        if (value.Count != fields.Length || value.Properties().Any(p => !expected.Remove(p.Name)) || expected.Count != 0)
            throw new InvalidDataException("Campos ausentes ou desconhecidos no índice v2.");
    }

    private static string RequireString(JObject value, string name) => value[name]?.Type == JTokenType.String
        ? value[name]!.Value<string>()! : throw new InvalidDataException("Campo de texto inválido no índice: " + name);

    private static long RequireSize(JObject value, string name)
    {
        var token = value[name];
        if (token?.Type != JTokenType.Integer || !long.TryParse(token.ToString(), NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out long result) || result < 0)
            throw new InvalidDataException("Tamanho inválido no índice.");
        return result;
    }

    private static void ValidateSizeAndHash(long size, string? sha, string path)
    {
        if (size < 0 || sha is null || sha.Length != 64 || !sha.All(Uri.IsHexDigit))
            throw new InvalidDataException("Tamanho ou hash inválido: " + path);
    }

    private static void ValidateSnapshot(List<FileUpdate> files)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long total = 0;
        foreach (var file in files)
        {
            if (!seen.Add(file.Path)) throw new InvalidDataException("Arquivo duplicado no índice: " + file.Path);
            try { total = checked(total + file.Size); }
            catch (OverflowException ex) { throw new InvalidDataException("Tamanho total inválido.", ex); }
        }
        foreach (var file in files)
            for (int slash = file.Path.IndexOf('/'); slash >= 0; slash = file.Path.IndexOf('/', slash + 1))
                if (seen.Contains(file.Path.Substring(0, slash)))
                    throw new InvalidDataException("Conflito entre arquivo e pasta: " + file.Path);
    }

    // Json.NET deliberately accepts JavaScript extensions. v2 is a strict wire format:
    // reject comments, single quotes, trailing commas, raw controls and non-JSON numbers.
    private static void ValidateJsonSyntax(string json)
    {
        for (int i = 0; i < json.Length; i++)
        {
            char c = json[i];
            if (c == ' ' || c == '\t' || c == '\r' || c == '\n') continue;
            if (c == '"')
            {
                while (++i < json.Length && json[i] != '"')
                {
                    if (json[i] < 32) throw new JsonException("Controle literal em texto JSON.");
                    if (json[i] == '\\') i++;
                }
                continue;
            }
            if (c == ',')
            {
                int next = i + 1;
                while (next < json.Length && char.IsWhiteSpace(json[next])) next++;
                if (next < json.Length && (json[next] == '}' || json[next] == ']'))
                    throw new JsonException("Vírgula final no JSON.");
                continue;
            }
            if (c == '{' || c == '}' || c == '[' || c == ']' || c == ':') continue;
            int start = i;
            while (i + 1 < json.Length && " \t\r\n,]}:".IndexOf(json[i + 1]) < 0) i++;
            string literal = json.Substring(start, i - start + 1);
            if (literal != "true" && literal != "false" && literal != "null" && !JsonNumber.IsMatch(literal))
                throw new JsonException("Literal inválido no JSON.");
        }
    }
}
