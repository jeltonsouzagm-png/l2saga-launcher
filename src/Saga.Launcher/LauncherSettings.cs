using System.IO;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace Saga.Launcher;
public sealed class LauncherConfig
{
    readonly Dictionary<string,string> values = new(StringComparer.OrdinalIgnoreCase);
    public LauncherConfig(string path)
    {
        if (!File.Exists(path)) return;
        string section = "";
        foreach (string raw in File.ReadLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;
            if (line[0] == '[' && line[line.Length - 1] == ']') { section = line.Substring(1, line.Length - 2); continue; }
            int separator = line.IndexOf('=');
            if (separator > 0) values[section + "." + line.Substring(0, separator).Trim()] = line.Substring(separator + 1).Trim();
        }
    }
    public string Get(string key, string fallback = "") => values.TryGetValue(key, out string? value) ? value : fallback;
    // An installer opt-out must continue to work when the server INI is replaced.
    public bool CanCheckOnStartup(string directory)
    {
        if (!HasFeed || !bool.TryParse(Get("Update.AutoCheck", "true"), out bool enabled) || !enabled) return false;
        try
        {
            var choice = new LauncherConfig(Path.Combine(directory, "install-options.ini"));
            return bool.TryParse(choice.Get("Preferences.AutoCheck", "true"), out bool allowed) && allowed;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is SecurityException)
        {
            return false;
        }
    }
    public int ParallelDownloads => int.TryParse(Get("Update.ParallelDownloads"), out int count) ? Math.Max(1, Math.Min(count, 8)) : 4;
    public bool HasFeed => IsWebUrl(Get("Update.ManifestUrl")) && IsWebUrl(Get("Update.BaseUrl"));
    public static bool IsWebUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out Uri? u) && u.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(u.UserInfo);
}
public sealed class PlayerSettings
{
    string? storagePath;
    [JsonProperty("BundledRoot")] string bundledRoot = "";
    public string GameRoot { get; set; } = "";
    public string Language { get; set; } = "en";
    [JsonIgnore] public bool IsBundledClient => !string.IsNullOrWhiteSpace(bundledRoot);
    [JsonIgnore] public string BundledRoot => bundledRoot;
    public static string DataDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "L2SagaClub");
    public static PlayerSettings Load() => LoadForDirectory(AppContext.BaseDirectory, DataDirectory);

    internal static PlayerSettings LoadForDirectory(string launcherDirectory, string dataDirectory)
    {
        string directory = GameFolder.Normalize(launcherDirectory);
        var global = LoadFrom(Path.Combine(dataDirectory, "settings.json"), Path.Combine(directory, "installation-language.txt"));
        // A machine-wide profile must never bind a different portable package.
        global.bundledRoot = "";
        string profilePath;
        using (var hash = SHA256.Create())
        {
            string key = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(directory.ToUpperInvariant()))).Replace("-", "");
            profilePath = Path.Combine(dataDirectory, "clients", key + ".json");
        }
        string? recognizedRoot = BundledGameFolder.Find(directory);
        try
        {
            string json = File.ReadAllText(profilePath);
            var scoped = new PlayerSettings { Language = global.Language };
            JsonConvert.PopulateObject(json, scoped);
            string? root = BundledGameFolder.Restore(directory, scoped.bundledRoot);
            if (root == null) throw new InvalidDataException("The saved client does not belong to this launcher directory or contains an unsafe path.");
            scoped.bundledRoot = root;
            scoped.storagePath = profilePath;
            if (string.IsNullOrWhiteSpace(scoped.GameRoot)) scoped.GameRoot = root;
            if (string.IsNullOrWhiteSpace(scoped.Language)) scoped.Language = global.Language;
            return scoped;
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException ||
            ex is JsonException || ex is ArgumentException || ex is NotSupportedException)
        {
            // Only positive local recognition can safely recover damaged scope
            // metadata. Otherwise stop before the standalone workflow can run.
            if (recognizedRoot == null) throw new InvalidDataException("Unable to recover this launcher's client settings safely.", ex);
        }
        return recognizedRoot == null ? global : new PlayerSettings
        {
            GameRoot = recognizedRoot, bundledRoot = recognizedRoot, storagePath = profilePath, Language = global.Language
        };
    }

    public bool IsBundledRoot(string path)
    {
        if (!IsBundledClient || string.IsNullOrWhiteSpace(path)) return false;
        try { return string.Equals(GameFolder.Normalize(path), bundledRoot, StringComparison.OrdinalIgnoreCase); }
        catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is NotSupportedException || ex is SecurityException) { return false; }
    }

    static PlayerSettings LoadFrom(string settingsPath, string installationLanguagePath)
    {
        string initialLanguage = ReadInstallationLanguage(installationLanguagePath);
        try
        {
            // The installation choice seeds new profiles; saved player preferences take priority.
            var settings = new PlayerSettings { Language = initialLanguage, storagePath = settingsPath };
            JsonConvert.PopulateObject(File.ReadAllText(settingsPath), settings);
            if (string.IsNullOrWhiteSpace(settings.Language)) settings.Language = initialLanguage;
            return settings;
        }
        catch { return new PlayerSettings { Language = initialLanguage, storagePath = settingsPath }; }
    }

    static string ReadInstallationLanguage(string path)
    {
        try
        {
            return File.ReadAllText(path).Trim().ToLowerInvariant() switch
            {
                "pt-br" => "pt-BR", "es" => "es", "ru" => "ru", "en" => "en", _ => "en"
            };
        }
        catch { return "en"; }
    }
    public void Save()
    {
        Language = Localizer.Normalize(Language);
        string path = storagePath ?? Path.Combine(DataDirectory, "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", JsonConvert.SerializeObject(this));
        if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
        else File.Move(path + ".tmp", path);
    }
    public static void Log(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            File.AppendAllText(Path.Combine(DataDirectory, "launcher.log"), DateTimeOffset.Now.ToString("O") + " " + exception + Environment.NewLine);
        }
        catch { /* Logging must never prevent recovery or shutdown. */ }
    }
}
