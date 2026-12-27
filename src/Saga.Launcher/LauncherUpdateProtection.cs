using System;
using System.Collections.Generic;
using System.IO;

namespace Saga.Launcher;

// Game manifests may update the game, but must not replace the running launcher
// or its configuration when both distributions share a directory.
internal static class LauncherUpdateProtection
{
    internal static Action<string>? Create(string gameRoot, string launcherDirectory, string executableName = "SagaLauncher.exe")
    {
        string game = GameFolder.Normalize(gameRoot);
        string app = GameFolder.Normalize(launcherDirectory);
        if (string.Equals(game, app, StringComparison.OrdinalIgnoreCase))
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "SagaLauncher.exe", "SagaLauncher.exe.config", "Saga.Updater.dll", "Newtonsoft.Json.dll",
                "launcher.ini", "install-options.ini", "THIRD-PARTY-NOTICES.txt", "installation-language.txt", "READ-ME-PORTABLE.txt",
                "SagaClub-Shield.ico"
            };
            if (Path.GetFileName(executableName) != executableName || string.IsNullOrWhiteSpace(executableName))
                throw new ArgumentException("Invalid launcher filename.", nameof(executableName));
            names.Add(executableName);
            names.Add(executableName + ".config");
            return target =>
            {
                string normalized = GameFolder.Normalize(target);
                foreach (string name in names)
                    if (AtOrBelow(normalized, Path.Combine(app, name)))
                        throw new InvalidDataException("The game manifest contains a launcher file.");
            };
        }
        if (!AtOrBelow(app, game)) return null;
        // The optional Client/Launcher layout protects the whole application
        // subtree, including attempts to replace one of its directories as a file.
        return target =>
        {
            string normalized = GameFolder.Normalize(target);
            if (AtOrBelow(normalized, app) || AtOrBelow(app, normalized))
                throw new InvalidDataException("The game manifest overlaps the launcher directory.");
        };
    }

    static bool AtOrBelow(string path, string parent) =>
        string.Equals(path, parent, StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith(parent.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
}
