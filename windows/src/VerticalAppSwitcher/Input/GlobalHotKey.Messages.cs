using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class GlobalHotKey
    {
        public void SetNavigationEnabled(bool enabled)
        {
            if (enabled == navigationRegistered)
            {
                return;
            }

            if (!enabled)
            {
                UnregisterNavigationKeys();
                return;
            }

            try
            {
                RegisterNavigationKey(UpKeyId, NativeMethods.VirtualKeyUp);
                RegisterNavigationKey(DownKeyId, NativeMethods.VirtualKeyDown);
                RegisterNavigationKey(EnterKeyId, NativeMethods.VirtualKeyReturn);
                RegisterNavigationKey(EscapeKeyId, NativeMethods.VirtualKeyEscape, NativeMethods.ModNoRepeat);
                RegisterNavigationKey(DeleteKeyId, NativeMethods.VirtualKeyDelete);
                RegisterNavigationKey(PinKeyId, NativeMethods.VirtualKeyP);
                RegisterNavigationKey(HomeKeyId, NativeMethods.VirtualKeyHome);
                RegisterNavigationKey(EndKeyId, NativeMethods.VirtualKeyEnd);
                RegisterNavigationKey(CloseCKeyId, (uint)Keys.C, NativeMethods.ModNoRepeat);
                RegisterNavigationKey(QuitQKeyId, (uint)Keys.Q, NativeMethods.ModNoRepeat);
                RegisterNavigationKey(SearchKeyId, (uint)Keys.S, NativeMethods.ModNoRepeat);
                RegisterNavigationKey(LeftKeyId, (uint)Keys.Left);
                RegisterNavigationKey(RightKeyId, (uint)Keys.Right);
                for (int index = 0; index < 9; index++)
                {
                    RegisterNavigationKey(
                        FirstNumberKeyId + index,
                        (uint)Keys.D1 + (uint)index,
                        NativeMethods.ModControl | NativeMethods.ModNoRepeat);
                    RegisterNavigationKey(
                        FirstNumberPadKeyId + index,
                        (uint)Keys.NumPad1 + (uint)index,
                        NativeMethods.ModControl | NativeMethods.ModNoRepeat);
                    RegisterNavigationKey(
                        FirstPlainNumberKeyId + index,
                        (uint)Keys.D1 + (uint)index,
                        NativeMethods.ModNoRepeat);
                    RegisterNavigationKey(
                        FirstPlainNumberPadKeyId + index,
                        (uint)Keys.NumPad1 + (uint)index,
                        NativeMethods.ModNoRepeat);
                }

                navigationRegistered = true;
            }
            catch (Win32Exception)
            {
                UnregisterNavigationKeys();
                throw;
            }
        }

        protected override void WndProc(ref Message message)
        {
            int hotKeyId = message.WParam.ToInt32();
            if (message.Msg == NativeMethods.WmHotKey
                && (hotKeyId == HotKeyId
                    || hotKeyId == ShiftedHotKeyId))
            {
                pressed();
            }
            else if (message.Msg == NativeMethods.WmHotKey && navigationRegistered)
            {
                if (hotKeyId >= FirstNumberKeyId && hotKeyId < FirstNumberKeyId + 9)
                {
                    navigationPressed(Keys.Control | (Keys)((int)Keys.D1 + hotKeyId - FirstNumberKeyId));
                }
                else if (hotKeyId >= FirstNumberPadKeyId && hotKeyId < FirstNumberPadKeyId + 9)
                {
                    navigationPressed(Keys.Control | (Keys)((int)Keys.NumPad1 + hotKeyId - FirstNumberPadKeyId));
                }
                else if (hotKeyId >= FirstPlainNumberKeyId && hotKeyId < FirstPlainNumberKeyId + 9)
                {
                    navigationPressed((Keys)((int)Keys.D1 + hotKeyId - FirstPlainNumberKeyId));
                }
                else if (hotKeyId >= FirstPlainNumberPadKeyId && hotKeyId < FirstPlainNumberPadKeyId + 9)
                {
                    navigationPressed((Keys)((int)Keys.NumPad1 + hotKeyId - FirstPlainNumberPadKeyId));
                }

                switch (hotKeyId)
                {
                    case UpKeyId:
                        navigationPressed(Keys.Up);
                        break;
                    case DownKeyId:
                        navigationPressed(Keys.Down);
                        break;
                    case EnterKeyId:
                        navigationPressed(Keys.Enter);
                        break;
                    case EscapeKeyId:
                        navigationPressed(Keys.Escape);
                        break;
                    case DeleteKeyId:
                        navigationPressed(Keys.Delete);
                        break;
                    case PinKeyId:
                        navigationPressed(Keys.P);
                        break;
                    case HomeKeyId:
                        navigationPressed(Keys.Home);
                        break;
                    case EndKeyId:
                        navigationPressed(Keys.End);
                        break;
                    case CloseCKeyId:
                        navigationPressed(Keys.C);
                        break;
                    case QuitQKeyId:
                        navigationPressed(Keys.Q);
                        break;
                    case SearchKeyId:
                        navigationPressed(Keys.S);
                        break;
                    case LeftKeyId:
                        navigationPressed(Keys.Left);
                        break;
                    case RightKeyId:
                        navigationPressed(Keys.Right);
                        break;
                }
            }
            else if (message.Msg == NativeMethods.WmShowSwitcher)
            {
                showRequested();
            }
            else if (message.Msg == NativeMethods.WmExitSwitcher)
            {
                exitRequested();
                return;
            }

            base.WndProc(ref message);
        }

        private void RegisterNavigationKey(
            int id,
            uint virtualKey,
            uint modifiers = 0)
        {
            if (!NativeMethods.RegisterHotKey(Handle, id, modifiers, virtualKey))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "Windows could not reserve a navigation key while the switcher is open.");
            }
        }

        private bool RegisterShortcut(
            ShortcutDefinition shortcut,
            out string error)
        {
            if (!NativeMethods.RegisterHotKey(
                    Handle,
                    HotKeyId,
                    shortcut.Modifiers,
                    shortcut.VirtualKey))
            {
                error = new Win32Exception(
                    Marshal.GetLastWin32Error()).Message;
                return false;
            }

            currentShortcut = shortcut;
            RegisterShiftedAliasIfNeeded(shortcut);
            error = null;
            return true;
        }

        private void RegisterShiftedAliasIfNeeded(ShortcutDefinition shortcut)
        {
            if (!shortcut.RegisterShiftedAlias)
            {
                return;
            }

            shiftedRegistered = NativeMethods.RegisterHotKey(
                Handle,
                ShiftedHotKeyId,
                shortcut.Modifiers | NativeMethods.ModShift,
                shortcut.VirtualKey);
            if (!shiftedRegistered)
            {
                DiagnosticLog.Write(
                    "Optional shortcut Win + Shift + ` is unavailable: "
                    + new Win32Exception(
                        Marshal.GetLastWin32Error()).Message);
            }
        }

        private void UnregisterInvocationHotKeys()
        {
            if (currentShortcut != null)
            {
                UnregisterInvocationHotKey(
                    HotKeyId,
                    currentShortcut.DisplayText);
                currentShortcut = null;
            }

            if (shiftedRegistered)
            {
                UnregisterInvocationHotKey(
                    ShiftedHotKeyId,
                    "Win + Shift + `");
                shiftedRegistered = false;
            }
        }

        private void UnregisterInvocationHotKey(int id, string displayName)
        {
            if (!NativeMethods.UnregisterHotKey(Handle, id))
            {
                DiagnosticLog.Write(
                    "Could not unregister "
                    + displayName
                    + ": "
                    + new Win32Exception(
                        Marshal.GetLastWin32Error()).Message);
            }
        }

        private void UnregisterNavigationKeys()
        {
            navigationRegistered = false;
            UnregisterNavigationKey(UpKeyId);
            UnregisterNavigationKey(DownKeyId);
            UnregisterNavigationKey(EnterKeyId);
            UnregisterNavigationKey(EscapeKeyId);
            UnregisterNavigationKey(DeleteKeyId);
            UnregisterNavigationKey(PinKeyId);
            UnregisterNavigationKey(HomeKeyId);
            UnregisterNavigationKey(EndKeyId);
            UnregisterNavigationKey(CloseCKeyId);
            UnregisterNavigationKey(QuitQKeyId);
            UnregisterNavigationKey(SearchKeyId);
            UnregisterNavigationKey(LeftKeyId);
            UnregisterNavigationKey(RightKeyId);
            for (int index = 0; index < 9; index++)
            {
                UnregisterNavigationKey(FirstNumberKeyId + index);
                UnregisterNavigationKey(FirstNumberPadKeyId + index);
                UnregisterNavigationKey(FirstPlainNumberKeyId + index);
                UnregisterNavigationKey(FirstPlainNumberPadKeyId + index);
            }
        }

        private void UnregisterNavigationKey(int id)
        {
            if (!NativeMethods.UnregisterHotKey(Handle, id))
            {
                int error = Marshal.GetLastWin32Error();
                if (error != 0 && error != NativeMethods.ErrorHotKeyNotRegistered)
                {
                    DiagnosticLog.Write(
                        "Could not unregister a navigation key: "
                        + new Win32Exception(error).Message);
                }
            }
        }
    }
}
