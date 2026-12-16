using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using Microsoft.Win32.SafeHandles;

namespace VerticalAppSwitcher
{
    internal sealed partial class AppWindow : IDisposable
    {
        private const uint ProcessTerminate = 0x0001;
        private const uint ProcessQueryLimitedInformation = 0x1000;
        private const int ErrorInvalidParameter = 87;
        private bool processIdentityCaptured;

        public AppWindow(
            IntPtr handle,
            uint processId,
            string title,
            string processName,
            string executablePath,
            string launchTarget,
            Icon icon,
            bool minimized)
        {
            Handle = handle;
            ProcessId = processId;
            Title = title;
            ProcessName = processName;
            ExecutablePath = executablePath;
            LaunchTarget = launchTarget;
            Icon = icon;
            IsMinimized = minimized;
            PinOrder = int.MaxValue;
        }

        public DateTime? ProcessStartTimeUtc { get; private set; }
        public IntPtr Handle { get; private set; }
        public uint ProcessId { get; private set; }
        public string Title { get; private set; }
        public string ProcessName { get; private set; }
        public string ExecutablePath { get; private set; }
        public string LaunchTarget { get; private set; }
        public Icon Icon { get; private set; }
        public bool IsMinimized { get; private set; }
        public bool IsOnAnotherDesktop { get; set; }
        public bool IsPinned { get; set; }
        public int PinOrder { get; set; }
        public bool IsRecent { get; set; }
        public bool IsTray { get; set; }
        public string TrayTooltip { get; set; }
        public string AppUserModelId { get; set; }

        public bool IsOpen
        {
            get { return IsWindowOpen(Handle, ProcessId, IsTray, ProcessStartTimeUtc); }
        }

        internal void CaptureProcessIdentity()
        {
            if (processIdentityCaptured || ProcessId == 0)
            {
                return;
            }

            processIdentityCaptured = true;
            using (SafeProcessHandle process = NativeMethods.OpenProcess(
                ProcessQueryLimitedInformation,
                false,
                ProcessId))
            {
                if (!process.IsInvalid)
                {
                    ProcessStartTimeUtc = GetProcessStartTimeUtc(process);
                }
            }
        }

        private static DateTime? GetProcessStartTimeUtc(SafeProcessHandle process)
        {
            long created;
            long exited;
            long kernel;
            long user;
            return NativeMethods.GetProcessTimes(
                process,
                out created,
                out exited,
                out kernel,
                out user)
                ? DateTime.FromFileTimeUtc(created)
                : (DateTime?)null;
        }

        internal static bool IsWindowOpen(
            IntPtr handle,
            uint processId,
            bool isTray,
            DateTime? processStartTimeUtc)
        {
            if (handle != IntPtr.Zero && NativeMethods.IsWindow(handle))
            {
                uint windowProcessId;
                NativeMethods.GetWindowThreadProcessId(handle, out windowProcessId);
                return processId != 0 && windowProcessId == processId;
            }

            if (!isTray || processId == 0)
            {
                return false;
            }

            try
            {
                using (Process process = Process.GetProcessById((int)processId))
                {
                    return !process.HasExited
                        && (!processStartTimeUtc.HasValue
                            || process.StartTime.ToUniversalTime() == processStartTimeUtc.Value);
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (Win32Exception)
            {
                return true;
            }
        }

        public string IdentityKey
        {
            get { return BuildIdentityKey(ExecutablePath, LaunchTarget); }
        }

        public IntPtr TrackingKey
        {
            get
            {
                return Handle != IntPtr.Zero
                    ? Handle
                    : new IntPtr(-((long)ProcessId + 1L));
            }
        }

        public void MarkRecentlyClosed()
        {
            Handle = IntPtr.Zero;
            ProcessId = 0;
            ProcessStartTimeUtc = null;
            processIdentityCaptured = false;
            IsMinimized = false;
            IsOnAnotherDesktop = false;
            IsRecent = true;
            IsTray = false;
            TrayTooltip = null;
        }

        public void ApplySnapshot(WindowSnapshot snapshot)
        {
            Handle = snapshot.Handle;
            ProcessId = snapshot.ProcessId;
            ProcessStartTimeUtc = snapshot.ProcessStartTimeUtc;
            processIdentityCaptured = ProcessStartTimeUtc.HasValue;
            CaptureProcessIdentity();
            Title = snapshot.Title;
            ProcessName = snapshot.ProcessName;
            ExecutablePath = snapshot.ExecutablePath;
            LaunchTarget = snapshot.LaunchTarget;
            AppUserModelId = snapshot.AppUserModelId;
            IsMinimized = snapshot.IsMinimized;
            IsOnAnotherDesktop = snapshot.IsOnAnotherDesktop;
            IsRecent = false;
            IsTray = snapshot.IsTray;
            TrayTooltip = snapshot.TrayTooltip;
        }

        public static string BuildIdentityKey(
            string executablePath,
            string launchTarget)
        {
            if (string.IsNullOrEmpty(executablePath))
            {
                return null;
            }

            return executablePath
                + "\n"
                + (string.IsNullOrEmpty(launchTarget) ? string.Empty : launchTarget);
        }

        public void Dispose()
        {
            if (Icon != null)
            {
                if (!WindowCatalog.IsSharedIcon(Icon))
                {
                    Icon.Dispose();
                }

                Icon = null;
            }
        }
    }
}
