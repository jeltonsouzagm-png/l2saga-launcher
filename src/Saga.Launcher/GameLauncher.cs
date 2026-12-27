using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace Saga.Launcher
{
    internal static class GameLauncher
    {
        internal static int? Start(string executablePath, string arguments)
        {
            string executable = Path.GetFullPath(executablePath);
            using (Process process = Process.Start(new ProcessStartInfo(executable)
            {
                WorkingDirectory = Path.GetDirectoryName(executable),
                Arguments = arguments,
                UseShellExecute = true
            }))
            {
                // Release our process handle immediately. The game continues independently;
                // the launcher neither waits for it nor needs access to its process memory.
                if (process == null) return null;
                try { return process.Id; }
                catch (InvalidOperationException) { return null; }
                catch (Win32Exception) { return null; }
            }
        }
    }
}
