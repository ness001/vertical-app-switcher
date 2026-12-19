using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherOverlay
    {
        public void RequestCloseSelection(
            CloseRequestSource source = CloseRequestSource.Standard)
        {
            if (searchFocused
                && (source == CloseRequestSource.KeyboardD
                    || source == CloseRequestSource.KeyboardDelete))
            {
                return;
            }

            AppWindow selected = GetSelectedWindow();
            Action<AppWindow, CloseRequestSource> handler = CloseRequested;
            if (source == CloseRequestSource.KeyboardDelete
                && (selected == null || selected.IsOpen || !selected.IsRecent))
            {
                return;
            }

            if (Visible && !confirmationVisible && selected != null && handler != null)
            {
                handler(selected, source);
            }
        }

        public void TogglePinSelection()
        {
            AppWindow selected = GetSelectedWindow();
            Action<AppWindow> handler = PinToggleRequested;
            if (!confirmationVisible && selected != null && handler != null)
            {
                handler(selected);
            }
        }

        private void ActivateSelection()
        {
            AppWindow selectedWindow = GetSelectedWindow();
            if (selectedWindow == null)
            {
                return;
            }

            switching = true;
            Hide();
            try
            {
                string error;
                bool activated = selectedWindow.Activate(out error);
                if (activated)
                {
                    Action<AppWindow> succeededHandler = ActivationSucceeded;
                    if (succeededHandler != null)
                    {
                        succeededHandler(selectedWindow);
                    }
                }
                else
                {
                    Action<string> handler = ActivationFailed;
                    if (handler != null)
                    {
                        handler(error);
                    }
                }
            }
            finally
            {
                DisposeWindows();
                switching = false;
            }
        }

        private void RequestForceStopSelection()
        {
            AppWindow selected = GetSelectedWindow();
            Action<AppWindow> handler = ForceStopRequested;
            if (!confirmationVisible && selected != null && handler != null)
            {
                handler(selected);
            }
        }

        private AppWindow GetSelectedWindow()
        {
            if (windows == null
                || selectedIndex < 0
                || selectedIndex >= VisibleWindows.Count)
            {
                return null;
            }

            return VisibleWindows[selectedIndex];
        }

        private void ShowItemMenu(Point location)
        {
            AppWindow selected = GetSelectedWindow();
            if (selected == null)
            {
                return;
            }

            bool open = selected.IsOpen;
            bool hasWindow = selected.Handle != IntPtr.Zero;
            activateMenuItem.Text = hasWindow ? "Open window" : "Open app";
            pinMenuItem.Text = selected.IsPinned ? "Unpin app" : "Pin app";
            closeMenuItem.Text = hasWindow ? "Close window" : "Remove from Recent";
            closeMenuItem.Visible = hasWindow || !open;
            closeMenuItem.Enabled = hasWindow || selected.IsRecent;
            forceStopMenuItem.Text = "Force-stop app…";
            forceStopMenuItem.Visible = open;
            showingContextMenu = true;
            NotifyNavigationModeChanged();
            itemMenu.Show(this, location);
        }

        private void OnItemMenuClosed(object sender, ToolStripDropDownClosedEventArgs eventArgs)
        {
            showingContextMenu = false;
            NotifyNavigationModeChanged();
            if (Visible)
            {
                Activate();
                RestoreInputFocus();
            }
        }

        private string GetDetailText(AppWindow window)
        {
            if (!window.IsOpen && window.IsPinned)
            {
                return activeTab == PinnedTab ? "Not running" : "Pinned - not running";
            }

            if (window.IsRecent)
            {
                string target = string.IsNullOrEmpty(window.LaunchTarget)
                    ? window.ProcessName : window.LaunchTarget;
                return activeTab == RecentTab ? target : "Recently closed - " + target;
            }

            if (window.IsTray)
            {
                string tooltip = string.Equals(window.TrayTooltip, window.Title, StringComparison.OrdinalIgnoreCase)
                    ? string.Empty : window.TrayTooltip;
                if (activeTab == TrayTab) return tooltip ?? string.Empty;
                return string.IsNullOrEmpty(tooltip) ? "Notification area" : "Notification area - " + tooltip;
            }

            if (window.IsOnAnotherDesktop)
            {
                return activeTab == DesktopsTab ? window.ProcessName : "Other desktop - " + window.ProcessName;
            }

            return window.IsPinned && activeTab != PinnedTab ? "Pinned - " + window.ProcessName : window.ProcessName;
        }

        private void NotifyNavigationModeChanged()
        {
            NavigationModeChanged?.Invoke();
            UpdateAccessibleDescription();
            Invalidate();
        }

        private void UpdateAccessibleDescription()
        {
            AppWindow selected = GetSelectedWindow();
            AccessibleName = "Vertical App Switcher - " + tabs[activeTab].Title;
            AccessibleDescription = (string.IsNullOrEmpty(tabs[activeTab].Description)
                    ? string.Empty : tabs[activeTab].Description + ". ")
                + VisibleWindows.Count + " apps. "
                + (selected == null ? "No app selected." : searchFocused
                    ? "Current match: " + selected.Title + ". App list does not have focus."
                    : selected.Title + ".")
                + (string.IsNullOrEmpty(searchBox.Text)
                    ? string.Empty
                    : " Search: " + searchBox.Text + ".")
                + (string.IsNullOrEmpty(actionStatus) ? string.Empty : " " + actionStatus)
                + (gamepadInputMode
                    ? " Gamepad hints. D-pad or left stick: Left and Right change tabs;"
                        + " Up and Down select an app. A opens, B dismisses, X closes"
                        + " the window or removes a closed Recent entry, and Y changes the pin state."
                    : searchFocused
                        ? " Search has focus. Type to filter. Up or Down moves focus to the results."
                            + " Enter opens. Control plus 1 through 9 opens a numbered result."
                            + " Tab returns to the list. Escape dismisses."
                        : " Keyboard hints. Left and Right change tabs. Up and Down select"
                            + " an app. Enter opens, Escape dismisses, S searches, P changes"
                            + " the pin state, and D closes the window or removes a closed Recent entry."
                            + " Delete only removes closed Recent entries."
                            + " Control plus 1 through 9 opens a numbered result.")
                + " Press F2 or click the top-right shortcut to change it. Shift+F10 opens the selected app's menu.";
            if (IsHandleCreated && Visible)
            {
                AccessibilityNotifyClients(AccessibleEvents.DescriptionChange, -1);
                if (!searchFocused && selectedIndex >= 0 && selectedIndex < VisibleWindows.Count)
                {
                    int childId = GetRowAccessibleChildId(selectedIndex);
                    AccessibilityNotifyClients(AccessibleEvents.Selection, ObjIdClient, childId);
                    AccessibilityNotifyClients(AccessibleEvents.Focus, ObjIdClient, childId);
                }
            }
        }

        protected override void OnActivated(EventArgs eventArgs)
        {
            overlayActive = true;
            base.OnActivated(eventArgs);
            NotifyNavigationModeChanged();
        }

        protected override void OnVisibleChanged(EventArgs eventArgs)
        {
            if (!Visible)
            {
                overlayActive = false;
            }

            base.OnVisibleChanged(eventArgs);
            NotifyNavigationModeChanged();
        }

        protected override void OnDeactivate(EventArgs eventArgs)
        {
            overlayActive = false;
            NotifyNavigationModeChanged();
            base.OnDeactivate(eventArgs);
            if (showingContextMenu || confirmationVisible)
            {
                return;
            }

            if (DateTime.UtcNow < ignoreDeactivationUntilUtc)
            {
                return;
            }

            if (!switching && Visible)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (!switching && !confirmationVisible
                        && !showingContextMenu && Visible && !ContainsFocus)
                    {
                        HideSwitcher();
                    }
                });
            }
        }

        protected override void WndProc(ref Message message)
        {
            const int displayChange = 0x007e;
            const int settingChange = 0x001a;
            const int dpiChange = 0x02e0;
            base.WndProc(ref message);
            if ((message.Msg == displayChange || message.Msg == settingChange
                    || message.Msg == dpiChange)
                && Visible && !layoutUpdatePending && !IsDisposed && !Disposing)
            {
                layoutUpdatePending = true;
                BeginInvoke((MethodInvoker)delegate
                {
                    layoutUpdatePending = false;
                    if (Visible && !IsDisposed && !Disposing)
                    {
                        ConfigureBounds();
                        EnsureSelectionVisible();
                        Invalidate();
                    }
                });
            }
        }

        protected override void OnResize(EventArgs eventArgs)
        {
            base.OnResize(eventArgs);
            if (Width <= 0 || Height <= 0 || (Region != null && regionSize == Size))
            {
                return;
            }

            regionSize = Size;

            using (GraphicsPath path = CreateRoundedRectangle(
                new RectangleF(0f, 0f, Width, Height),
                16f * uiScale))
            {
                Region oldRegion = Region;
                Region = new Region(path);
                if (oldRegion != null)
                {
                    oldRegion.Dispose();
                }
            }
        }

        private void ConfigureBounds()
        {
            IntPtr foregroundWindow = NativeMethods.GetForegroundWindow();
            Screen screen = foregroundWindow == IntPtr.Zero
                ? Screen.FromPoint(Cursor.Position)
                : Screen.FromHandle(foregroundWindow);
            uiScale = GetUiScale(screen);
            Rectangle workArea = screen.WorkingArea;
            Rectangle screenBounds = screen.Bounds;
            uiScale = Math.Min(uiScale, Math.Min(
                workArea.Width / PanelWidth,
                workArea.Height / (HeaderHeight + ItemHeight + FooterHeight)));

            int maximumLogicalHeight = Math.Max(
                (int)(HeaderHeight + ItemHeight + FooterHeight),
                (int)(workArea.Height / uiScale - EdgeMargin * 2f));
            visibleCapacity = Math.Max(
                1,
                Math.Min(
                    MaximumVisibleItems,
                    (int)((maximumLogicalHeight - HeaderHeight - FooterHeight)
                        / ItemHeight)));
            int largestTab = 1;
            foreach (TabView tab in tabs)
            {
                largestTab = Math.Max(largestTab, tab.Windows.Count);
            }

            visibleCapacity = Math.Min(visibleCapacity, largestTab);

            float logicalHeight =
                HeaderHeight + visibleCapacity * ItemHeight + FooterHeight;
            // One bounds change, skipped when unchanged. Separate Size and Location changes
            // made opening search take 30-50 ms (dotnet-trace: ConfigureBounds, SetBoundsCore).
            int targetWidth = (int)Math.Ceiling(PanelWidth * uiScale);
            int targetHeight = (int)Math.Ceiling(logicalHeight * uiScale);
            var targetBounds = new Rectangle(
                screenBounds.Left + (screenBounds.Width - targetWidth) / 2,
                screenBounds.Top + (screenBounds.Height - targetHeight) / 2,
                targetWidth,
                targetHeight);
            if (Bounds != targetBounds)
            {
                Bounds = targetBounds;
            }

            float searchFontSize = 13f * uiScale;
            if (searchFont == null || searchFont.Size != searchFontSize)
            {
                Font previousSearchFont = searchFont;
                searchFont = new Font("Segoe UI", searchFontSize, FontStyle.Regular, GraphicsUnit.Pixel);
                searchBox.Font = searchFont;
                // WinForms keeps an equal font instance, so only replace it when the size changes.
                previousSearchFont?.Dispose();
            }

            RectangleF searchBounds = GetSearchBounds(PanelWidth);
            searchBox.SetBounds(
                (int)Math.Round((searchBounds.X + 10f) * uiScale),
                (int)Math.Round((searchBounds.Y + 8f) * uiScale),
                (int)Math.Round((searchBounds.Width - 20f) * uiScale),
                searchBox.PreferredHeight);
        }

        private static float GetUiScale(Screen screen)
        {
            try
            {
                if (screen != null)
                {
                    var center = new Point(
                        screen.Bounds.Left + screen.Bounds.Width / 2,
                        screen.Bounds.Top + screen.Bounds.Height / 2);
                    IntPtr monitor = NativeMethods.MonitorFromPoint(
                        center,
                        NativeMethods.MonitorDefaultToNearest);
                    if (monitor != IntPtr.Zero
                        && NativeMethods.GetDpiForMonitor(
                            monitor,
                            NativeMethods.MdtEffectiveDpi,
                            out uint monitorDpiX,
                            out _) == 0
                        && monitorDpiX != 0)
                    {
                        return monitorDpiX / 96f;
                    }
                }
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }

            try
            {
                uint dpi = NativeMethods.GetDpiForSystem();
                return dpi == 0 ? 1f : dpi / 96f;
            }
            catch (EntryPointNotFoundException)
            {
                using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
                {
                    return graphics.DpiX / 96f;
                }
            }
        }
    }
}
