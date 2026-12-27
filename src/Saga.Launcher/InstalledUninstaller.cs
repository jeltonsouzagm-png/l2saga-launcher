using System;
using System.IO;
using System.Security;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Saga.Launcher;

internal static class InstalledUninstaller
{
    const string ProductKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{4E0787C2-0CDE-4C0D-A522-932765A971B1}_is1";

    internal static string? Find(string appDirectory)
    {
        // Inno may choose unins001.exe (or another suffix) when a directory
        // already contains an uninstaller. Only Saga's registered product is used.
        foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using RegistryKey machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using RegistryKey? product = machine.OpenSubKey(ProductKey, false);
                if (product == null) continue;
                string? executable = Parse(
                    product.GetValue("InstallLocation", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string,
                    product.GetValue("UninstallString", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string,
                    appDirectory);
                if (executable == null) continue;
                FileAttributes attributes = File.GetAttributes(executable);
                if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0)
                    return executable;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is SecurityException || ex is ArgumentException || ex is NotSupportedException)
            {
                // An inaccessible or stale registry view is not permission to
                // execute a guessed uninstaller from this or another product.
            }
        }
        return null;
    }

    internal static string? Parse(string? installLocation, string? uninstallString, string appDirectory)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(installLocation) || string.IsNullOrWhiteSpace(uninstallString)) return null;
            string app = Normalize(appDirectory);
            if (!string.Equals(Normalize(installLocation!), app, StringComparison.OrdinalIgnoreCase)) return null;

            string value = uninstallString!.Trim();
            if (value.StartsWith("\"", StringComparison.Ordinal))
            {
                if (value.Length < 3 || !value.EndsWith("\"", StringComparison.Ordinal)) return null;
                value = value.Substring(1, value.Length - 2);
            }
            // No command-line suffixes are accepted. ProcessStartInfo will receive
            // only the validated executable and our separately constructed options.
            if (value.IndexOf('"') >= 0) return null;
            string executable = Normalize(value);
            if (!string.Equals(Path.GetDirectoryName(executable), app, StringComparison.OrdinalIgnoreCase)) return null;
            if (!Regex.IsMatch(Path.GetFileName(executable), @"\Aunins[0-9]+\.exe\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) return null;
            return executable;
        }
        catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is NotSupportedException || ex is SecurityException)
        {
            return null;
        }
    }

    static string Normalize(string value)
    {
        if (value.Length < 3 || !char.IsLetter(value[0]) || value[1] != ':' ||
            (value[2] != '\\' && value[2] != '/') || value.Substring(2).Contains(":"))
            throw new ArgumentException("Use an absolute local path.");
        string full = Path.GetFullPath(value.Replace('/', '\\'));
        return full.Length > 3 ? full.TrimEnd('\\') : full;
    }
}
