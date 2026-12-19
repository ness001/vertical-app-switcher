using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using System.Security;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherApplicationContext
    {
        private void OnHotKeyPressed()
        {
            if (forceStopConfirmationVisible)
            {
                return;
            }

            if (shortcutSetupVisible)
            {
                if (shortcutSetupForm != null)
                {
                    shortcutSetupForm.CaptureRegisteredShortcut(hotKey.CurrentShortcut);
                }

                ShowShortcutSetup(null);
                return;
            }

            DiagnosticLog.Write("Global shortcut invoked.");

            if (overlay.Visible)
            {
                overlay.HandleNavigationKey(Keys.Escape);
                return;
            }

            ShowSwitcher();
        }

        private void OnExternalShowRequested()
        {
            if (shortcutSetupVisible)
            {
                ShowShortcutSetup(null);
            }
            else
            {
                ShowSwitcher(true);
            }
        }

        private void OnExternalExitRequested()
        {
            DiagnosticLog.Write("External shutdown requested.");
            ExitThread();
        }

        private void OnNavigationKeyPressed(Keys keyData)
        {
            if (!forceStopConfirmationVisible && overlay.CanUseBrowsingHotKeys)
            {
                overlay.SetInputMode(false);
                overlay.HandleNavigationKey(keyData);
            }
        }

        private void OnControllerNavigationRequested(
            ControllerNavigationAction action)
        {
            if (forceStopConfirmationVisible)
            {
                return;
            }

            overlay.SetInputMode(true);
            DiagnosticLog.Write("Controller navigation: " + action + ".");

            switch (action)
            {
                case ControllerNavigationAction.Previous:
                    overlay.HandleNavigationKey(Keys.Up);
                    break;
                case ControllerNavigationAction.Next:
                    overlay.HandleNavigationKey(Keys.Down);
                    break;
                case ControllerNavigationAction.PreviousTab:
                    overlay.HandleNavigationKey(Keys.Left);
                    break;
                case ControllerNavigationAction.NextTab:
                    overlay.HandleNavigationKey(Keys.Right);
                    break;
                case ControllerNavigationAction.Activate:
                    overlay.HandleNavigationKey(Keys.Enter);
                    break;
                case ControllerNavigationAction.Cancel:
                    overlay.HandleNavigationKey(Keys.Escape);
                    break;
                case ControllerNavigationAction.Close:
                    overlay.RequestCloseSelection(CloseRequestSource.ControllerX);
                    break;
                case ControllerNavigationAction.TogglePin:
                    overlay.TogglePinSelection();
                    break;
            }
        }

        private void OnControllerNavigationError(string message)
        {
            DiagnosticLog.Write(message);
            ShowNotification(
                L10n.Text("ControllerUnavailable"),
                message,
                ToolTipIcon.Warning);
        }

        private void OnOverlayVisibilityChanged(object sender, EventArgs eventArgs)
        {
            bool navigationEnabled = overlay.Visible && !forceStopConfirmationVisible;
            controllerNavigation.Enabled = navigationEnabled;
            closedAppTracker.SetOverlayVisible(overlay.Visible);
            OnOverlayNavigationModeChanged();
        }

        private void OnOverlayNavigationModeChanged()
        {
            try
            {
                hotKey.SetNavigationEnabled(
                    overlay.CanUseBrowsingHotKeys && !forceStopConfirmationVisible);
            }
            catch (Win32Exception exception)
            {
                string message =
                    L10n.Text("NavigationEnableFailed", exception.Message);
                DiagnosticLog.Write(message);
                ShowNotification(
                    L10n.Text("KeyboardUnavailable"),
                    message,
                    ToolTipIcon.Warning);
            }
        }

        private void OnInitialShowTimerTick(object sender, EventArgs eventArgs)
        {
            initialShowTimer.Stop();
            initialShowTimer.Dispose();
            initialShowTimer = null;
            if (!shortcutSettings.SetupCompleted
                || shortcutRegistrationError != null)
            {
                ShowShortcutSetup(shortcutRegistrationError?.Text);
            }
            else
            {
                ShowSwitcher(true);
            }
        }

        private void OnShortcutSetupRequested()
        {
            if (shortcutSetupVisible)
            {
                ShowShortcutSetup(null);
                return;
            }

            if (!overlay.Visible)
            {
                return;
            }

            overlay.CloseForShortcutSetup();
            ShowShortcutSetup(null);
            if (!disposed && !overlay.Visible)
            {
                ShowSwitcher(true);
            }
        }

        private void ShowShortcutSetup(string initialStatus)
        {
            if (shortcutSetupVisible)
            {
                if (shortcutSetupForm != null && !shortcutSetupForm.ContainsFocus)
                {
                    shortcutSetupForm.Activate();
                    NativeMethods.ActivateForegroundWindow(shortcutSetupForm.Handle);
                }

                return;
            }

            shortcutSetupVisible = true;
            if (overlay.Visible)
            {
                overlay.HandleNavigationKey(Keys.Escape);
            }

            try
            {
                ShortcutDefinition selectedShortcut =
                    ShortcutDefinition.Find(shortcutSettings.ShortcutId)
                    ?? ShortcutDefinition.Default;
                using (var form = new ShortcutSetupForm(
                    selectedShortcut,
                    initialStatus,
                    appIcon,
                    ApplyShortcut,
                    hotKey.CheckShortcut,
                    ApplyTheme))
                {
                    shortcutSetupForm = form;
                    form.Shown += delegate
                    {
                        form.Activate();
                        NativeMethods.ActivateForegroundWindow(form.Handle);
                    };
                    form.ShowDialog();
                }
            }
            finally
            {
                shortcutSetupForm = null;
                shortcutSetupVisible = false;
            }
        }

        private string ApplyShortcut(ShortcutDefinition shortcut)
        {
            ShortcutDefinition previousShortcut = hotKey.CurrentShortcut;
            if (!hotKey.TrySetShortcut(shortcut, out LocalizedText registrationError))
            {
                DiagnosticLog.Write(registrationError.Text);
                return registrationError.Text;
            }

            var updatedSettings = new ShortcutSettingsData
            {
                ShortcutId = shortcut.Id,
                SetupCompleted = true,
                Language = shortcutSettings.Language,
                Theme = DarkHudTheme.ToSettingValue(DarkHudTheme.Mode)
            };

            try
            {
                shortcutSettingsStore.Save(updatedSettings);
            }
            catch (Exception exception)
                when (exception is IOException
                    || exception is UnauthorizedAccessException
                    || exception is SecurityException
                    || exception is SerializationException
                    || exception is InvalidOperationException)
            {
                LocalizedText rollbackError;
                if (previousShortcut != null
                    && !hotKey.TrySetShortcut(previousShortcut, out rollbackError))
                {
                    DiagnosticLog.Write(rollbackError.Text);
                }

                string message =
                    L10n.Text("SaveShortcutFailed", exception.Message);
                DiagnosticLog.Write(message);
                return message;
            }

            shortcutSettings = updatedSettings;
            shortcutRegistrationError = null;
            UpdateShortcutText();
            ShowNotification(
                L10n.Text("ShortcutUpdated"),
                L10n.Text("PressToOpen", shortcut.DisplayText),
                ToolTipIcon.Info);
            return null;
        }

        private void ApplyTheme(AppThemeMode mode)
        {
            DarkHudTheme.Mode = mode;
            UpdateThemeMenuChecks();
            overlay.RefreshTheme();
            if (shortcutSetupForm != null && !shortcutSetupForm.IsDisposed)
            {
                shortcutSetupForm.RefreshTheme();
            }

            var updatedSettings = new ShortcutSettingsData
            {
                ShortcutId = shortcutSettings.ShortcutId,
                SetupCompleted = shortcutSettings.SetupCompleted,
                Language = shortcutSettings.Language,
                Theme = DarkHudTheme.ToSettingValue(mode)
            };

            try
            {
                shortcutSettingsStore.Save(updatedSettings);
                shortcutSettings = updatedSettings;
            }
            catch (Exception exception)
                when (exception is IOException
                    || exception is UnauthorizedAccessException
                    || exception is SecurityException
                    || exception is SerializationException
                    || exception is InvalidOperationException)
            {
                DiagnosticLog.Write("Theme setting could not be saved: " + exception.Message);
            }
        }

        private ToolStripMenuItem CreateLanguageMenu()
        {
            var menu = new ToolStripMenuItem();
            AddOption(L10n.SystemLanguage, string.Empty);
            AddOption(L10n.English, "English");
            AddOption(L10n.SimplifiedChinese, "简体中文");
            return menu;

            void AddOption(string preference, string label)
            {
                var item = new ToolStripMenuItem(label) { Tag = preference };
                item.Click += delegate { ApplyLanguage(preference); };
                menu.DropDownItems.Add(item);
            }
        }

        private void ApplyLanguage(string preference)
        {
            if (disposed) return;
            // WinForms invokes Click before dismissing the dropdown chain.
            restoreOverlayAfterTrayMenu = trayMenu.Visible;
            try
            {
                if (!shortcutSettingsStore.SaveLanguage(shortcutSettings, preference)) return;
            }
            catch (Exception exception) when (IsStateError(exception) || exception is InvalidOperationException)
            {
                DiagnosticLog.Write("Language setting could not be saved: " + exception.Message);
                ShowNotification(L10n.Text("LanguageSaveFailed"), L10n.Text("LanguageUnchanged"), ToolTipIcon.Warning);
                return;
            }

            L10n.Configure(shortcutSettings.Language);
            RefreshTrayLanguage();
            overlay.RefreshLanguage();
        }

        private void RefreshTrayLanguage()
        {
            foreach ((ToolStripMenuItem item, string key) in trayLabels)
            {
                item.Text = L10n.Text(key);
            }

            foreach (ToolStripMenuItem option in languageMenuItem.DropDownItems)
            {
                string preference = (string)option.Tag;
                if (preference == L10n.SystemLanguage) option.Text = L10n.Text("System");
                option.Checked = shortcutSettings.Language == preference;
            }

            UpdateShortcutText();
            updates.RefreshLanguage();
            trayTypography.Refresh(Cursor.Position);
        }

        private void UpdateThemeMenuChecks()
        {
            AppThemeMode mode = DarkHudTheme.Mode;
            themeDarkItem.Checked = mode == AppThemeMode.Dark;
            themeLightItem.Checked = mode == AppThemeMode.Light;
            themeSystemItem.Checked = mode == AppThemeMode.System;
        }

        private void UpdateShortcutText()
        {
            ShortcutDefinition shortcut = hotKey.CurrentShortcut;
            string shortcutText = shortcut == null ? L10n.Text("ShortcutUnavailable") : shortcut.DisplayText;
            openItem.Text = shortcut == null ? L10n.Text("OpenWithoutShortcut") : L10n.Text("OpenWithShortcut", shortcut.DisplayText);
            trayIcon.Text = "Vertical App Switcher - " + shortcutText;
            overlay.SetInvocationShortcut(shortcutText);
        }

        private void ShowSwitcher()
        {
            ShowSwitcher(false);
        }

        private void ShowSwitcher(bool protectInitialVisibility)
        {
            long perfStart = Stopwatch.GetTimestamp();
            AppWindowCollection activeWindows =
                WindowCatalog.GetSwitchableWindows();
            long perfCatalog = Stopwatch.GetTimestamp();
            closedAppTracker.ObserveWindows(activeWindows);
            AppWindowCollection windows = stateStore.Compose(activeWindows);
            long perfCompose = Stopwatch.GetTimestamp();
            if (windows.Count == 0)
            {
                windows.Dispose();
                ShowNotification(
                    L10n.Text("NoAppsFound"),
                    L10n.Text("NoSwitchableApps"),
                    ToolTipIcon.Info);
                return;
            }

            overlay.ShowWindows(windows, protectInitialVisibility);
            if (SwitcherOverlay.PerfTrace)
            {
                long perfEnd = Stopwatch.GetTimestamp();
                DiagnosticLog.Write("perf show=" + SwitcherOverlay.PerfMs(perfStart, perfEnd)
                    + " catalog=" + SwitcherOverlay.PerfMs(perfStart, perfCatalog)
                    + " compose=" + SwitcherOverlay.PerfMs(perfCatalog, perfCompose)
                    + " overlay=" + SwitcherOverlay.PerfMs(perfCompose, perfEnd)
                    + " windows=" + windows.Count);
            }
        }
    }
}
