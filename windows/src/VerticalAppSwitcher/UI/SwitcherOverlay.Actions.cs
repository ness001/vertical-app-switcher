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
                && (source == CloseRequestSource.KeyboardC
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

        private void RequestForceStopSelection(bool fromKeyboard = false)
        {
            if (fromKeyboard && searchFocused)
            {
                return;
            }

            AppWindow selected = GetSelectedWindow();
            Action<AppWindow> handler = ForceStopRequested;
            if (Visible && !confirmationVisible && selected != null && handler != null)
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
            if (!RefreshItemMenu()) return;
            showingContextMenu = true;
            NotifyNavigationModeChanged();
            itemMenu.Show(this, location);
        }

        private bool RefreshItemMenu()
        {
            AppWindow selected = GetSelectedWindow();
            if (selected == null) return false;

            bool open = selected.IsOpen;
            bool hasWindow = selected.Handle != IntPtr.Zero;
            activateMenuItem.Text = hasWindow ? L10n.Text("OpenWindow") : L10n.Text("OpenApp");
            pinMenuItem.Text = selected.IsPinned ? L10n.Text("UnpinApp") : L10n.Text("PinApp");
            closeMenuItem.Text = hasWindow ? L10n.Text("CloseWindow") : open && selected.IsTray ? L10n.Text("CloseApp") : L10n.Text("RemoveRecent");
            closeMenuItem.Visible = hasWindow || (open && selected.IsTray) || !open;
            closeMenuItem.Enabled = hasWindow || (open && selected.IsTray) || selected.IsRecent;
            forceStopMenuItem.Text = L10n.Text("ForceQuitApp");
            forceStopMenuItem.Visible = open;
            return true;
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
            string folderPath = !string.IsNullOrEmpty(window.LaunchTarget)
                && WindowCatalog.IsExplorer(window.ProcessName, window.ExecutablePath)
                ? window.LaunchTarget : null;
            string detail = folderPath ?? window.ProcessName;
            if (window.IsPinned && !window.IsOpen)
            {
                string status = activeTab == PinnedTab ? L10n.Text("NotRunning") : L10n.Text("PinnedNotRunning");
                return folderPath == null ? status : $"{folderPath} · {status}";
            }

            if (window.IsRecent)
            {
                string target = string.IsNullOrEmpty(window.LaunchTarget)
                    ? window.ProcessName : window.LaunchTarget;
                return activeTab == RecentTab ? target : L10n.Text("RecentSubtitle", target);
            }

            if (window.IsTray)
            {
                string tooltip = folderPath ?? (string.Equals(window.TrayTooltip, window.Title, StringComparison.OrdinalIgnoreCase)
                    ? string.Empty : window.TrayTooltip);
                if (activeTab == TrayTab) return tooltip ?? string.Empty;
                return string.IsNullOrEmpty(tooltip) ? L10n.Text("NotificationArea") : L10n.Text("TraySubtitle", tooltip);
            }

            if (window.IsOnAnotherDesktop)
            {
                return activeTab == DesktopsTab ? detail : L10n.Text("DesktopSubtitle", detail);
            }

            return window.IsPinned && activeTab != PinnedTab ? L10n.Text("PinnedSubtitle", detail) : detail;
        }

        private void NotifyNavigationModeChanged()
        {
            NavigationModeChanged?.Invoke();
            UpdateAccessibleDescription();
            Invalidate();
        }

        private void UpdateAccessibleDescription(bool announceSelection = true)
        {
            AppWindow selected = GetSelectedWindow();
            AccessibleName = "Vertical App Switcher - " + tabs[activeTab].Title;
            string actionStatus = actionMessage?.Text;
            AccessibleDescription = (string.IsNullOrEmpty(tabs[activeTab].Description)
                    ? string.Empty : L10n.Text("AccessibleSearchResultTitle", tabs[activeTab].Description) + " ")
                + L10n.Text("AppsCount", VisibleWindows.Count)
                + (selected == null ? L10n.Text("NoAppSelected") : searchFocused
                    ? L10n.Text("CurrentMatch", selected.Title)
                    : L10n.Text("AccessibleSearchResultTitle", selected.Title))
                + (string.IsNullOrEmpty(searchBox.Text)
                    ? string.Empty
                    : L10n.Text("SearchAnnouncement", searchBox.Text))
                + (string.IsNullOrEmpty(actionStatus) ? string.Empty : " " + actionStatus)
                + (gamepadInputMode
                    ? L10n.Text("GamepadAnnouncement")
                    : searchFocused
                        ? L10n.Text("SearchAnnouncementHelp")
                        : L10n.Text("KeyboardAnnouncement"))
                + L10n.Text("ShortcutAnnouncement");
            if (IsHandleCreated && Visible)
            {
                AccessibilityNotifyClients(AccessibleEvents.DescriptionChange, -1);
                if (announceSelection && !searchFocused && selectedIndex >= 0 && selectedIndex < VisibleWindows.Count)
                {
                    int childId = GetRowAccessibleChildId(selectedIndex);
                    AccessibilityNotifyClients(AccessibleEvents.Selection, ObjIdClient, childId);
                    AccessibilityNotifyClients(AccessibleEvents.Focus, ObjIdClient, childId);
                }
            }
        }

        protected override void OnActivated(EventArgs eventArgs)
        {
            shellFocusTimer?.Stop();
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
            if (showingContextMenu || confirmationVisible || trayInteraction)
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
                    if (!ShouldDismissAfterDeactivation()) return;
                    if (ShellTrayHasFocus())
                    {
                        // Explorer can focus the taskbar/overflow before delivering NotifyIcon's mouse event.
                        // Leave the overlay intact while the user traverses the tray, including by keyboard.
                        if (shellFocusTimer == null)
                        {
                            shellFocusTimer = new Timer { Interval = 100 };
                            shellFocusTimer.Tick += OnShellFocusTick;
                        }
                        shellFocusTimer.Start();
                    }
                    else
                    {
                        HideSwitcher();
                    }
                });
            }
        }

        private bool ShouldDismissAfterDeactivation() =>
            !switching && !confirmationVisible && !showingContextMenu && !trayInteraction && Visible && !ContainsFocus;

        private void OnShellFocusTick(object sender, EventArgs args)
        {
            bool dismiss = ShouldDismissAfterDeactivation();
            if (dismiss && ShellTrayHasFocus()) return;
            shellFocusTimer.Stop();
            if (dismiss) HideSwitcher();
        }

        private static bool ShellTrayHasFocus()
        {
            IntPtr foreground = NativeMethods.GetForegroundWindow();
            if (foreground == IntPtr.Zero) return false;
            var className = new System.Text.StringBuilder(64);
            NativeMethods.GetClassName(foreground, className, className.Capacity);
            return className.ToString() is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd"
                or "NotifyIconOverflowWindow" or "TopLevelWindowForOverflowXamlIsland";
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

            RefreshSearchFont();
            LayoutSearchBox();
        }

        private void RefreshSearchFont(bool languageChanged = false)
        {
            float size = 13f * uiScale;
            if (!languageChanged && searchFont?.Size == size) return;

            Font next = LocalizedUiFont.Create("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel);
            if (next.Equals(searchFont))
            {
                next.Dispose();
                return;
            }

            Font previous = searchFont;
            searchFont = next;
            searchBox.Font = searchFont;
            previous?.Dispose();
            LayoutSearchBox();
        }

        private void LayoutSearchBox()
        {
            RectangleF searchBounds = GetSearchBounds(PanelWidth);
            searchBox.SetBounds(
                (int)Math.Round((searchBounds.X + 10f) * uiScale),
                (int)Math.Round((searchBounds.Y + 8f) * uiScale),
                (int)Math.Round((searchBounds.Width - 20f) * uiScale),
                searchBox.PreferredHeight);
        }

        internal static float GetUiScale(Screen screen)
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
