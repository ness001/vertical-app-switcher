using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class GlobalHotKey : NativeWindow, IDisposable
    {
        private const int HotKeyId = 1;
        private const int UpKeyId = 2;
        private const int DownKeyId = 3;
        private const int EnterKeyId = 4;
        private const int EscapeKeyId = 5;
        private const int DeleteKeyId = 6;
        private const int PinKeyId = 7;
        private const int HomeKeyId = 8;
        private const int EndKeyId = 9;
        private const int ShiftedHotKeyId = 10;
        private const int CloseDKeyId = 11;
        private const int LeftKeyId = 12;
        private const int RightKeyId = 13;
        private const int ShortcutProbeKeyId = 14;
        private const int SearchKeyId = 16;
        private const int FirstNumberKeyId = 20;
        private const int FirstNumberPadKeyId = 30;
        private const int FirstPlainNumberKeyId = 40;
        private const int FirstPlainNumberPadKeyId = 50;
        private const string WindowCaption = "VerticalAppSwitcherHotKey";
        private readonly Action pressed;
        private readonly Action showRequested;
        private readonly Action exitRequested;
        private readonly Action<Keys> navigationPressed;
        private ShortcutDefinition currentShortcut;
        private bool shiftedRegistered;
        private bool navigationRegistered;

        public GlobalHotKey(
            Action pressed,
            Action showRequested,
            Action exitRequested,
            Action<Keys> navigationPressed)
        {
            this.pressed = pressed;
            this.showRequested = showRequested;
            this.exitRequested = exitRequested;
            this.navigationPressed = navigationPressed;
            CreateHandle(new CreateParams { Caption = WindowCaption });
        }

        public ShortcutDefinition CurrentShortcut
        {
            get { return currentShortcut; }
        }

        public string CheckShortcut(ShortcutDefinition shortcut)
        {
            if (shortcut == null)
            {
                return "Choose a shortcut to test.";
            }

            if (currentShortcut != null
                && currentShortcut.Modifiers == shortcut.Modifiers
                && currentShortcut.VirtualKey == shortcut.VirtualKey)
            {
                return null;
            }

            if (currentShortcut != null
                && shiftedRegistered
                && currentShortcut.RegisterShiftedAlias
                && shortcut.Modifiers
                    == (currentShortcut.Modifiers | NativeMethods.ModShift)
                && shortcut.VirtualKey == currentShortcut.VirtualKey)
            {
                return null;
            }

            if (!NativeMethods.RegisterHotKey(
                    Handle,
                    ShortcutProbeKeyId,
                    shortcut.Modifiers,
                    shortcut.VirtualKey))
            {
                int nativeError = Marshal.GetLastWin32Error();
                return shortcut.DisplayText
                    + " is unavailable. Another application may already use it. "
                    + new Win32Exception(nativeError).Message;
            }

            if (!NativeMethods.UnregisterHotKey(Handle, ShortcutProbeKeyId))
            {
                int nativeError = Marshal.GetLastWin32Error();
                string error = "Could not release the shortcut test: "
                    + new Win32Exception(nativeError).Message;
                DiagnosticLog.Write(error);
                return error;
            }

            return null;
        }

        public bool TrySetShortcut(
            ShortcutDefinition shortcut,
            out string error)
        {
            if (shortcut == null)
            {
                throw new ArgumentNullException("shortcut");
            }

            error = null;
            if (currentShortcut != null
                && string.Equals(
                    currentShortcut.Id,
                    shortcut.Id,
                    StringComparison.Ordinal))
            {
                return true;
            }

            ShortcutDefinition previousShortcut = currentShortcut;
            UnregisterInvocationHotKeys();

            if (!NativeMethods.RegisterHotKey(
                    Handle,
                    HotKeyId,
                    shortcut.Modifiers,
                    shortcut.VirtualKey))
            {
                int nativeError = Marshal.GetLastWin32Error();
                error =
                    shortcut.DisplayText
                    + " is unavailable. Another application may already use it. "
                    + new Win32Exception(nativeError).Message;

                if (previousShortcut != null)
                {
                    string restoreError;
                    if (!RegisterShortcut(previousShortcut, out restoreError))
                    {
                        error += " The previous shortcut also could not be restored: "
                            + restoreError;
                    }
                }

                return false;
            }

            currentShortcut = shortcut;
            RegisterShiftedAliasIfNeeded(shortcut);
            DiagnosticLog.Write(
                "Global shortcut registered: "
                + shortcut.DisplayText
                + (shiftedRegistered ? " (plus Win + Shift + ` alias)" : string.Empty)
                + ".");
            return true;
        }

        public static bool RequestShowExistingInstance()
        {
            return RequestExistingInstance(NativeMethods.WmShowSwitcher);
        }

        public static bool RequestExitExistingInstance()
        {
            return RequestExistingInstance(NativeMethods.WmExitSwitcher);
        }

        private static bool RequestExistingInstance(int message)
        {
            IntPtr window = NativeMethods.FindWindow(null, WindowCaption);
            return window != IntPtr.Zero
                && NativeMethods.PostMessage(
                    window,
                    message,
                    IntPtr.Zero,
                    IntPtr.Zero);
        }

        public void Dispose()
        {
            UnregisterNavigationKeys();
            UnregisterInvocationHotKeys();

            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }
        }
    }
}
