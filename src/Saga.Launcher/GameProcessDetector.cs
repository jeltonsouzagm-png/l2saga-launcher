using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Saga.Launcher
{
    internal enum GameProcessState { NotRunning, Running, Unknown }

    internal enum ProcessImageState { Found, Exited, Unknown }

    internal readonly struct ProcessImage
    {
        internal ProcessImage(ProcessImageState state, string? path = null)
        {
            State = state;
            Path = path;
        }

        internal ProcessImageState State { get; }
        internal string? Path { get; }
    }

    internal static class GameProcessDetector
    {
        const uint QueryLimitedInformation = 0x1000;
        const uint StillActive = 259;
        const int ErrorInvalidParameter = 87;

        internal static GameProcessState Check(string executablePath)
        {
            string target;
            try
            {
                target = NormalizePath(executablePath);
                // A fresh installation has no executable that could be running here.
                // GetAttributes distinguishes a missing file from access/query errors.
                if ((File.GetAttributes(target) & FileAttributes.Directory) != 0)
                    return GameProcessState.Unknown;
            }
            catch (FileNotFoundException) { return GameProcessState.NotRunning; }
            catch (DirectoryNotFoundException) { return GameProcessState.NotRunning; }
            catch (Exception ex) when (IsQueryError(ex)) { return GameProcessState.Unknown; }

            Process[] processes;
            try { processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(target)); }
            catch (Exception ex) when (IsQueryError(ex)) { return GameProcessState.Unknown; }

            GameProcessState result = GameProcessState.NotRunning;
            try
            {
                foreach (Process process in processes)
                {
                    ProcessImage image;
                    try { image = ReadImage(process.Id); }
                    catch (Exception ex) when (IsQueryError(ex))
                    {
                        image = new ProcessImage(ProcessImageState.Unknown);
                    }
                    result = Include(result, target, image);
                    if (result == GameProcessState.Running) return result;
                }
            }
            finally
            {
                foreach (Process process in processes) process.Dispose();
            }
            return result;
        }

        internal static GameProcessState Include(GameProcessState current, string executablePath, ProcessImage image)
        {
            if (current == GameProcessState.Running) return current;
            if (image.State == ProcessImageState.Exited) return current;
            if (image.State == ProcessImageState.Unknown || string.IsNullOrEmpty(image.Path))
                return GameProcessState.Unknown;

            try
            {
                return string.Equals(NormalizePath(image.Path!), NormalizePath(executablePath), StringComparison.OrdinalIgnoreCase)
                    ? GameProcessState.Running : current;
            }
            catch (Exception ex) when (IsQueryError(ex)) { return GameProcessState.Unknown; }
        }

        // Limited-information handles work across 32/64-bit processes and do not
        // request VM_READ, debug privileges, or permission to change the process.
        internal static ProcessImage ReadImage(int processId)
        {
            using (ProcessHandle handle = OpenProcess(QueryLimitedInformation, false, processId))
            {
                if (handle.IsInvalid)
                    return new ProcessImage(Marshal.GetLastWin32Error() == ErrorInvalidParameter
                        ? ProcessImageState.Exited : ProcessImageState.Unknown);

                uint exitCode;
                if (!GetExitCodeProcess(handle, out exitCode))
                    return new ProcessImage(ProcessImageState.Unknown);
                if (exitCode != StillActive) return new ProcessImage(ProcessImageState.Exited);

                var buffer = new StringBuilder(32768);
                int length = buffer.Capacity;
                bool found = QueryFullProcessImageName(handle, 0, buffer, ref length);
                // A same-name process can exit while its image is being queried.
                if (GetExitCodeProcess(handle, out exitCode) && exitCode != StillActive)
                    return new ProcessImage(ProcessImageState.Exited);
                return found && length > 0
                    ? new ProcessImage(ProcessImageState.Found, buffer.ToString())
                    : new ProcessImage(ProcessImageState.Unknown);
            }
        }

        static string NormalizePath(string path)
        {
            if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) path = @"\\" + path.Substring(8);
            else if (path.StartsWith(@"\\?\", StringComparison.Ordinal)) path = path.Substring(4);
            return Path.GetFullPath(path);
        }

        static bool IsQueryError(Exception ex) => ex is IOException || ex is UnauthorizedAccessException
            || ex is Win32Exception || ex is InvalidOperationException || ex is ArgumentException
            || ex is NotSupportedException || ex is SecurityException;

        sealed class ProcessHandle : SafeHandleZeroOrMinusOneIsInvalid
        {
            private ProcessHandle() : base(true) { }
            protected override bool ReleaseHandle() => CloseHandle(handle);
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern ProcessHandle OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int processId);

        [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool QueryFullProcessImageName(ProcessHandle process, uint flags, StringBuilder path, ref int size);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GetExitCodeProcess(ProcessHandle process, out uint exitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool CloseHandle(IntPtr handle);
    }
}
