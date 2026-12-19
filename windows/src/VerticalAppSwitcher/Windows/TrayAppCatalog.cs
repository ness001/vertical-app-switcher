using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace VerticalAppSwitcher
{
    internal static partial class TrayAppCatalog
    {
        private const string NotifyIconSettingsPath =
            @"Control Panel\NotifyIconSettings";
        private const uint ProcessQueryLimitedInformation = 0x1000;

        private static readonly HashSet<string> ExcludedExecutables =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "explorer.exe",
                "MoNotificationUx.exe",
                "SecurityHealthSystray.exe"
            };

        public static void AppendRunningTrayApps(
            List<AppWindow> windows,
            int currentProcessId,
            bool loadIcons)
        {
            var representedExecutables =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AppWindow window in windows)
            {
                if (!string.IsNullOrEmpty(window.ExecutablePath))
                {
                    representedExecutables.Add(
                        NormalizePath(window.ExecutablePath));
                }
            }

            string currentExecutablePath = null;
            using (Process currentProcess = Process.GetCurrentProcess())
            {
                currentExecutablePath = GetProcessPath(currentProcess);
            }

            try
            {
                using (RegistryKey root = Registry.CurrentUser.OpenSubKey(
                    NotifyIconSettingsPath,
                    false))
                {
                    if (root == null)
                    {
                        return;
                    }

                    var registrations = new List<TrayRegistration>();
                    foreach (string keyName in root.GetSubKeyNames())
                    {
                        using (RegistryKey key = root.OpenSubKey(keyName, false))
                        {
                            if (key == null)
                            {
                                continue;
                            }

                            string registeredPath = Convert.ToString(
                                key.GetValue("ExecutablePath"));
                            string executablePath = ResolveExecutablePath(
                                registeredPath);
                            string normalizedPath = NormalizePath(executablePath);
                            if (string.IsNullOrEmpty(normalizedPath)
                                || representedExecutables.Contains(normalizedPath)
                                || string.Equals(
                                    normalizedPath,
                                    NormalizePath(currentExecutablePath),
                                    StringComparison.OrdinalIgnoreCase)
                                || ExcludedExecutables.Contains(
                                    Path.GetFileName(executablePath)))
                            {
                                continue;
                            }

                            string tooltip = NormalizeTooltip(
                                Convert.ToString(key.GetValue("InitialTooltip")));
                            registrations.Add(new TrayRegistration(
                                executablePath,
                                normalizedPath,
                                tooltip));
                        }
                    }

                    Dictionary<string, RunningProcess> runningProcesses =
                        GetRunningProcesses(registrations);
                    foreach (TrayRegistration registration in registrations)
                    {
                        RunningProcess runningProcess;
                        if (!runningProcesses.TryGetValue(
                                registration.NormalizedPath,
                                out runningProcess)
                            || runningProcess.ProcessId == currentProcessId
                            || representedExecutables.Contains(
                                registration.NormalizedPath))
                        {
                            continue;
                        }

                        string title = GetDisplayName(
                            registration.ExecutablePath,
                            runningProcess.ProcessName,
                            registration.Tooltip);
                        Icon icon = loadIcons
                            ? WindowCatalog.GetExecutableIcon(
                                registration.ExecutablePath)
                            : null;

                        windows.Add(new AppWindow(
                            IntPtr.Zero,
                            (uint)runningProcess.ProcessId,
                            title,
                            runningProcess.ProcessName,
                            registration.ExecutablePath,
                            null,
                            icon,
                            false)
                        {
                            IsTray = true,
                            TrayTooltip = registration.Tooltip,
                            AppUserModelId =
                                runningProcess.AppUserModelId
                        });
                        representedExecutables.Add(
                            registration.NormalizedPath);
                    }
                }
            }
            catch (UnauthorizedAccessException exception)
            {
                DiagnosticLog.Write(
                    "Windows denied access to tray app registrations: "
                    + exception.Message);
            }
            catch (SecurityException exception)
            {
                DiagnosticLog.Write(
                    "Windows blocked tray app registrations: "
                    + exception.Message);
            }
        }

        private static Dictionary<string, RunningProcess> GetRunningProcesses(
            IList<TrayRegistration> registrations)
        {
            var result = new Dictionary<string, RunningProcess>(
                StringComparer.OrdinalIgnoreCase);
            var candidateNames = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            var registrationsByProcessName =
                new Dictionary<string, List<TrayRegistration>>(
                    StringComparer.OrdinalIgnoreCase);
            foreach (TrayRegistration registration in registrations)
            {
                string processName = Path.GetFileNameWithoutExtension(
                    registration.ExecutablePath);
                candidateNames.Add(processName);
                List<TrayRegistration> matches;
                if (!registrationsByProcessName.TryGetValue(
                        processName,
                        out matches))
                {
                    matches = new List<TrayRegistration>();
                    registrationsByProcessName[processName] = matches;
                }

                matches.Add(registration);
            }

            foreach (Process process in Process.GetProcesses())
            {
                using (process)
                {
                    if (!candidateNames.Contains(process.ProcessName))
                    {
                        continue;
                    }

                    string path = GetProcessPath(process);
                    string normalizedPath = NormalizePath(path);
                    if (string.IsNullOrEmpty(normalizedPath))
                    {
                        List<TrayRegistration> matches;
                        if (registrationsByProcessName.TryGetValue(
                                process.ProcessName,
                                out matches))
                        {
                            TrayRegistration match = FindBestRegistration(
                                matches,
                                result);
                            if (match != null)
                            {
                                result[match.NormalizedPath] =
                                    new RunningProcess(
                                        process.Id,
                                        process.ProcessName,
                                        GetApplicationUserModelId(process.Id));
                            }
                        }

                        continue;
                    }

                    bool hasMainWindow = HasMainWindow(process);
                    RunningProcess existing;
                    if (result.TryGetValue(normalizedPath, out existing)
                        && (existing.HasMainWindow || !hasMainWindow))
                    {
                        continue;
                    }

                    result[normalizedPath] = new RunningProcess(
                        process.Id,
                        process.ProcessName,
                        GetApplicationUserModelId(process.Id),
                        hasMainWindow);
                }
            }

            return result;
        }

        private static bool HasMainWindow(Process process)
        {
            try
            {
                return process.MainWindowHandle != IntPtr.Zero;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return false;
            }
        }

        private static TrayRegistration FindBestRegistration(
            IList<TrayRegistration> registrations,
            IDictionary<string, RunningProcess> runningProcesses)
        {
            foreach (TrayRegistration registration in registrations)
            {
                if (!runningProcesses.ContainsKey(registration.NormalizedPath)
                    && File.Exists(registration.ExecutablePath))
                {
                    return registration;
                }
            }

            foreach (TrayRegistration registration in registrations)
            {
                if (!runningProcesses.ContainsKey(registration.NormalizedPath))
                {
                    return registration;
                }
            }

            return null;
        }

        private sealed class RunningProcess
        {
            public RunningProcess(
                int processId,
                string processName,
                string appUserModelId,
                bool hasMainWindow = false)
            {
                ProcessId = processId;
                ProcessName = processName;
                AppUserModelId = appUserModelId;
                HasMainWindow = hasMainWindow;
            }

            public int ProcessId { get; private set; }
            public string ProcessName { get; private set; }
            public string AppUserModelId { get; private set; }
            public bool HasMainWindow { get; private set; }
        }

        private sealed class TrayRegistration
        {
            public TrayRegistration(
                string executablePath,
                string normalizedPath,
                string tooltip)
            {
                ExecutablePath = executablePath;
                NormalizedPath = normalizedPath;
                Tooltip = tooltip;
            }

            public string ExecutablePath { get; private set; }
            public string NormalizedPath { get; private set; }
            public string Tooltip { get; private set; }
        }
    }
}
