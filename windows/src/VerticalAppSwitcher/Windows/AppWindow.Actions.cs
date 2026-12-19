using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace VerticalAppSwitcher
{
    internal sealed partial class AppWindow
    {
        public bool Activate(out string error)
        {
            error = null;

            if (Handle == IntPtr.Zero)
            {
                return LaunchExecutable(out error);
            }

            if (!NativeMethods.IsWindow(Handle))
            {
                error = L10n.Text("WindowUnavailable", Title);
                return false;
            }

            if (NativeMethods.IsIconic(Handle))
            {
                NativeMethods.ShowWindowAsync(Handle, NativeMethods.SwRestore);
            }
            else
            {
                NativeMethods.ShowWindowAsync(Handle, NativeMethods.SwShow);
            }

            if (NativeMethods.SetForegroundWindow(Handle))
            {
                return true;
            }

            NativeMethods.BringWindowToTop(Handle);
            bool activated = NativeMethods.SetForegroundWindow(Handle)
                || NativeMethods.GetForegroundWindow() == Handle;
            if (!activated)
            {
                error =
                    L10n.Text("WindowActivationFailed", Title);
            }

            return activated;
        }

        public bool RequestClose(out string error)
        {
            bool requested = TryRequestClose(out LocalizedText detail);
            error = detail?.Text;
            return requested;
        }

        internal bool TryRequestClose(out LocalizedText error)
        {
            error = null;
            if (!IsOpen)
            {
                error = new LocalizedText("SelectedAppNotOpen");
                return false;
            }

            if (Handle == IntPtr.Zero)
            {
                if (IsTray)
                {
                    return RequestQuit(out error);
                }

                error =
                    new LocalizedText("NoClosableTrayWindow");
                return false;
            }

            if (!CanRequestClose(out error))
            {
                return false;
            }

            if (!NativeMethods.PostMessage(
                    Handle,
                    NativeMethods.WmClose,
                    IntPtr.Zero,
                    IntPtr.Zero))
            {
                int postError = Marshal.GetLastWin32Error();
                if (!CanRequestClose(out error))
                {
                    return false;
                }

                UIntPtr ignoredResult;
                IntPtr sendResult = NativeMethods.SendMessageTimeout(
                    Handle,
                    NativeMethods.WmClose,
                    UIntPtr.Zero,
                    IntPtr.Zero,
                    NativeMethods.SmtoAbortIfHung,
                    500,
                    out ignoredResult);
                if (sendResult == IntPtr.Zero && NativeMethods.IsWindow(Handle))
                {
                    int sendError = Marshal.GetLastWin32Error();
                    int errorCode = sendError != 0 ? sendError : postError;
                    object reason = errorCode == 0
                        ? new LocalizedText("WindowRejectedClose")
                        : new Win32Exception(errorCode).Message;
                    error =
                        new LocalizedText("CloseRequestFailed", Title, reason);
                    return false;
                }
            }

            return true;
        }

        public bool RequestQuit(out string error)
        {
            bool requested = RequestQuit(out LocalizedText detail);
            error = detail?.Text;
            return requested;
        }

        private bool RequestQuit(out LocalizedText error)
        {
            error = null;
            if (!IsOpen)
            {
                error = new LocalizedText("SelectedAppNotOpen");
                return false;
            }

            if (ProcessId == 0 || ProcessId == (uint)Environment.ProcessId)
            {
                error = new LocalizedText("ProcessUnavailable");
                return false;
            }

            if (!CanRequestClose(out error))
            {
                return false;
            }

            string shutdownArguments;
            if (!string.IsNullOrEmpty(ExecutablePath)
                && File.Exists(ExecutablePath)
                && TryGetKnownShutdownArguments(ExecutablePath, out shutdownArguments))
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = ExecutablePath,
                        Arguments = shutdownArguments,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                    return true;
                }
                catch (Win32Exception exception)
                {
                    DiagnosticLog.Write(
                        "Known shutdown command failed for \"" + Title + "\": " + exception.Message);
                }
                catch (InvalidOperationException exception)
                {
                    DiagnosticLog.Write(
                        "Known shutdown command failed for \"" + Title + "\": " + exception.Message);
                }
            }

            var targetProcessIds = new HashSet<uint> { ProcessId };
            if (IsTray && !string.IsNullOrEmpty(ExecutablePath))
            {
                foreach (uint siblingId in FindSiblingProcessIds(ExecutablePath, ProcessId))
                {
                    targetProcessIds.Add(siblingId);
                }
            }

            var candidateWindows = new List<IntPtr>();
            var seenWindows = new HashSet<IntPtr>();
            if (Handle != IntPtr.Zero && NativeMethods.IsWindow(Handle))
            {
                uint handleProcessId;
                NativeMethods.GetWindowThreadProcessId(Handle, out handleProcessId);
                if (handleProcessId == ProcessId && seenWindows.Add(Handle))
                {
                    candidateWindows.Add(Handle);
                }
            }

            var classNameBuffer = new StringBuilder(256);
            NativeMethods.EnumWindows(
                delegate (IntPtr windowHandle, IntPtr parameter)
                {
                    uint windowProcessId;
                    NativeMethods.GetWindowThreadProcessId(windowHandle, out windowProcessId);
                    if (!targetProcessIds.Contains(windowProcessId) || seenWindows.Contains(windowHandle))
                    {
                        return true;
                    }

                    classNameBuffer.Clear();
                    int classLength = NativeMethods.GetClassName(
                        windowHandle,
                        classNameBuffer,
                        classNameBuffer.Capacity);
                    string className = classLength > 0
                        ? classNameBuffer.ToString(0, classLength)
                        : string.Empty;
                    if (IsIgnoredCloseWindowClass(className))
                    {
                        return true;
                    }

                    if (seenWindows.Add(windowHandle))
                    {
                        candidateWindows.Add(windowHandle);
                    }

                    return true;
                },
                IntPtr.Zero);

            bool postedAny = false;
            foreach (IntPtr windowHandle in candidateWindows)
            {
                if (NativeMethods.PostMessage(
                        windowHandle,
                        NativeMethods.WmClose,
                        IntPtr.Zero,
                        IntPtr.Zero))
                {
                    postedAny = true;
                }
            }

            if (postedAny)
            {
                return true;
            }

            foreach (uint targetProcessId in targetProcessIds)
            {
                try
                {
                    using (Process process = Process.GetProcessById((int)targetProcessId))
                    {
                        IntPtr mainWindowHandle = process.MainWindowHandle;
                        if (mainWindowHandle != IntPtr.Zero
                            && !seenWindows.Contains(mainWindowHandle)
                            && process.CloseMainWindow())
                        {
                            return true;
                        }
                    }
                }
                catch (ArgumentException)
                {
                    if (targetProcessId == ProcessId)
                    {
                        return true;
                    }
                }
                catch (InvalidOperationException)
                {
                    if (targetProcessId == ProcessId)
                    {
                        return true;
                    }
                }
                catch (Win32Exception)
                {
                }
            }

            error =
                new LocalizedText("NoNormalClose", Title);
            return false;
        }

        internal static bool TryGetKnownShutdownArguments(
            string executablePath,
            out string arguments)
        {
            arguments = null;
            if (string.IsNullOrEmpty(executablePath))
            {
                return false;
            }

            string fileName = Path.GetFileName(executablePath);
            if (string.Equals(fileName, "OneDrive.exe", StringComparison.OrdinalIgnoreCase))
            {
                arguments = "/shutdown";
                return true;
            }

            return false;
        }

        internal static bool IsIgnoredCloseWindowClass(string className)
        {
            if (string.IsNullOrEmpty(className))
            {
                return false;
            }

            return string.Equals(className, "IME", StringComparison.OrdinalIgnoreCase)
                || string.Equals(className, "MSCTFIME UI", StringComparison.OrdinalIgnoreCase)
                || string.Equals(className, "GDI+ Hook Window Class", StringComparison.OrdinalIgnoreCase)
                || string.Equals(className, "WorkerW", StringComparison.OrdinalIgnoreCase)
                || string.Equals(className, "tooltips_class32", StringComparison.OrdinalIgnoreCase)
                || string.Equals(className, "Auto-Suggest Dropdown", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool PathsMatch(string left, string right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            {
                return false;
            }

            string normalizedLeft = NormalizeExecutablePath(left);
            string normalizedRight = NormalizeExecutablePath(right);
            return !string.IsNullOrEmpty(normalizedLeft)
                && string.Equals(normalizedLeft, normalizedRight, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeExecutablePath(string path)
        {
            string trimmed = path.Trim().Trim('"');
            if (string.IsNullOrEmpty(trimmed))
            {
                return null;
            }

            try
            {
                return Path.GetFullPath(trimmed);
            }
            catch (ArgumentException)
            {
                return trimmed;
            }
            catch (NotSupportedException)
            {
                return trimmed;
            }
            catch (PathTooLongException)
            {
                return trimmed;
            }
        }

        private static List<uint> FindSiblingProcessIds(string executablePath, uint primaryProcessId)
        {
            var result = new List<uint>();
            if (string.IsNullOrWhiteSpace(executablePath))
            {
                return result;
            }

            int currentPid = Environment.ProcessId;
            string expectedProcessName = Path.GetFileNameWithoutExtension(executablePath);
            foreach (Process process in Process.GetProcesses())
            {
                using (process)
                {
                    int pid = process.Id;
                    if (pid <= 0 || pid == currentPid || (uint)pid == primaryProcessId)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(expectedProcessName)
                        && !string.Equals(process.ProcessName, expectedProcessName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string processPath = TrayAppCatalog.GetProcessPath(process);
                    if (PathsMatch(processPath, executablePath))
                    {
                        result.Add((uint)pid);
                    }
                }
            }

            return result;
        }

        public bool ForceStop(out string error)
        {
            error = null;
            if (ProcessId == 0 || ProcessId == (uint)Environment.ProcessId)
            {
                error = L10n.Text("ProcessUnavailable");
                return false;
            }

            if (!ProcessStartTimeUtc.HasValue)
            {
                error = L10n.Text("CannotVerifyProcess");
                return false;
            }

            using (SafeProcessHandle process = NativeMethods.OpenProcess(
                ProcessTerminate | ProcessQueryLimitedInformation,
                false,
                ProcessId))
            {
                if (process.IsInvalid)
                {
                    int errorCode = Marshal.GetLastWin32Error();
                    if (errorCode != ErrorInvalidParameter)
                    {
                        error = L10n.Text("StopAppFailed", Title, new Win32Exception(errorCode).Message);
                        return false;
                    }
                }
                else
                {
                    if (!HasCurrentIdentity(process))
                    {
                        error = L10n.Text("AppChangedOrClosed");
                        return false;
                    }

                    // Validate and terminate the same native process handle.
                    if (!NativeMethods.TerminateProcess(process, 1))
                    {
                        error = L10n.Text("StopAppFailed", Title, new Win32Exception(Marshal.GetLastWin32Error()).Message);
                        return false;
                    }
                }
            }

            if (IsTray && !string.IsNullOrEmpty(ExecutablePath))
            {
                TerminateSiblingProcesses(ExecutablePath, ProcessId);
            }

            return true;
        }

        private static void TerminateSiblingProcesses(string executablePath, uint primaryProcessId)
        {
            foreach (uint siblingId in FindSiblingProcessIds(executablePath, primaryProcessId))
            {
                try
                {
                    using (SafeProcessHandle sibling = NativeMethods.OpenProcess(
                        ProcessTerminate | ProcessQueryLimitedInformation,
                        false,
                        siblingId))
                    {
                        if (sibling.IsInvalid)
                        {
                            continue;
                        }

                        NativeMethods.TerminateProcess(sibling, 1);
                    }
                }
                catch (ArgumentException)
                {
                }
                catch (InvalidOperationException)
                {
                }
            }
        }

        private bool CanRequestClose(out LocalizedText error)
        {
            error = null;
            using (SafeProcessHandle process = NativeMethods.OpenProcess(
                ProcessQueryLimitedInformation,
                false,
                ProcessId))
            {
                if (process.IsInvalid || !HasCurrentIdentity(process))
                {
                    error = new LocalizedText("AppChangedOrUnverified");
                    return false;
                }
            }

            return true;
        }

        private bool HasCurrentIdentity(SafeProcessHandle process)
        {
            uint windowProcessId = ProcessId;
            if (Handle != IntPtr.Zero)
            {
                NativeMethods.GetWindowThreadProcessId(Handle, out windowProcessId);
            }

            return ProcessStartTimeUtc.HasValue
                && GetProcessStartTimeUtc(process) == ProcessStartTimeUtc
                && windowProcessId == ProcessId
                && (Handle != IntPtr.Zero || IsTray)
                && HasCurrentLaunchTarget();
        }

        private bool HasCurrentLaunchTarget()
        {
            if (Handle == IntPtr.Zero
                || (!string.Equals(ProcessName, "explorer", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(
                        Path.GetFileName(ExecutablePath),
                        "explorer.exe",
                        StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            string currentTarget = ExplorerFolderResolver.GetCurrentFolderPath(Handle);
            return !string.IsNullOrEmpty(LaunchTarget)
                && !string.IsNullOrEmpty(currentTarget)
                && string.Equals(LaunchTarget, currentTarget, StringComparison.OrdinalIgnoreCase);
        }

        private bool LaunchExecutable(out string error)
        {
            error = null;
            if (!string.IsNullOrEmpty(AppUserModelId))
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments =
                            "shell:AppsFolder\\" + AppUserModelId,
                        UseShellExecute = true
                    });
                    return true;
                }
                catch (Win32Exception exception)
                {
                    error =
                        L10n.Text("OpenAppFailed", Title, exception.Message);
                    return false;
                }
                catch (InvalidOperationException exception)
                {
                    error =
                        L10n.Text("OpenAppFailed", Title, exception.Message);
                    return false;
                }
            }

            if (string.IsNullOrEmpty(ExecutablePath)
                || !File.Exists(ExecutablePath))
            {
                error = L10n.Text("ExecutableUnavailable", Title);
                return false;
            }

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = ExecutablePath,
                    UseShellExecute = true
                };
                if (!string.IsNullOrEmpty(LaunchTarget))
                {
                    startInfo.Arguments =
                        "\"" + LaunchTarget.Replace("\"", "\"\"") + "\"";
                }

                Process.Start(startInfo);
                return true;
            }
            catch (Win32Exception exception)
            {
                error = L10n.Text("OpenAppFailed", Title, exception.Message);
                return false;
            }
            catch (InvalidOperationException exception)
            {
                error = L10n.Text("OpenAppFailed", Title, exception.Message);
                return false;
            }
        }
    }
}
