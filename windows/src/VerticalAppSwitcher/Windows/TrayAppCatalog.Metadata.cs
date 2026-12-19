using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace VerticalAppSwitcher
{
    internal static partial class TrayAppCatalog
    {
        private static readonly ConcurrentDictionary<string, string> DisplayNameCache =
            new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // One image-name query per process. Process.MainModule enumerates every loaded
        // module and took about 4.4 s of each 25 s of UI-thread time (dotnet-trace).
        internal static string GetProcessPath(Process process)
        {
            IntPtr processHandle = OpenProcess(
                ProcessQueryLimitedInformation,
                false,
                process.Id);
            if (processHandle == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                int capacity = 32768;
                var path = new StringBuilder(capacity);
                if (QueryFullProcessImageName(
                        processHandle,
                        0,
                        path,
                        ref capacity))
                {
                    return path.ToString();
                }
            }
            finally
            {
                CloseHandle(processHandle);
            }

            return null;
        }

        private static string ResolveExecutablePath(string registeredPath)
        {
            if (string.IsNullOrWhiteSpace(registeredPath))
            {
                return null;
            }

            string path = Environment.ExpandEnvironmentVariables(
                registeredPath.Trim().Trim('"'));
            if (!path.StartsWith("{", StringComparison.Ordinal))
            {
                return path;
            }

            int closingBrace = path.IndexOf('}');
            Guid knownFolderId;
            if (closingBrace < 0
                || !Guid.TryParse(
                    path.Substring(0, closingBrace + 1),
                    out knownFolderId))
            {
                return path;
            }

            IntPtr knownFolderPath;
            int result = SHGetKnownFolderPath(
                ref knownFolderId,
                0,
                IntPtr.Zero,
                out knownFolderPath);
            if (result != 0 || knownFolderPath == IntPtr.Zero)
            {
                return path;
            }

            try
            {
                return Marshal.PtrToStringUni(knownFolderPath)
                    + path.Substring(closingBrace + 1);
            }
            finally
            {
                CoTaskMemFree(knownFolderPath);
            }
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            try
            {
                return Path.GetFullPath(path.Trim().Trim('"'));
            }
            catch (ArgumentException)
            {
                return path.Trim().Trim('"');
            }
            catch (NotSupportedException)
            {
                return path.Trim().Trim('"');
            }
            catch (PathTooLongException)
            {
                return path.Trim().Trim('"');
            }
        }

        private static string NormalizeTooltip(string tooltip)
        {
            if (string.IsNullOrWhiteSpace(tooltip))
            {
                return null;
            }

            string normalized = tooltip.Replace("\r", string.Empty).Trim();
            int lineBreak = normalized.IndexOf('\n');
            return lineBreak >= 0
                ? normalized.Substring(0, lineBreak).Trim()
                : normalized;
        }

        // File version reads were about 22% of each closed-app poll; names are cached.
        private static string GetDisplayName(
            string executablePath,
            string processName,
            string tooltip)
        {
            string key = executablePath + "|" + processName + "|" + tooltip;
            string name;
            if (!DisplayNameCache.TryGetValue(key, out name))
            {
                if (DisplayNameCache.Count >= 512)
                {
                    DisplayNameCache.Clear();
                }

                name = ReadDisplayName(executablePath, processName, tooltip);
                DisplayNameCache[key] = name;
            }

            return name;
        }

        private static string ReadDisplayName(
            string executablePath,
            string processName,
            string tooltip)
        {
            string description = null;
            try
            {
                FileVersionInfo version =
                    FileVersionInfo.GetVersionInfo(executablePath);
                description = version.FileDescription;
                if (string.IsNullOrWhiteSpace(description))
                {
                    description = version.ProductName;
                }
            }
            catch (FileNotFoundException)
            {
            }
            catch (Win32Exception)
            {
            }

            if (!string.IsNullOrWhiteSpace(tooltip)
                && (string.IsNullOrWhiteSpace(description)
                    || description.IndexOf(
                        "Tray",
                        StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return tooltip;
            }

            if (!string.IsNullOrWhiteSpace(description))
            {
                return description.Trim();
            }

            if (!string.IsNullOrWhiteSpace(tooltip))
            {
                return tooltip;
            }

            return string.IsNullOrWhiteSpace(processName)
                ? Path.GetFileNameWithoutExtension(executablePath)
                : processName;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(
            uint desiredAccess,
            [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
            int processId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryFullProcessImageName(
            IntPtr process,
            uint flags,
            StringBuilder executablePath,
            ref int size);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetApplicationUserModelId(
            IntPtr process,
            ref uint applicationUserModelIdLength,
            StringBuilder applicationUserModelId);

        [DllImport("shell32.dll")]
        private static extern int SHGetKnownFolderPath(
            ref Guid folderId,
            uint flags,
            IntPtr token,
            out IntPtr path);

        [DllImport("ole32.dll")]
        private static extern void CoTaskMemFree(IntPtr memory);

        private static string GetApplicationUserModelId(int processId)
        {
            IntPtr processHandle = OpenProcess(
                ProcessQueryLimitedInformation,
                false,
                processId);
            if (processHandle == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                uint length = 0;
                int result = GetApplicationUserModelId(
                    processHandle,
                    ref length,
                    null);
                if (result != 122 || length == 0)
                {
                    return null;
                }

                var value = new StringBuilder((int)length);
                result = GetApplicationUserModelId(
                    processHandle,
                    ref length,
                    value);
                return result == 0 ? value.ToString() : null;
            }
            finally
            {
                CloseHandle(processHandle);
            }
        }
    }
}
