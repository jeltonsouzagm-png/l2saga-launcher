using System;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace Saga.Launcher;

/// <summary>Best-effort, bounded JSON-lines diagnostics. Callers supply only safe details.</summary>
internal sealed class DiagnosticLog
{
    private const int MaximumFileBytes = 2 * 1024 * 1024;
    private const int MaximumEventBytes = 64 * 1024;
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    private static readonly JsonSerializerSettings JsonOptions = new()
    {
        TypeNameHandling = TypeNameHandling.None,
        ReferenceLoopHandling = ReferenceLoopHandling.Error,
        Formatting = Formatting.None,
        Culture = CultureInfo.InvariantCulture
    };
    private readonly object gate = new();
    private readonly string? filePath;

    public DiagnosticLog(string directory)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(directory))
                filePath = Path.Combine(Path.GetFullPath(directory), "launcher-diagnostic.log");
        }
        catch { /* Diagnostics must never prevent startup. */ }
    }

    public void Write(string eventName, object details)
    {
        try
        {
            if (filePath is null) return;
            lock (gate)
            {
                var record = new
                {
                    time = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                    @event = eventName,
                    details
                };
                string json = JsonConvert.SerializeObject(record, JsonOptions) + "\n";
                // Reject before touching the filesystem, including before rotation.
                if (json.Length > MaximumEventBytes || Utf8.GetByteCount(json) > MaximumEventBytes) return;
                byte[] bytes = Utf8.GetBytes(json);

                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                if (File.Exists(filePath) && new FileInfo(filePath).Length > MaximumFileBytes - bytes.Length)
                {
                    string previous = filePath + ".1";
                    if (File.Exists(previous)) File.Delete(previous);
                    File.Move(filePath, previous);
                }
                using var output = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.Read);
                output.Write(bytes, 0, bytes.Length);
            }
        }
        catch { /* Unavailable storage or invalid details cannot interrupt the game flow. */ }
    }
}
