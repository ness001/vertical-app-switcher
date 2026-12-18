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
        private string shortcutRegistrationError;
        private bool disposed;

        public SwitcherApplicationContext(bool showImmediately)
        {
            shortcutSettingsStore = new ShortcutSettingsStore();
            shortcutSettings = shortcutSettingsStore.Load();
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
                DiagnosticLog.Write(shortcutRegistrationError);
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
                new ToolStripMenuItem("Set up shortcut...");
            shortcutSetupItem.Click += delegate { ShowShortcutSetup(null); };
            trayMenu.Items.Add(shortcutSetupItem);

            var themeMenuItem = new ToolStripMenuItem("Theme");
            themeDarkItem = new ToolStripMenuItem("Dark");
            themeDarkItem.Click += delegate { ApplyTheme(AppThemeMode.Dark); };
            themeLightItem = new ToolStripMenuItem("Light");
            themeLightItem.Click += delegate { ApplyTheme(AppThemeMode.Light); };
            themeSystemItem = new ToolStripMenuItem("System");
            themeSystemItem.Click += delegate { ApplyTheme(AppThemeMode.System); };
            themeMenuItem.DropDownItems.Add(themeDarkItem);
            themeMenuItem.DropDownItems.Add(themeLightItem);
            themeMenuItem.DropDownItems.Add(themeSystemItem);
            trayMenu.Items.Add(themeMenuItem);
            UpdateThemeMenuChecks();

            startWithWindowsItem = new ToolStripMenuItem("Start with Windows");
            startWithWindowsItem.Click += OnStartWithWindowsClick;
            trayMenu.Items.Add(startWithWindowsItem);

            trayMenu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate { ExitThread(); };
            trayMenu.Items.Add(exitItem);

            appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
                ?? (Icon)SystemIcons.Application.Clone();
            trayIcon = new NotifyIcon
            {
                Icon = appIcon,
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            trayIcon.DoubleClick += delegate { ShowSwitcher(); };
            UpdateShortcutText();
            updates = new UpdateController(trayMenu, trayIcon, ExitThread,
                () => !disposed && !shortcutSetupVisible && !forceStopConfirmationVisible);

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
                ShowNotification("Startup setting unavailable", startupError, ToolTipIcon.Warning);
            }

            if (showImmediately && string.IsNullOrEmpty(shortcutRegistrationError))
            {
                ShowNotification(
                    "Vertical App Switcher is ready",
                    "Press "
                        + hotKey.CurrentShortcut.DisplayText
                        + " to open the switcher.",
                    ToolTipIcon.Info);
            }
            else if (!string.IsNullOrEmpty(shortcutRegistrationError))
            {
                ShowNotification(
                    "Shortcut setup required",
                    shortcutRegistrationError,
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

            if (showImmediately
                || !shortcutSettings.SetupCompleted
                || !string.IsNullOrEmpty(shortcutRegistrationError))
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
            trayMenu.Dispose();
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
