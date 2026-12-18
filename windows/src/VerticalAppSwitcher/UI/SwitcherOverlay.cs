using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VerticalAppSwitcher
{
    internal enum CloseRequestSource
    {
        Standard,
        KeyboardD,
        KeyboardDelete,
        ControllerX
    }

    internal sealed partial class SwitcherOverlay : Form
    {
        private const float PanelWidth = 390f;
        private const float CollapsedHeaderHeight = 124f;
        private const float SearchHeaderHeight = 168f;
        private const float ItemHeight = 68f;
        private const float FooterHeight = 60f;
        private const float EdgeMargin = 24f;
        private const float TabTop = 72f;
        private const float TabHeight = 40f;
        private const float TabGap = 4f;
        private const int MaximumVisibleItems = 9;
        private const int OpenTab = 0;
        private const int PinnedTab = 1;
        private const int RecentTab = 2;
        private const int TrayTab = 3;
        private const int DesktopsTab = 4;

        private readonly TabView[] tabs =
        {
            new TabView("Open", "Windows on this desktop", "No open windows"),
            new TabView("Pinned", string.Empty, "No pinned apps"),
            new TabView("Recent", "Closed apps saved to open again", "No recently closed apps"),
            new TabView("Tray", "Apps in the Windows notification area", "No tray apps found"),
            new TabView("Desktops", "Windows on other virtual desktops", "No windows on other desktops")
        };

        private readonly Font headerFont = CreateOverlayFont(15f, FontStyle.Bold);
        private readonly Font subtitleFont = CreateOverlayFont(11f, FontStyle.Regular);
        private readonly Font shortcutFont = CreateOverlayFont(11f, FontStyle.Bold);
        private readonly Font itemTitleFont = CreateOverlayFont(13f, FontStyle.Bold);
        private readonly Font detailFont = CreateOverlayFont(10.5f, FontStyle.Regular);
        private readonly Font badgeFont = CreateOverlayFont(9f, FontStyle.Bold);
        private readonly TextBox searchBox = new TextBox();
        private readonly ContextMenuStrip itemMenu = new ContextMenuStrip();
        private readonly ToolStripMenuItem activateMenuItem =
            new ToolStripMenuItem();
        private readonly ToolStripMenuItem pinMenuItem =
            new ToolStripMenuItem();
        private readonly ToolStripMenuItem closeMenuItem =
            new ToolStripMenuItem();
        private readonly ToolStripMenuItem forceStopMenuItem =
            new ToolStripMenuItem();

        private AppWindowCollection windows;
        private Font searchFont;
        private int activeTab;
        private int selectedIndex = -1;
        private int firstVisibleIndex;
        private int visibleCapacity;
        private float uiScale = 1f;
        private bool switching;
        private bool showingContextMenu;
        private bool confirmationVisible;
        private bool searchFocused;
        private bool searchExpanded;
        private bool overlayActive;
        private bool layoutUpdatePending;
        private bool shortcutChipHovered;
        private bool gamepadInputMode;
        private Point gamepadMouseOrigin;
        private RectangleF shortcutChipBounds;
        private string invocationShortcut = ShortcutDefinition.Default.DisplayText;
        private string actionStatus;
        private int pressedIndex = -1;
        private Size regionSize;
        private readonly Dictionary<Size, Bitmap> panelBackgrounds =
            new Dictionary<Size, Bitmap>();
        private float panelBackgroundScale;
        private OverlayThemePalette panelBackgroundTheme;
        private OverlayThemePalette theme = OverlayThemePalette.Current();
        private readonly Dictionary<AppWindow, Bitmap> iconBitmaps =
            new Dictionary<AppWindow, Bitmap>();
        private readonly Dictionary<string, Bitmap> pathBitmaps =
            new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        // Opt-in timing for performance audits (set VAS_PERF_TRACE=1). Off by default.
        internal static readonly bool PerfTrace =
            Environment.GetEnvironmentVariable("VAS_PERF_TRACE") == "1";
        private long perfKeyTimestamp;
        private string perfKeyName;
        private bool hoverSuppressed;
        private Point hoverOrigin;
        private DateTime ignoreDeactivationUntilUtc = DateTime.MinValue;

        public SwitcherOverlay()
        {
            Text = "Vertical App Switcher";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = theme.FormBackground;
            Opacity = 1d;
            DoubleBuffered = true;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint,
                true);

            searchBox.BorderStyle = BorderStyle.None;
            searchBox.BackColor = theme.SearchBackground;
            searchBox.ForeColor = theme.SearchForeground;
            searchBox.Font = itemTitleFont;
            searchBox.PlaceholderText = "Title or process name";
            searchBox.AccessibleName = "Search current tab";
            searchBox.AccessibleDescription =
                "Filter by title or process name. Up or Down moves focus to the results. Enter opens the current match. Tab returns to the list.";
            searchBox.TabStop = false;
            searchBox.Visible = false;
            searchBox.Enter += OnSearchEntered;
            searchBox.TextChanged += OnSearchTextChanged;
            searchBox.KeyDown += OnSearchKeyDown;
            Controls.Add(searchBox);

            activateMenuItem.Click += delegate { ActivateSelection(); };
            pinMenuItem.Click += delegate { TogglePinSelection(); };
            closeMenuItem.Click += delegate { RequestCloseSelection(); };
            forceStopMenuItem.Click += delegate { RequestForceStopSelection(); };
            itemMenu.Items.AddRange(new ToolStripItem[]
            {
                activateMenuItem,
                pinMenuItem,
                new ToolStripSeparator(),
                closeMenuItem,
                forceStopMenuItem
            });
            itemMenu.Closed += OnItemMenuClosed;
        }

        public event Action<string> ActivationFailed;
        public event Action<AppWindow> ActivationSucceeded;
        public event Action<AppWindow> PinToggleRequested;
        public event Action<AppWindow, CloseRequestSource> CloseRequested;
        public event Action<AppWindow> ForceStopRequested;
        public event Action ShortcutSetupRequested;
        public event Action NavigationModeChanged;

        public bool CanUseBrowsingHotKeys
        {
            get
            {
                return Visible && overlayActive && !searchFocused
                    && !confirmationVisible && !showingContextMenu;
            }
        }

        private float HeaderHeight
        {
            get { return searchExpanded ? SearchHeaderHeight : CollapsedHeaderHeight; }
        }

        private List<AppWindow> VisibleWindows
        {
            get { return tabs[activeTab].FilteredWindows; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int dropShadow = 0x00020000;
                CreateParams parameters = base.CreateParams;
                parameters.ClassStyle |= dropShadow;
                return parameters;
            }
        }

        public void ShowWindows(
            AppWindowCollection nextWindows,
            bool protectInitialVisibility)
        {
            SuppressHoverSelection();
            RefreshThemePalette();
            IntPtr foregroundWindow = NativeMethods.GetForegroundWindow();
            DisposeWindows();
            FocusBrowsingList();
            searchExpanded = false;
            searchBox.Visible = false;
            searchBox.Clear();
            windows = nextWindows;
            gamepadInputMode = false;
            activeTab = OpenTab;
            RebuildTabs();
            if (VisibleWindows.Count == 0)
            {
                for (int index = 1; index < tabs.Length; index++)
                {
                    if (tabs[index].Windows.Count > 0)
                    {
                        activeTab = index;
                        break;
                    }
                }
            }

            selectedIndex = VisibleWindows.Count > 0 ? 0 : -1;
            if (activeTab == OpenTab && VisibleWindows.Count > 1)
            {
                int foregroundIndex = VisibleWindows.FindIndex(
                    item => item.Handle == foregroundWindow);
                if (foregroundIndex >= 0)
                {
                    selectedIndex = (foregroundIndex + 1) % VisibleWindows.Count;
                }
            }

            firstVisibleIndex = 0;
            SaveTabSelection();
            actionStatus = null;
            ignoreDeactivationUntilUtc = protectInitialVisibility
                ? DateTime.UtcNow.AddSeconds(1.5d)
                : DateTime.MinValue;
            ConfigureBounds();
            EnsureSelectionVisible();
            UpdateAccessibleDescription();

            if (!Visible)
            {
                Show();
            }

            WindowState = FormWindowState.Normal;
            Activate();
            FocusBrowsingList();
            NativeMethods.ActivateForegroundWindow(Handle);
            Invalidate();
            if (!searchBox.IsHandleCreated)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (!IsDisposed && !searchBox.IsHandleCreated)
                    {
                        IntPtr unused = searchBox.Handle;
                    }
                });
            }
        }

        public void SetInvocationShortcut(string displayText)
        {
            invocationShortcut = string.IsNullOrWhiteSpace(displayText)
                ? "Not set"
                : displayText;
            Invalidate();
        }

        public void CloseForShortcutSetup()
        {
            if (Visible)
            {
                HideSwitcher();
            }
        }

        public void SetConfirmationVisible(bool visible)
        {
            confirmationVisible = visible;
            NotifyNavigationModeChanged();
            if (!visible && Visible)
            {
                Activate();
                RestoreInputFocus();
            }
        }

        public void SetActionStatus(string message)
        {
            actionStatus = message;
            UpdateAccessibleDescription();
            AccessibilityNotifyClients(AccessibleEvents.DescriptionChange, -1);
            Invalidate();
        }

        // Creates the window and draws it once off screen while hidden, so the first open
        // does not pay for window creation and first-draw setup. Showing the window the
        // first time took about 90 ms of a 150 ms first open (step timing).
        public void PrepareForFirstShow(AppWindowCollection sample)
        {
            if (Visible || windows != null)
            {
                sample.Dispose();
                return;
            }

            try
            {
                IntPtr unused = Handle;
                unused = searchBox.Handle;
                windows = sample;
                activeTab = OpenTab;
                RebuildTabs();
                selectedIndex = VisibleWindows.Count > 0 ? 0 : -1;
                ConfigureBounds();
                using (var bitmap = new Bitmap(Math.Max(1, Width), Math.Max(1, Height)))
                {
                    DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                }
            }
            catch (Exception exception)
                when (exception is ArgumentException
                    || exception is ExternalException
                    || exception is InvalidOperationException)
            {
                DiagnosticLog.Write("First-show preparation skipped: " + exception.Message);
            }
            finally
            {
                DisposeWindows();
            }
        }

        private void HideSwitcher()
        {
            Hide();
            DisposeWindows();
        }

        protected override void Dispose(bool disposing)
        {
            // Destroy child controls before releasing fonts they can still use while closing.
            base.Dispose(disposing);
            if (disposing)
            {
                DisposeWindows();
                headerFont.Dispose();
                subtitleFont.Dispose();
                shortcutFont.Dispose();
                itemTitleFont.Dispose();
                detailFont.Dispose();
                badgeFont.Dispose();
                searchFont?.Dispose();
                itemMenu.Dispose();
                DisposeBitmaps(panelBackgrounds.Values);
                DisposeBitmaps(pathBitmaps.Values);
            }
        }

        private void DisposeWindows()
        {
            foreach (Bitmap bitmap in iconBitmaps.Values)
            {
                bitmap.Dispose();
            }

            iconBitmaps.Clear();
            foreach (TabView tab in tabs)
            {
                tab.Windows.Clear();
                tab.FilteredWindows.Clear();
                tab.SelectedWindow = null;
                tab.FirstVisibleIndex = 0;
            }

            selectedIndex = -1;
            firstVisibleIndex = 0;
            if (windows != null)
            {
                windows.Dispose();
                windows = null;
            }
        }

        internal static float ReadWindowsTextScaleFactor()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Accessibility"))
                {
                    return NormalizeTextScaleFactor(key?.GetValue("TextScaleFactor"));
                }
            }
            catch (Exception)
            {
                return 1f;
            }
        }

        internal static float NormalizeTextScaleFactor(object rawValue)
        {
            if (rawValue is int percent && percent >= 100 && percent <= 225)
            {
                return percent / 100f;
            }

            if (rawValue is long longPercent && longPercent >= 100 && longPercent <= 225)
            {
                return longPercent / 100f;
            }

            return 1f;
        }

        internal static float ScaleFontSize(float basePixels, float textScaleFactor)
        {
            float clamped = Math.Max(1f, Math.Min(1.5f, textScaleFactor));
            return basePixels * clamped;
        }

        private static Font CreateOverlayFont(float basePixels, FontStyle style)
        {
            float size = ScaleFontSize(basePixels, ReadWindowsTextScaleFactor());
            return new Font("Segoe UI", size, style, GraphicsUnit.Pixel);
        }

        internal static string PerfMs(long start, long end)
        {
            return ((end - start) * 1000d / System.Diagnostics.Stopwatch.Frequency)
                .ToString("F2", CultureInfo.InvariantCulture);
        }
    }
}
