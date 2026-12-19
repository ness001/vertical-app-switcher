using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherOverlay
    {
        public void AdvanceSelection()
        {
            if (windows == null || windows.Count == 0)
            {
                return;
            }

            MoveSelection(1);
            Activate();
            FocusBrowsingList();
        }

        public bool HandleNavigationKey(Keys keyData)
        {
            SuppressHoverSelection();
            if (PerfTrace)
            {
                perfKeyTimestamp = Stopwatch.GetTimestamp();
                perfKeyName = (keyData & Keys.KeyCode).ToString();
            }

            if (!Visible)
            {
                return false;
            }

            if (confirmationVisible)
            {
                return true;
            }

            Keys keyCode = keyData & Keys.KeyCode;
            Keys modifiers = keyData & Keys.Modifiers;
            int numberIndex = keyCode >= Keys.D1 && keyCode <= Keys.D9
                ? (int)keyCode - (int)Keys.D1
                : keyCode >= Keys.NumPad1 && keyCode <= Keys.NumPad9
                    ? (int)keyCode - (int)Keys.NumPad1
                    : -1;
            if (numberIndex >= 0
                && (modifiers == Keys.Control || (!searchFocused && modifiers == Keys.None)))
            {
                if (numberIndex < VisibleWindows.Count)
                {
                    SelectIndex(numberIndex);
                    ActivateSelection();
                }

                return true;
            }

            if (keyCode == Keys.Tab
                && (modifiers == Keys.None || modifiers == Keys.Shift))
            {
                if (searchFocused)
                {
                    FocusBrowsingList();
                }
                else
                {
                    MoveSelection(modifiers == Keys.Shift ? -1 : 1);
                }

                return true;
            }

            if (!searchFocused && ((modifiers == Keys.None && keyCode == Keys.Apps)
                || (modifiers == Keys.Shift && keyCode == Keys.F10)))
            {
                ShowItemMenu(new Point(Width / 2, (int)(HeaderHeight * uiScale)));
                return true;
            }

            if (!searchFocused && modifiers == Keys.None && keyCode == Keys.F2)
            {
                ShortcutSetupRequested?.Invoke();
                return true;
            }

            if (modifiers != Keys.None)
            {
                return false;
            }

            if (keyCode == Keys.Escape)
            {
                if (searchExpanded)
                {
                    CloseSearch();
                }
                else
                {
                    HideSwitcher();
                }

                return true;
            }

            if (keyCode == Keys.Up || keyCode == Keys.Down)
            {
                if (searchFocused)
                {
                    if (VisibleWindows.Count > 0)
                    {
                        FocusBrowsingList();
                        SelectIndex(selectedIndex >= 0 ? selectedIndex : 0);
                    }
                }
                else
                {
                    MoveSelection(keyCode == Keys.Up ? -1 : 1);
                }

                return true;
            }

            if (keyCode == Keys.Enter)
            {
                ActivateSelection();
                return true;
            }

            if (searchFocused)
            {
                return false;
            }

            if (keyCode == Keys.S)
            {
                ShowSearch();
                return true;
            }

            if (keyCode == Keys.Left || keyCode == Keys.Right)
            {
                SwitchTab(keyCode == Keys.Left ? -1 : 1);
                return true;
            }

            if (keyCode == Keys.Home)
            {
                SelectIndex(0);
                return true;
            }

            if (keyCode == Keys.End && windows != null)
            {
                SelectIndex(VisibleWindows.Count - 1);
                return true;
            }

            if (keyCode == Keys.Space)
            {
                ActivateSelection();
                return true;
            }

            if (keyCode == Keys.Delete)
            {
                RequestCloseSelection(CloseRequestSource.KeyboardDelete);
                return true;
            }

            if (keyCode == Keys.C)
            {
                RequestCloseSelection(CloseRequestSource.KeyboardC);
                return true;
            }

            if (keyCode == Keys.Q)
            {
                RequestForceStopSelection(fromKeyboard: true);
                return true;
            }

            if (keyCode == Keys.P)
            {
                TogglePinSelection();
                return true;
            }

            return false;
        }

        private void ShowSearch()
        {
            if (!searchExpanded)
            {
                searchExpanded = true;
                // Keep the window size and show one row fewer when a row still fits.
                // Resizing (SetWindowPos and the window region) was about half of the
                // 20 ms spent opening search (dotnet-trace: ShowSearch).
                int searchFit = (int)((Height / uiScale - HeaderHeight - FooterHeight) / ItemHeight);
                if (searchFit >= 1)
                {
                    visibleCapacity = Math.Min(visibleCapacity, searchFit);
                }
                else
                {
                    ConfigureBounds();
                }

                EnsureSelectionVisible();
                searchBox.Visible = true;
            }

            // Paint the open search box before moving focus. Moving focus re-registers
            // about 30 navigation keys and took 5-16 ms before the first paint (step timing).
            searchFocused = true;
            Invalidate();
            Update();
            searchBox.Focus();
        }

        private void CloseSearch()
        {
            searchBox.Clear();
            searchExpanded = false;
            searchBox.Visible = false;
            FocusBrowsingList();
            ConfigureBounds();
            EnsureSelectionVisible();
            UpdateAccessibleDescription();
            Invalidate();
        }

        private void OnSearchEntered(object sender, EventArgs eventArgs)
        {
            searchFocused = true;
            SetInputMode(false);
            NotifyNavigationModeChanged();
        }

        private string GetNumberShortcutLabel(int index)
        {
            return searchFocused ? $"Ctrl+{index + 1}" : (index + 1).ToString();
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs eventArgs)
        {
            SetInputMode(false);
            if (HandleNavigationKey(eventArgs.KeyData))
            {
                eventArgs.Handled = true;
                eventArgs.SuppressKeyPress = true;
            }
        }

        private void OnSearchTextChanged(object sender, EventArgs eventArgs)
        {
            long perfStart = PerfTrace ? Stopwatch.GetTimestamp() : 0;
            SaveTabSelection();
            ApplySearchFilter();
            if (PerfTrace)
            {
                perfKeyTimestamp = perfStart;
                perfKeyName = "SearchText";
                DiagnosticLog.Write("perf search=" + PerfMs(perfStart, Stopwatch.GetTimestamp()));
            }

            actionMessage = null;
            UpdateAccessibleDescription();
            Invalidate();
        }

        private void FocusBrowsingList()
        {
            searchFocused = false;
            ActiveControl = null;
            Focus();
            NotifyNavigationModeChanged();
        }

        private void RestoreInputFocus()
        {
            if (searchFocused)
            {
                searchBox.Focus();
            }
            else
            {
                FocusBrowsingList();
            }
        }

        public void SetInputMode(bool gamepad)
        {
            if (gamepad && searchFocused)
            {
                FocusBrowsingList();
            }

            if (gamepadInputMode == gamepad)
            {
                return;
            }

            gamepadInputMode = gamepad;
            if (gamepad)
            {
                gamepadMouseOrigin = Cursor.Position;
                shortcutChipHovered = false;
                Cursor = Cursors.Default;
            }

            UpdateAccessibleDescription();
            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message message, Keys keyData)
        {
            SetInputMode(false);
            Keys keyCode = keyData & Keys.KeyCode;
            bool isKeyRepeat = (message.Msg == 0x0100 || message.Msg == 0x0104)
                && (message.LParam.ToInt64() & (1L << 30)) != 0;
            if (isKeyRepeat && (keyCode == Keys.Escape || (!searchFocused && (keyCode == Keys.C || keyCode == Keys.Q))))
            {
                return true;
            }

            return HandleNavigationKey(keyData)
                || base.ProcessCmdKey(ref message, keyData);
        }
    }
}
