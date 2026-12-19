using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace VerticalAppSwitcher
{
    internal sealed partial class SwitcherApplicationContext : ApplicationContext
    {
        private readonly SwitcherOverlay overlay;
        private readonly GlobalHotKey hotKey;
        private readonly ShortcutSettingsStore shortcutSettingsStore;
        private ShortcutSettingsData shortcutSettings;
        private readonly XInputNavigationService controllerNavigation;
        private readonly AppStateStore stateStore;
        private readonly ClosedAppTracker closedAppTracker;
        private readonly NotifyIcon trayIcon;
        private readonly Icon appIcon;
        private readonly ContextMenuStrip trayMenu;
        private readonly ToolStripMenuItem openItem;
        private readonly (ToolStripMenuItem Item, string Key)[] trayLabels;
        private readonly ToolStripMenuItem languageMenuItem;
        private readonly MenuTypography trayTypography;
        private readonly ToolStripMenuItem themeDarkItem;
        private readonly ToolStripMenuItem themeLightItem;
        private readonly ToolStripMenuItem themeSystemItem;
        private readonly ToolStripMenuItem startWithWindowsItem;
        private readonly UpdateController updates;
        private Timer initialShowTimer;
        private Timer warmUpTimer;
        private ShortcutSetupForm shortcutSetupForm;
        private bool shortcutSetupVisible;
        private bool forceStopConfirmationVisible;
        private LocalizedText shortcutRegistrationError;
        private bool disposed;
        private bool restoreOverlayAfterTrayMenu;

        public SwitcherApplicationContext(bool showImmediately)
        {
            shortcutSettingsStore = new ShortcutSettingsStore();
            shortcutSettings = shortcutSettingsStore.Load();
            L10n.Configure(shortcutSettings.Language);
            DarkHudTheme.Mode = DarkHudTheme.ParseMode(shortcutSettings.Theme);
            stateStore = new AppStateStore();
            overlay = new SwitcherOverlay();
            overlay.ActivationFailed += OnActivationFailed;
            overlay.ActivationSucceeded += OnActivationSucceeded;
            overlay.PinToggleRequested += OnPinToggleRequested;
            overlay.CloseRequested += OnCloseRequested;
            overlay.ForceStopRequested += OnForceStopRequested;
            overlay.ShortcutSetupRequested += OnShortcutSetupRequested;

            hotKey = new GlobalHotKey(
                OnHotKeyPressed,
                OnExternalShowRequested,
                OnExternalExitRequested,
                OnNavigationKeyPressed);
            ShortcutDefinition configuredShortcut =
                ShortcutDefinition.Find(shortcutSettings.ShortcutId);
            if (!hotKey.TrySetShortcut(
                    configuredShortcut,
                    out shortcutRegistrationError))
            {
                DiagnosticLog.Write(shortcutRegistrationError.Text);
            }

            controllerNavigation = new XInputNavigationService();
            controllerNavigation.NavigationRequested +=
                OnControllerNavigationRequested;
            controllerNavigation.Error += OnControllerNavigationError;
            closedAppTracker = new ClosedAppTracker(stateStore);
            closedAppTracker.Error += OnClosedAppTrackerError;
            closedAppTracker.WindowsClosed += OnWindowsClosed;
            overlay.VisibleChanged += OnOverlayVisibilityChanged;
            overlay.NavigationModeChanged += OnOverlayNavigationModeChanged;

            trayMenu = new ContextMenuStrip();

            openItem = new ToolStripMenuItem();
            openItem.Click += delegate { ShowSwitcher(); };
            trayMenu.Items.Add(openItem);

            var shortcutSetupItem =
                new ToolStripMenuItem();
            shortcutSetupItem.Click += delegate { ShowShortcutSetup(null); };
            trayMenu.Items.Add(shortcutSetupItem);

            var themeMenuItem = new ToolStripMenuItem();
            themeDarkItem = new ToolStripMenuItem();
            themeDarkItem.Click += delegate { ApplyTheme(AppThemeMode.Dark); };
            themeLightItem = new ToolStripMenuItem();
            themeLightItem.Click += delegate { ApplyTheme(AppThemeMode.Light); };
            themeSystemItem = new ToolStripMenuItem();
            themeSystemItem.Click += delegate { ApplyTheme(AppThemeMode.System); };
            themeMenuItem.DropDownItems.Add(themeDarkItem);
            themeMenuItem.DropDownItems.Add(themeLightItem);
            themeMenuItem.DropDownItems.Add(themeSystemItem);
            trayMenu.Items.Add(themeMenuItem);
            UpdateThemeMenuChecks();
            languageMenuItem = CreateLanguageMenu();
            trayMenu.Items.Add(languageMenuItem);

            startWithWindowsItem = new ToolStripMenuItem();
            startWithWindowsItem.Click += OnStartWithWindowsClick;
            trayMenu.Items.Add(startWithWindowsItem);

            trayMenu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem();
            exitItem.Click += delegate { ExitThread(); };
            trayMenu.Items.Add(exitItem);
            trayLabels = new[]
            {
                (shortcutSetupItem, "SetupShortcut"), (themeMenuItem, "Theme"),
                (themeDarkItem, "Dark"), (themeLightItem, "Light"), (themeSystemItem, "System"),
                (languageMenuItem, "Language"), (startWithWindowsItem, "StartWithWindows"),
                (exitItem, "Exit")
            };

            appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
                ?? (Icon)SystemIcons.Application.Clone();
            trayIcon = new NotifyIcon
            {
                Icon = appIcon,
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            trayIcon.DoubleClick += delegate { ShowSwitcher(); };
            trayIcon.MouseDown += (_, args) =>
            {
                if (args.Button == MouseButtons.Right) overlay.BeginTrayInteraction();
            };
            trayIcon.MouseUp += (_, args) =>
            {
                // NotifyIcon opens the menu before raising MouseUp.
                if (args.Button == MouseButtons.Right && !trayMenu.Visible) overlay.EndTrayInteraction(false);
            };
            trayMenu.Opening += (_, _) =>
            {
                overlay.BeginTrayInteraction();
                trayTypography.Refresh(Cursor.Position);
            };
            trayMenu.Closed += (_, args) =>
            {
                bool restore = restoreOverlayAfterTrayMenu || args.CloseReason == ToolStripDropDownCloseReason.Keyboard;
                restoreOverlayAfterTrayMenu = false;
                overlay.EndTrayInteraction(restore);
            };
            updates = new UpdateController(trayMenu, trayIcon, ExitThread,
                () => !disposed && !shortcutSetupVisible && !forceStopConfirmationVisible);
            trayTypography = new MenuTypography(trayMenu);
            RefreshTrayLanguage();

            string startupError;
            bool startupEnabled;
            if (StartupRegistration.TryGetEnabled(out startupEnabled, out startupError))
            {
                startWithWindowsItem.Checked = startupEnabled;
            }
            else
            {
                startWithWindowsItem.Enabled = false;
                DiagnosticLog.Write(startupError);
                ShowNotification(L10n.Text("StartupUnavailable"), startupError, ToolTipIcon.Warning);
            }

            if (showImmediately && shortcutRegistrationError == null)
            {
                ShowNotification(
                    L10n.Text("Ready"),
                    L10n.Text("PressToOpen", hotKey.CurrentShortcut.DisplayText),
                    ToolTipIcon.Info);
            }
            else if (shortcutRegistrationError != null)
            {
                ShowNotification(
                    L10n.Text("SetupRequired"),
                    shortcutRegistrationError.Text,
                    ToolTipIcon.Warning);
            }

            controllerNavigation.Start();
            ForegroundWindowOrder.Start();
            closedAppTracker.Start();

            // Extract icons and app names and prepare the window once after startup, so the
            // first open does not pay for them. The first open took 340-480 ms; later opens about 70 ms
            // (VAS_PERF_TRACE timing).
            warmUpTimer = new Timer { Interval = 2000 };
            warmUpTimer.Tick += delegate
            {
                if (warmUpTimer != null)
                {
                    warmUpTimer.Stop();
                    warmUpTimer.Dispose();
                    warmUpTimer = null;
                }
                if (disposed || overlay.Visible)
                {
                    return;
                }

                try
                {
                    overlay.PrepareForFirstShow(
                        stateStore.Compose(WindowCatalog.GetSwitchableWindows()));
                }
                catch (Exception exception)
                    when (exception is IOException
                        || exception is UnauthorizedAccessException
                        || exception is Win32Exception
                        || exception is InvalidOperationException)
                {
                    DiagnosticLog.Write("Cache warm-up skipped: " + exception.Message);
                }
            };
            warmUpTimer.Start();

            if (showImmediately || !shortcutSettings.SetupCompleted || shortcutRegistrationError != null)
            {
                initialShowTimer = new Timer { Interval = 150 };
                initialShowTimer.Tick += OnInitialShowTimerTick;
                initialShowTimer.Start();
            }
        }

        protected override void ExitThreadCore()
        {
            DisposeResources();
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeResources();
            }

            base.Dispose(disposing);
        }

        private void OnStartWithWindowsClick(object sender, EventArgs eventArgs)
        {
            bool enabled = !startWithWindowsItem.Checked;
            string error;
            if (!StartupRegistration.TrySetEnabled(enabled, out error))
            {
                DiagnosticLog.Write(error);
                MessageBox.Show(
                    error,
                    "Vertical App Switcher",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            startWithWindowsItem.Checked = enabled;
        }

        private void ShowNotification(string title, string text, ToolTipIcon icon)
        {
            trayIcon.BalloonTipTitle = title;
            trayIcon.BalloonTipText = text;
            trayIcon.BalloonTipIcon = icon;
            trayIcon.ShowBalloonTip(2500);
        }

        private void DisposeResources()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            updates?.Dispose();
            if (initialShowTimer != null)
            {
                initialShowTimer.Stop();
                initialShowTimer.Dispose();
                initialShowTimer = null;
            }

            if (warmUpTimer != null)
            {
                warmUpTimer.Stop();
                warmUpTimer.Dispose();
                warmUpTimer = null;
            }

            trayIcon.Visible = false;
            trayIcon.Dispose();
            appIcon.Dispose();
            trayTypography.Dispose();
            overlay.VisibleChanged -= OnOverlayVisibilityChanged;
            overlay.NavigationModeChanged -= OnOverlayNavigationModeChanged;
            overlay.ActivationFailed -= OnActivationFailed;
            overlay.ActivationSucceeded -= OnActivationSucceeded;
            overlay.PinToggleRequested -= OnPinToggleRequested;
            overlay.CloseRequested -= OnCloseRequested;
            overlay.ForceStopRequested -= OnForceStopRequested;
            overlay.ShortcutSetupRequested -= OnShortcutSetupRequested;
            closedAppTracker.Error -= OnClosedAppTrackerError;
            closedAppTracker.WindowsClosed -= OnWindowsClosed;
            closedAppTracker.Dispose();
            ForegroundWindowOrder.Stop();
            controllerNavigation.NavigationRequested -=
                OnControllerNavigationRequested;
            controllerNavigation.Error -= OnControllerNavigationError;
            controllerNavigation.Dispose();
            hotKey.Dispose();
            overlay.Dispose();
            DiagnosticLog.Write("Application stopped.");
        }
    }
}
