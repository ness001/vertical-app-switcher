using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using VerticalAppSwitcher;

internal static class Program
{
    private static void CheckLocalization(string root)
    {
        var store = new ShortcutSettingsStore(Path.Combine(root, "language.json"));
        ShortcutSettingsData defaults = store.Load();
        Assert(defaults.Language == L10n.SystemLanguage, "Missing preference must follow the OS");
        Assert(!store.SaveLanguage(defaults, L10n.SystemLanguage), "Selecting the current language changed the preference");
        Assert(!File.Exists(Path.Combine(root, "language.json")), "Selecting the current language wrote settings");
        Assert(store.SaveLanguage(defaults, L10n.SimplifiedChinese), "Saving a different language did not report the change");
        Assert(store.Load().Language == L10n.SimplifiedChinese, "Simplified Chinese preference did not persist");

        string blockedPath = Path.Combine(root, "blocked-language");
        File.WriteAllText(blockedPath, "Blocks directory creation");
        var blockedStore = new ShortcutSettingsStore(Path.Combine(blockedPath, "settings.json"));
        try
        {
            blockedStore.SaveLanguage(defaults, L10n.English);
            throw new InvalidOperationException("Saving into a blocked directory unexpectedly succeeded");
        }
        catch (IOException)
        {
            Assert(defaults.Language == L10n.SimplifiedChinese, "A failed save changed the active preference");
        }

        defaults.Language = "invalid";
        store.Save(defaults);
        Assert(store.Load().Language == L10n.SystemLanguage, "Unknown preference must follow the OS");

        Assert(L10n.ResolveCulture("system", CultureInfo.GetCultureInfo("zh-CN")).Name == "zh-Hans", "Simplified Chinese OS ignored");
        Assert(L10n.ResolveCulture("system", CultureInfo.GetCultureInfo("zh-TW")).Name == "en", "Traditional Chinese fell back to Simplified Chinese");
        Assert(L10n.ResolveCulture("system", CultureInfo.GetCultureInfo("fr-FR")).Name == "en", "Unsupported OS did not fall back to English");
        Assert(L10n.ResolveCulture("en", CultureInfo.GetCultureInfo("zh-CN")).Name == "en", "Explicit English lost to OS");
        Assert(L10n.ResolveCulture("zh-Hans", CultureInfo.GetCultureInfo("en-US")).Name == "zh-Hans", "Explicit Chinese lost to OS");
        Assert(L10n.Text("Open") == "Open", "Neutral English resource missing");
        try
        {
            L10n.Configure(L10n.SimplifiedChinese);
            Assert(L10n.Text("Open") == "打开", "Simplified Chinese satellite resource missing");
            Assert(L10n.Text("PressToOpen", "Alt + `") == "按 Alt + ` 打开切换器。", "Chinese shortcut formatting failed");
            Assert(ShortcutDefinition.Default.Id == "alt-backtick" && ShortcutDefinition.Default.DisplayText == "Alt + `",
                "Localization changed a shortcut identifier or key label");
        }
        finally { L10n.Configure(L10n.English); }
    }

    private static void CheckLiveMenuTypography()
    {
        using Font systemMenuFont = SystemFonts.MenuFont;
        Assert(MenuTypography.SelectChineseFamily(_ => true, "System") == "Noto Sans SC", "Noto did not take priority");
        Assert(MenuTypography.SelectChineseFamily(name => name != "Noto Sans SC", "System") == "Microsoft YaHei UI",
            "YaHei UI did not replace missing Noto");
        Assert(MenuTypography.SelectChineseFamily(name => name == "Microsoft YaHei", "System") == "Microsoft YaHei",
            "YaHei did not replace missing UI fonts");
        Assert(MenuTypography.SelectChineseFamily(_ => false, "System") == "System", "Missing CJK fonts did not fall back to the system");

        using var root = new ContextMenuStrip();
        ToolStripRenderer nativeRenderer = root.Renderer;
        var theme = new ToolStripMenuItem("主题");
        var language = new ToolStripMenuItem("语言");
        var system = new MenuPaintFixture("系统") { Checked = true };
        var chinese = new ToolStripMenuItem("简体中文");
        theme.DropDownItems.Add(system);
        language.DropDownItems.Add(chinese);
        root.Items.AddRange(new ToolStripItem[] { theme, language, new ToolStripSeparator() });
        using var typography = new MenuTypography(root);
        L10n.Configure(L10n.SimplifiedChinese);
        try
        {
            typography.Refresh(1f);
            var update = new MenuPaintFixture(L10n.Text("UpdateTo", "1.2.3"));
            root.Items.Insert(2, update);
            using var noto = new Font("Noto Sans SC", 9f, FontStyle.Regular);
            using var yaHei = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
            if (noto.Name == "Noto Sans SC") Assert(root.Font.Name == noto.Name, "Installed Noto was not selected");
            else if (yaHei.Name == "Microsoft YaHei UI") Assert(root.Font.Name == yaHei.Name, "Installed YaHei UI was not selected");
            Assert(root.Renderer != nativeRenderer, "The Chinese menu still uses stock text painting");
            var menus = new[] { root, (ToolStripDropDownMenu)theme.DropDown, (ToolStripDropDownMenu)language.DropDown };
            foreach (ToolStripDropDownMenu menu in menus)
            {
                Assert(menu.Font.Equals(root.Font) && menu.Font.Style == FontStyle.Regular, "Menu font weight or metrics differ by level");
                Assert(menu.ShowCheckMargin && !menu.ShowImageMargin, "Menu lacks the shared checkmark gutter");
                Assert(menu.Renderer == root.Renderer, "Submenu did not inherit Chinese text painting");
                foreach (ToolStripMenuItem item in menu.Items.OfType<ToolStripMenuItem>())
                    Assert(item.Font.Equals(root.Font), "Menu item did not inherit common font: " + item.Text);
            }
            Assert(update.Text == "更新到 1.2.3" && system.Checked, "Mixed-script text or the native check state changed");
            CheckMenuPixels(root, update, nativeRenderer);
            float originalSize = root.Font.Size;
            typography.Refresh(1.5f);
            Assert(root.Font.Size > originalSize && chinese.Font.Equals(root.Font), "Monitor scale did not propagate to the submenu");
            CheckMenuPixels(root, update, nativeRenderer);
            CheckMenuPixels(menus[1], system, nativeRenderer);
            L10n.Configure(L10n.English);
            typography.Refresh(1f);
            Assert(root.Font.Name == systemMenuFont.Name && update.Font.Equals(root.Font) && system.Checked,
                "Returning to English did not restore the system menu font and keep checks");
            Assert(menus.All(menu => menu.Renderer == nativeRenderer), "Returning to English did not restore all stock renderers");
            L10n.Configure(L10n.SimplifiedChinese);
            typography.Refresh(1f);
            Assert(menus.All(menu => menu.Renderer == root.Renderer && menu.Renderer != nativeRenderer),
                "Switching back to Chinese did not restore custom text painting");
        }
        finally { L10n.Configure(L10n.English); }
    }

    private static void CheckMenuPixels(ToolStripDropDownMenu menu, MenuPaintFixture item, ToolStripRenderer nativeRenderer)
    {
        menu.PerformLayout();
        ToolStripRenderer customRenderer = menu.Renderer;
        using var bitmap = new Bitmap(item.Width, item.Height);
        using Graphics graphics = Graphics.FromImage(bitmap);
        Rectangle textBounds = Rectangle.Empty;
        void CaptureTextBounds(object sender, ToolStripItemTextRenderEventArgs args)
        {
            if (args.Text == item.Text) textBounds = args.TextRectangle;
        }
        customRenderer.RenderItemText += CaptureTextBounds;
        try { item.PaintOffscreen(graphics); }
        finally { customRenderer.RenderItemText -= CaptureTextBounds; }
        Assert(textBounds.Left > 0 && textBounds.Right < item.Width && textBounds.Height <= item.Height,
            $"WinForms did not reserve the menu gutters: {textBounds} in {item.Size}");

        using var baseline = new Bitmap(bitmap.Width, bitmap.Height);
        using Graphics baselineGraphics = Graphics.FromImage(baseline);
        // Auto-generated submenus use the root renderer even if their own Renderer is set.
        ToolStrip rendererOwner = menu is ContextMenuStrip ? menu : menu.OwnerItem.Owner;
        rendererOwner.Renderer = nativeRenderer;
        try { item.PaintOffscreen(baselineGraphics); }
        finally { rendererOwner.Renderer = customRenderer; }
        int changedPixels = 0;
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y) == baseline.GetPixel(x, y)) continue;
                Assert(textBounds.Contains(x, y), "Custom paint changed pixels outside the text column");
                changedPixels++;
            }
        }
        if (!SystemInformation.HighContrast)
            Assert(changedPixels > textBounds.Height, $"Chinese paint did not meaningfully differ from stock GDI: {changedPixels}px");
        else
            Assert(changedPixels == 0, "High contrast did not retain the native text painter");
    }

    private sealed class MenuPaintFixture(string text) : ToolStripMenuItem(text)
    {
        internal void PaintOffscreen(Graphics graphics) => OnPaint(new PaintEventArgs(graphics, new Rectangle(Point.Empty, Size)));
    }

    private static void CheckLiveOverlayLocalization()
    {
        using var overlay = new SwitcherOverlay();
        // Unlike ShowWindows, this prepares a handle and draws without taking user focus.
        overlay.PrepareForFirstShow(new AppWindowCollection(new List<AppWindow>()));
        using var desktop = new UpdateForm("1.2.3", null);
        var updateStatus = new LocalizedText("VersionReady", "2.0.0");
        desktop.SetStatus(updateStatus.Text, true);
        var search = overlay.Controls.OfType<TextBox>().Single();
        search.Text = "beta";
        search.Select(1, 2);
        try
        {
            L10n.Configure(L10n.SimplifiedChinese);
            overlay.RefreshLanguage();
            desktop.RefreshLanguage();
            desktop.SetStatus(updateStatus.Text, true);
            Assert(search.PlaceholderText == "标题或进程名称" && search.AccessibleName == L10n.Text("SearchCurrentTab"),
                "Persistent overlay search metadata was not localized");
            Assert(search.Text == "beta" && search.SelectionStart == 1 && search.SelectionLength == 2,
                "Language refresh reset the overlay query or caret selection");
            Assert(overlay.AccessibilityObject.GetChild(2).Name.StartsWith(L10n.Text("Recent"), StringComparison.Ordinal),
                "Persistent overlay tab metadata was not localized");
            Assert(desktop.Text == "Vertical App Switcher 更新" && desktop.AccessibleName == desktop.Text,
                "Open update form lost its localized title or accessible name");
            Assert(desktop.AcceptButton is Button install && install.Enabled && install.Text == L10n.Text("Update"),
                "Relabeling changed install readiness");
            Assert(updateStatus.Text.Contains("版本 2.0.0 已准备就绪", StringComparison.Ordinal),
                "Pending version label dropped the version or stayed in English");

            L10n.Configure(L10n.English);
            overlay.RefreshLanguage();
            Assert(overlay.AccessibilityObject.GetChild(2).Name.StartsWith("Recent", StringComparison.Ordinal),
                "Persistent overlay tab did not return to English");
        }
        finally
        {
            L10n.Configure(L10n.English);
        }
    }

    private static void CheckNumberShortcutLabels()
    {
        using var overlay = new SwitcherOverlay();
        const System.Reflection.BindingFlags InstancePrivate =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var entries = new List<AppWindow>
        {
            new(new IntPtr(101), 101, "Alpha Editor", "alpha", null, null, null, false),
            new(new IntPtr(102), 102, "Beta Terminal", "beta", null, null, null, false)
        };
        // Populate the real rows without ShowWindows taking foreground focus.
        typeof(SwitcherOverlay).GetField("windows", InstancePrivate)
            .SetValue(overlay, new AppWindowCollection(entries));
        typeof(SwitcherOverlay).GetMethod("RebuildTabs", InstancePrivate).Invoke(overlay, null);
        var root = overlay.AccessibilityObject;
        int first = overlay.GetRowAccessibleChildIndex(0);
        Assert(root.GetChild(first).KeyboardShortcut == "1" && root.GetChild(first + 1).KeyboardShortcut == "2",
            "Browsing did not expose plain numbered shortcuts");

        TextBox search = overlay.Controls.OfType<TextBox>().Single();
        typeof(SwitcherOverlay).GetMethod("OnSearchEntered", InstancePrivate).Invoke(overlay, new object[] { search, EventArgs.Empty });
        search.Text = "beta";
        Assert(root.GetChild(first)?.Name == "Beta Terminal" && root.GetChild(first)?.KeyboardShortcut == "Ctrl+1"
            && root.GetChild(first + 1) == null, "Search did not renumber the filtered results with Ctrl shortcuts");

        overlay.SetInputMode(true); // Returning to list focus preserves the search query.
        Assert(search.Text == "beta" && root.GetChild(first)?.KeyboardShortcut == "1",
            "Returning to list focus did not restore plain shortcuts for filtered results");
    }

    private static void CheckExplorerRowPaths()
    {
        using var overlay = new SwitcherOverlay();
        const System.Reflection.BindingFlags InstancePrivate =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        const string openPath = @"C:\Work\OpenFolder";
        const string pinnedPath = @"C:\Work\PinnedFolder";
        const string recentPath = @"C:\Work\RecentFolder";
        const string desktopPath = @"C:\Work\DesktopFolder";
        const string trayPath = @"C:\Work\TrayFolder";
        var entries = new List<AppWindow>
        {
            new(new IntPtr(101), 101, "OpenFolder", "explorer", null, openPath, null, false),
            new(IntPtr.Zero, 0, "PinnedFolder", "explorer", null, pinnedPath, null, false) { IsPinned = true },
            new(IntPtr.Zero, 0, "RecentFolder", "explorer", null, recentPath, null, false) { IsRecent = true },
            new(new IntPtr(102), 102, "DesktopFolder", "explorer", null, desktopPath, null, false) { IsOnAnotherDesktop = true },
            new(IntPtr.Zero, 0, "TrayFolder", "explorer", null, trayPath, null, false) { IsTray = true },
            new(new IntPtr(103), 103, "Home", "explorer", null, null, null, false),
            new(new IntPtr(104), 104, "Editor", "editor", null, @"C:\Work\Editor.exe", null, false)
        };
        Type overlayType = typeof(SwitcherOverlay);
        overlayType.GetField("windows", InstancePrivate).SetValue(overlay, new AppWindowCollection(entries));
        overlayType.GetMethod("RebuildTabs", InstancePrivate).Invoke(overlay, null);
        var root = overlay.AccessibilityObject;
        int first = overlay.GetRowAccessibleChildIndex(0);
        string ReadSubtitle(string name) => Enumerable.Range(first, root.GetChildCount() - first)
            .Select(root.GetChild).FirstOrDefault(row => row?.Name == name)?.Description;

        Assert(ReadSubtitle("OpenFolder") == openPath, "Open Explorer row did not show its folder path");
        Assert(ReadSubtitle("DesktopFolder")?.Contains(desktopPath, StringComparison.Ordinal) == true,
            "Cross-desktop Explorer row in Open tab did not show its folder path");
        Assert(ReadSubtitle("Home") == "explorer", "An unresolved Explorer folder did not keep its fallback");
        Assert(ReadSubtitle("Editor") == "editor", "An unrelated open app displayed its launch target");
        var selectTab = overlayType.GetMethod("SelectTab", InstancePrivate);
        foreach (var (index, name, path) in new[]
        {
            (1, "RecentFolder", recentPath),
            (2, "TrayFolder", trayPath)
        })
        {
            selectTab.Invoke(overlay, new object[] { index });
            Assert(ReadSubtitle(name)?.Contains(path, StringComparison.Ordinal) == true,
                $"Explorer row in tab {index} did not show its folder path");
        }
    }

    [STAThread]
    private static int Main(string[] arguments)
    {
        L10n.Configure(L10n.English); // Existing assertions verify English detail independently of the host UI language.
        if (arguments.Length == 2 && arguments[0] == "--apply-update")
            return UpdateInstaller.Run(arguments[1]);
        if (arguments.Length == 2 && arguments[0] == "--update-ready")
        {
            using EventWaitHandle ready = EventWaitHandle.OpenExisting(UpdateInstaller.ReadyPrefix + arguments[1]);
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "fixture-ready.txt"), "Replacement app started");
            ready.Set();
            Thread.Sleep(500);
            return 0;
        }
        if (arguments.Length == 1 && arguments[0] == "--installer-fixture")
            return RunInstallerFixture();
        if (arguments.Length == 2 && arguments[0] == "--tray-quit-fixture")
            return RunTrayQuitFixture(arguments[1]);
        if (arguments.Length == 1 && arguments[0] == "--number-shortcuts")
        {
            CheckNumberShortcutLabels();
            Console.WriteLine("PASS numbered row shortcuts follow search focus and filtering");
            return 0;
        }

        if (arguments.Length == 1 && arguments[0] == "--explorer-row-paths")
        {
            CheckExplorerRowPaths();
            Console.WriteLine("PASS Explorer row subtitles show folder paths across tabs");
            return 0;
        }

        string root = Path.Combine(Path.GetTempPath(), "vertical-update-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        int passed = 0;
        void Check(string name, Action test)
        {
            test();
            passed++;
            Console.WriteLine("PASS " + name);
        }

        try
        {
            Check("language selection, persistence, and resources", () => CheckLocalization(root));
            Check("native tray menu typography across nested menus, locales, and scales", CheckLiveMenuTypography);
            Check("in-place overlay and update dialog localization", CheckLiveOverlayLocalization);
            if (arguments.Length == 1 && arguments[0] == "--localization") return 0;

            Check("numbered row shortcuts follow search focus and filtering", CheckNumberShortcutLabels);
            Check("Explorer row subtitles show folder paths across tabs", CheckExplorerRowPaths);
            Check("default and saved shortcuts", () =>
            {
                ShortcutDefinition current = ShortcutDefinition.Default;
                Assert(current.Id == "alt-backtick" && current.DisplayText == "Alt + `", "Wrong default shortcut");
                Assert(!current.RegisterShiftedAlias, "Default must not register the shifted shortcut");
                ShortcutDefinition ctrlBacktick = ShortcutDefinition.Find("ctrl-backtick");
                Assert(ctrlBacktick != null && ctrlBacktick.DisplayText == "Ctrl + `", "Saved Ctrl + ` shortcut changed");
                ShortcutDefinition existing = ShortcutDefinition.Find("win-backtick");
                Assert(existing != null && existing.DisplayText == "Win + `" && existing.RegisterShiftedAlias, "Saved Windows shortcut changed");
                ShortcutDefinition custom = ShortcutDefinition.Find("custom-2-C0");
                Assert(custom != null && custom.DisplayText == "Ctrl + `", "Saved custom shortcut changed");
                Assert(ShortcutDefinition.Find("unknown-shortcut") == null, "Unknown shortcut accepted");
            });
            Check("shortcut settings store roundtrip and validation", () =>
            {
                string settingsPath = Path.Combine(root, "settings.json");
                var store = new ShortcutSettingsStore(settingsPath);
                ShortcutSettingsData initial = store.Load();
                Assert(initial.ShortcutId == ShortcutDefinition.Default.Id && !initial.SetupCompleted, "Missing settings defaults wrong");
                Assert(initial.Theme == "dark", "Missing settings theme should default to dark");

                store.Save(new ShortcutSettingsData { ShortcutId = "win-backtick", SetupCompleted = true, Theme = "light" });
                ShortcutSettingsData reloaded = store.Load();
                Assert(reloaded.ShortcutId == "win-backtick" && reloaded.SetupCompleted, "Saved settings not restored");
                Assert(reloaded.Theme == "light", "Saved light theme not restored");

                store.Save(new ShortcutSettingsData { ShortcutId = "win-backtick", SetupCompleted = true, Theme = "system" });
                Assert(store.Load().Theme == "system", "Saved system theme not restored");

                store.Save(new ShortcutSettingsData { ShortcutId = "win-backtick", SetupCompleted = true, Theme = null });
                Assert(store.Load().Theme == "dark", "Null theme should normalize to dark");

                Throws<InvalidOperationException>(() => store.Save(new ShortcutSettingsData { ShortcutId = "invalid-id", SetupCompleted = true }));
                File.WriteAllText(settingsPath, "{ invalid json");
                ShortcutSettingsData recovered = store.Load();
                Assert(recovered.ShortcutId == ShortcutDefinition.Default.Id && !recovered.SetupCompleted,
                    "Corrupt settings did not recover to defaults");
                Assert(File.Exists(settingsPath + ".corrupt"), "Corrupt settings file was not preserved");
            });
            Check("app state store pin, recent cap, compose, and corrupt recovery", () =>
            {
                string statePath = Path.Combine(root, "state.json");
                var store = new AppStateStore(statePath);
                string exeA = Path.Combine(root, "app-a.exe");
                string exeB = Path.Combine(root, "app-b.exe");
                File.WriteAllText(exeA, string.Empty);
                File.WriteAllText(exeB, string.Empty);

                using var winA = new AppWindow(IntPtr.Zero, 10, "App A", "app-a", exeA, exeA, null, false);
                using var winB = new AppWindow(IntPtr.Zero, 20, "App B", "app-b", exeB, exeB, null, false);
                Assert(store.TogglePin(winA), "First TogglePin should pin");
                Assert(!store.TogglePin(winA), "Second TogglePin should unpin");
                Assert(store.TogglePin(winA), "Third TogglePin should re-pin");

                var closed = new List<WindowSnapshot>();
                for (int i = 0; i < 15; i++)
                {
                    string recentExe = Path.Combine(root, "recent-" + i + ".exe");
                    File.WriteAllText(recentExe, string.Empty);
                    closed.Add(new WindowSnapshot(IntPtr.Zero, (uint)(100 + i), "Recent " + i, "recent-" + i, recentExe, recentExe, null, false, false, false, null));
                }

                IList<WindowSnapshot> accepted = store.AddRecentlyClosed(closed);
                Assert(accepted.Count == 15, "Expected all valid snapshots to be accepted");

                var reopenedStore = new AppStateStore(statePath);
                using AppWindowCollection composed = reopenedStore.Compose(new AppWindowCollection(new List<AppWindow>
                {
                    new AppWindow(new IntPtr(1), 20, "App B", "app-b", exeB, exeB, null, false)
                }));
                Assert(composed.Count == 14, "Expected 1 active + 12 recent cap + 1 pinned offline app");
                Assert(composed.Any(item => item.IdentityKey == winA.IdentityKey && item.IsPinned && !item.IsRecent),
                    "Pinned offline app missing from composed collection");
                Assert(composed.Count(item => item.IsRecent) == 12, "Recent apps cap of 12 not enforced");

                File.WriteAllText(statePath, "{ corrupt state");
                var corruptStore = new AppStateStore(statePath);
                Assert(File.Exists(statePath + ".corrupt"), "Corrupt state.json was not preserved as .corrupt");
                using AppWindowCollection emptyComposed = corruptStore.Compose(new AppWindowCollection(new List<AppWindow>()));
                Assert(emptyComposed.Count == 0, "Corrupt state did not fall back to empty defaults");
            });
            Check("tray app quit helpers and safety guards", () =>
            {
                string shutdownArgs;
                Assert(AppWindow.TryGetKnownShutdownArguments(@"C:\Users\Test\AppData\Local\Microsoft\OneDrive\OneDrive.exe", out shutdownArgs)
                    && shutdownArgs == "/shutdown",
                    "OneDrive.exe should map to /shutdown");
                Assert(AppWindow.TryGetKnownShutdownArguments(@"C:\Apps\onedrive.EXE", out shutdownArgs)
                    && shutdownArgs == "/shutdown",
                    "OneDrive.exe match should be case-insensitive");
                Assert(!AppWindow.TryGetKnownShutdownArguments(@"C:\Apps\notepad.exe", out shutdownArgs),
                    "Unrelated executable should not have known shutdown arguments");
                Assert(!AppWindow.TryGetKnownShutdownArguments(null, out shutdownArgs),
                    "Null executable path should not have known shutdown arguments");

                Assert(AppWindow.IsIgnoredCloseWindowClass("IME"), "IME class should be ignored");
                Assert(AppWindow.IsIgnoredCloseWindowClass("MSCTFIME UI"), "MSCTFIME UI class should be ignored");
                Assert(AppWindow.IsIgnoredCloseWindowClass("GDI+ Hook Window Class"), "GDI+ Hook Window Class should be ignored");
                Assert(AppWindow.IsIgnoredCloseWindowClass("tooltips_class32"), "tooltips_class32 class should be ignored");
                Assert(!AppWindow.IsIgnoredCloseWindowClass("Chrome_WidgetWin_1"), "Normal app window class should not be ignored");
                Assert(!AppWindow.IsIgnoredCloseWindowClass("WindowsForms10.Window.8.app.0"), "WinForms window class should not be ignored");

                Assert(AppWindow.PathsMatch(@"C:\Apps\Flow\Wispr Flow.exe", @"c:\apps\flow\wispr flow.exe"),
                    "PathsMatch should compare paths case-insensitively");
                Assert(AppWindow.PathsMatch(@"C:\Apps\Flow\..\Flow\Wispr Flow.exe", "\"C:\\Apps\\Flow\\Wispr Flow.exe\""),
                    "PathsMatch should normalize relative segments and quotes");
                Assert(!AppWindow.PathsMatch(@"C:\Apps\Flow\Wispr Flow.exe", @"C:\Apps\Other\Wispr Flow.exe"),
                    "PathsMatch should reject different directories");
                Assert(!AppWindow.PathsMatch(null, @"C:\Apps\Flow\Wispr Flow.exe"),
                    "PathsMatch should reject null paths");
                Assert(!AppWindow.PathsMatch(@"C:\Apps\Flow\Wispr Flow.exe", "   "),
                    "PathsMatch should reject whitespace paths");

                string error;
                using var closedWindow = new AppWindow(IntPtr.Zero, 0, "Closed App", "closed", null, null, null, false);
                Assert(!closedWindow.RequestQuit(out error) && error.Contains("not currently open", StringComparison.Ordinal),
                    "Closed AppWindow should be rejected by RequestQuit");
                Assert(!closedWindow.RequestClose(out error) && error.Contains("not currently open", StringComparison.Ordinal),
                    "Closed AppWindow should be rejected by RequestClose");

                using var selfWindow = new AppWindow(IntPtr.Zero, (uint)Environment.ProcessId, "Self Tray", "self", null, null, null, false)
                {
                    IsTray = true
                };
                selfWindow.CaptureProcessIdentity();
                Assert(!selfWindow.RequestQuit(out error) && error.Contains("unavailable", StringComparison.Ordinal),
                    "Current process should be rejected by RequestQuit");

                using var unverifiedWindow = new AppWindow(IntPtr.Zero, (uint)Environment.ProcessId, "Unverified", "self", null, null, null, false)
                {
                    IsTray = true
                };
                Assert(!unverifiedWindow.RequestQuit(out error),
                    "Unverified process should be rejected by RequestQuit");
            });
            Check("tray app RequestQuit closes hidden top-level window process cleanly", () =>
            {
                string readyEventName = "Local\\VerticalAppSwitcherTrayQuitReady-" + Guid.NewGuid().ToString("N");
                using var readyEvent = new EventWaitHandle(false, EventResetMode.ManualReset, readyEventName);
                using var child = Process.Start(new ProcessStartInfo
                {
                    FileName = Environment.ProcessPath,
                    Arguments = "--tray-quit-fixture " + readyEventName,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                Assert(child != null, "Failed to start tray quit fixture process");
                try
                {
                    Assert(readyEvent.WaitOne(TimeSpan.FromSeconds(10)), "Tray quit fixture did not signal ready");
                    using var trayApp = new AppWindow(
                        IntPtr.Zero,
                        (uint)child.Id,
                        "Tray Fixture",
                        "UpdateChecksTests",
                        Environment.ProcessPath,
                        null,
                        null,
                        false)
                    {
                        IsTray = true
                    };
                    trayApp.CaptureProcessIdentity();
                    Assert(trayApp.IsOpen, "Tray fixture should report IsOpen=true");

                    string error;
                    Assert(trayApp.RequestClose(out error), "RequestClose on tray app should delegate to RequestQuit: " + error);
                    Assert(child.WaitForExit(5000), "Tray fixture process did not exit after WM_CLOSE");
                    Assert(child.ExitCode == 0, "Tray fixture exited with unexpected code: " + child.ExitCode);
                }
                finally
                {
                    if (!child.HasExited)
                    {
                        try { child.Kill(); } catch { }
                    }
                }
            });
            Check("switcher overlay accessibility tree exposes chip, tabs, and rows", () =>
            {
                using var overlay = new SwitcherOverlay();
                string exe = Path.Combine(root, "overlay-app.exe");
                File.WriteAllText(exe, string.Empty);
                var collection = new AppWindowCollection(new List<AppWindow>
                {
                    new AppWindow(new IntPtr(101), 101, "Alpha Editor", "alpha", exe, exe, null, false),
                    new AppWindow(new IntPtr(102), 102, "Beta Terminal", "beta", exe, exe, null, false)
                });
                overlay.ShowWindows(collection, false);
                try
                {
                    AccessibleObject rootAcc = overlay.AccessibilityObject;
                    Assert(rootAcc.Role == AccessibleRole.Dialog, "Overlay root accessible role should be Dialog");
                    Assert(rootAcc.GetChildCount() == 1 + 3 + 2, "Expected chip + 3 tabs + 2 visible rows");
                    AccessibleObject chip = rootAcc.GetChild(0);
                    Assert(chip != null && chip.Role == AccessibleRole.PushButton, "Child 0 should be shortcut chip button");
                    AccessibleObject openTab = rootAcc.GetChild(1);
                    Assert(openTab != null && openTab.Role == AccessibleRole.PageTab && openTab.Name.StartsWith("Open", StringComparison.Ordinal),
                        "Child 1 should be Open tab");
                    AccessibleObject firstRow = rootAcc.GetChild(overlay.GetRowAccessibleChildIndex(0));
                    Assert(firstRow != null && firstRow.Role == AccessibleRole.ListItem && firstRow.Name == "Alpha Editor",
                        "Row 0 accessible child index should map to Alpha Editor");
                    Assert(SwitcherOverlay.ObjIdClient == -4,
                        "ObjIdClient must be Win32 OBJID_CLIENT (-4)");
                    Assert(overlay.GetRowAccessibleChildIndex(0) == 4 && overlay.GetRowAccessibleChildId(0) == 5,
                        "Row 0 MSAA child ID must be 1-based (5), not 4 (last tab)");
                    AccessibleObject secondRow = rootAcc.GetChild(overlay.GetRowAccessibleChildIndex(1));
                    Assert(secondRow != null && secondRow.Role == AccessibleRole.ListItem && secondRow.Name == "Beta Terminal",
                        "Row 1 accessible child index should map to Beta Terminal");
                    Assert(overlay.GetRowAccessibleChildIndex(1) == 5 && overlay.GetRowAccessibleChildId(1) == 6,
                        "Row 1 MSAA child ID must be 1-based (6)");
                }
                finally
                {
                    overlay.Hide();
                }
            });
            Check("switcher overlay text scale factor normalization and font scaling", () =>
            {
                Assert(SwitcherOverlay.NormalizeTextScaleFactor(null) == 1f, "Missing TextScaleFactor should default to 1.0");
                Assert(SwitcherOverlay.NormalizeTextScaleFactor(100) == 1f, "100% should normalize to 1.0");
                Assert(Math.Abs(SwitcherOverlay.NormalizeTextScaleFactor(125) - 1.25f) < 0.001f, "125% should normalize to 1.25");
                Assert(SwitcherOverlay.NormalizeTextScaleFactor(50) == 1f, "Out-of-range low value should fall back to 1.0");
                Assert(SwitcherOverlay.NormalizeTextScaleFactor(999) == 1f, "Out-of-range high value should fall back to 1.0");
                Assert(SwitcherOverlay.NormalizeTextScaleFactor("bad") == 1f, "Non-integer value should fall back to 1.0");
                Assert(Math.Abs(SwitcherOverlay.ScaleFontSize(12f, 1.25f) - 15f) < 0.001f, "12px at 1.25x should scale to 15px");
                Assert(Math.Abs(SwitcherOverlay.ScaleFontSize(12f, 2.25f) - 18f) < 0.001f, "Font scaling should clamp at 1.5x");
                Assert(Math.Abs(SwitcherOverlay.ScaleFontSize(12f, 0.5f) - 12f) < 0.001f, "Font scaling should clamp at 1.0x");
            });
            Check("closed app tracker detects closed window snapshots and records recent apps", () =>
            {
                string statePath = Path.Combine(root, "tracker-state.json");
                var stateStore = new AppStateStore(statePath);
                string exeClosed = Path.Combine(root, "closed-app.exe");
                string exeOpen = Path.Combine(root, "open-app.exe");
                File.WriteAllText(exeClosed, string.Empty);
                File.WriteAllText(exeOpen, string.Empty);

                using var tracker = new ClosedAppTracker(stateStore);
                var closedEvents = new List<ClosedWindowUpdate>();
                tracker.WindowsClosed += updates => closedEvents.AddRange(updates);

                var snapA = new WindowSnapshot(new IntPtr(1001), 5001, "Closed Editor", "closed-app", exeClosed, exeClosed, null, false, false, false, null);
                var snapB = new WindowSnapshot(new IntPtr(1002), 5002, "Open Editor", "open-app", exeOpen, exeOpen, null, false, false, false, null);
                tracker.UpdateSnapshots(new List<WindowSnapshot> { snapA, snapB });
                Assert(closedEvents.Count == 0, "Initial snapshot should not emit closed events");

                tracker.UpdateSnapshots(new List<WindowSnapshot> { snapB });
                Assert(closedEvents.Count == 1 && closedEvents[0].ClosedWindow.Title == "Closed Editor",
                    "Missing window snapshot should emit a ClosedWindowUpdate");
                Assert(closedEvents[0].AddToRecent, "Closed relaunchable window should be added to Recent");

                using AppWindowCollection composed = stateStore.Compose(new AppWindowCollection(new List<AppWindow>()));
                Assert(composed.Any(w => w.IsRecent && w.Title == "Closed Editor"),
                    "Closed app should be persisted in AppStateStore Recent list");
            });
            Check("closed app tracker async poll handles scan errors and coalesces re-entrant polls", () =>
            {
                string statePath = Path.Combine(root, "tracker-poll-state.json");
                var stateStore = new AppStateStore(statePath);
                int callCount = 0;
                var reportedErrors = new List<string>();
                string exe = Path.Combine(root, "poll-app.exe");
                File.WriteAllText(exe, string.Empty);

                var snap = new WindowSnapshot(new IntPtr(2001), 6001, "Poll App", "poll-app", exe, exe, null, false, false, false, null);
                using var tracker = new ClosedAppTracker(stateStore, () =>
                {
                    callCount++;
                    if (callCount == 1)
                    {
                        return Task.FromException<IList<WindowSnapshot>>(new IOException("simulated disk failure"));
                    }
                    if (callCount == 2)
                    {
                        return Task.FromException<IList<WindowSnapshot>>(new InvalidOperationException("transient scan glitch"));
                    }
                    return Task.FromResult<IList<WindowSnapshot>>(new List<WindowSnapshot> { snap });
                });
                tracker.Error += message => reportedErrors.Add(message);

                // IOException should surface Error event without throwing out of RunPollAsync.
                tracker.RunPollAsync().GetAwaiter().GetResult();
                Assert(reportedErrors.Count == 1 && reportedErrors[0].Contains("simulated disk failure", StringComparison.Ordinal),
                    "IOException during poll should raise Error event without crashing");

                // Unexpected exception should be caught and logged without crashing or raising storage Error.
                tracker.RunPollAsync().GetAwaiter().GetResult();
                Assert(reportedErrors.Count == 1, "Transient scan exception should not raise storage Error event");

                // Subsequent poll should recover cleanly after prior failures.
                tracker.RunPollAsync().GetAwaiter().GetResult();
                Assert(callCount == 3, "Tracker should continue polling after recovered errors");
            });
            Check("update helper verification fails before readiness signal on checksum mismatch", () =>
            {
                string workspace = Path.Combine(root, "bad-checksum-workspace");
                Directory.CreateDirectory(workspace);
                string token = Guid.NewGuid().ToString("N");
                string packageName = "VerticalAppSwitcher-0.3.0-" + UpdateRelease.CurrentRuntime + ".zip";
                File.WriteAllText(Path.Combine(workspace, packageName), "corrupted-archive");
                File.WriteAllText(Path.Combine(workspace, "checksum.txt"),
                    new string('0', 64) + "  " + packageName + "\n");
                var plan = new UpdatePlan
                {
                    Target = @"C:\Apps\VerticalAppSwitcher.exe",
                    Version = "0.3.0",
                    Runtime = UpdateRelease.CurrentRuntime,
                    ReadyEvent = token
                };
                using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, UpdateInstaller.ReadyPrefix + token);
                Throws<InvalidDataException>(() =>
                {
                    UpdateInstaller.VerifyAndExtractForPlan(plan, workspace);
                    ready.Set();
                });
                Assert(!ready.WaitOne(0), "Readiness event must not be signaled when checksum verification fails");
            });
            Check("overlay theme palette switches for High Contrast", () =>
            {
                OverlayThemePalette dark = OverlayThemePalette.ForHighContrast(false);
                OverlayThemePalette highContrast = OverlayThemePalette.ForHighContrast(true);
                Assert(!dark.IsHighContrast && highContrast.IsHighContrast, "High Contrast flag mismatch");
                Assert(highContrast.FormBackground == System.Drawing.SystemColors.Window, "High Contrast background must use SystemColors.Window");
                Assert(highContrast.RowSelectedLeft == System.Drawing.SystemColors.Highlight, "High Contrast selection must use SystemColors.Highlight");
                Assert(highContrast.RowSelectedTitle == System.Drawing.SystemColors.HighlightText, "High Contrast selected text must use SystemColors.HighlightText");
                Assert(dark.FormBackground != highContrast.FormBackground || dark.RowTitle != highContrast.RowTitle, "Palettes should differ");
            });
            Check("overlay and HUD theme resolve Light and Dark modes", () =>
            {
                AppThemeMode previousMode = DarkHudTheme.Mode;
                try
                {
                    DarkHudTheme.Mode = AppThemeMode.Dark;
                    if (!SystemInformation.HighContrast)
                    {
                        Assert(DarkHudTheme.IsDark, "Dark mode should resolve IsDark=true");
                        Assert(ReferenceEquals(OverlayThemePalette.Current(), OverlayThemePalette.Dark), "Dark mode should return OverlayThemePalette.Dark");
                    }

                    DarkHudTheme.Mode = AppThemeMode.Light;
                    if (!SystemInformation.HighContrast)
                    {
                        Assert(!DarkHudTheme.IsDark, "Light mode should resolve IsDark=false");
                        Assert(ReferenceEquals(OverlayThemePalette.Current(), OverlayThemePalette.Light), "Light mode should return OverlayThemePalette.Light");
                    }

                    Assert(OverlayThemePalette.Light.FormBackground != OverlayThemePalette.Dark.FormBackground, "Light and Dark overlay backgrounds must differ");
                    Assert(OverlayThemePalette.Light.RowTitle != OverlayThemePalette.Dark.RowTitle, "Light and Dark row title colors must differ");
                }
                finally
                {
                    DarkHudTheme.Mode = previousMode;
                }
            });
            Check("update client delegates timeouts to request cancellation tokens", () =>
            {
                using var updateClient = new UpdateClient(new Handler(HttpStatusCode.OK));
                var clientField = typeof(UpdateClient).GetField("client", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert(clientField != null, "HttpClient field missing");
                var httpClient = (HttpClient)clientField.GetValue(updateClient);
                Assert(httpClient.Timeout == Timeout.InfiniteTimeSpan, "HttpClient.Timeout must be InfiniteTimeSpan so DownloadAsync 5-minute budget is not clipped");
                Assert(UpdateClient.IsTrustedUpdateHost(new Uri("https://api.github.com/repos/ness001/vertical-app-switcher/releases/latest")), "GitHub API host rejected");
                Assert(UpdateClient.IsTrustedUpdateHost(new Uri("https://objects.githubusercontent.com/release/asset.zip")), "GitHub asset host rejected");
                Assert(!UpdateClient.IsTrustedUpdateHost(new Uri("http://github.com/ness001/vertical-app-switcher")), "Non-HTTPS host accepted");
                Assert(!UpdateClient.IsTrustedUpdateHost(new Uri("https://example.com/evil.zip")), "Untrusted redirect host accepted");
            });
            Check("update plan validation accepts case-insensitive executable name", () =>
            {
                string workspace = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "VerticalAppSwitcher", "Updates", Guid.NewGuid().ToString("N"));
                var plan = new UpdatePlan
                {
                    Target = @"C:\Apps\verticalappswitcher.exe",
                    Version = "0.3.0",
                    Runtime = UpdateRelease.CurrentRuntime,
                    ReadyEvent = Guid.NewGuid().ToString("N")
                };
                UpdateInstaller.ValidatePlan(plan, workspace);
                plan.Target = @"C:\Apps\other.exe";
                Throws<InvalidDataException>(() => UpdateInstaller.ValidatePlan(plan, workspace));
            });
            Check("update installer prunes older backup directories", () =>
            {
                string installDir = Path.Combine(root, "prune-backups");
                Directory.CreateDirectory(installDir);
                string oldBackup = Path.Combine(installDir, ".update-backup-old");
                string keepBackup = Path.Combine(installDir, ".update-backup-current");
                string unrelated = Path.Combine(installDir, "user-folder");
                Directory.CreateDirectory(oldBackup);
                Directory.CreateDirectory(keepBackup);
                Directory.CreateDirectory(unrelated);

                UpdateInstaller.PruneOldBackups(installDir, keepBackup);
                Assert(!Directory.Exists(oldBackup), "Old backup directory was not pruned");
                Assert(Directory.Exists(keepBackup), "Current backup directory was wrongly pruned");
                Assert(Directory.Exists(unrelated), "Unrelated directory was wrongly pruned");
            });
            Check("diagnostic log rotates when size limit is reached", () =>
            {
                string logPath = Path.Combine(root, "switcher.log");
                DiagnosticLog.WriteToPath(logPath, new string('a', 128), 64);
                DiagnosticLog.WriteToPath(logPath, "second entry", 64);
                Assert(File.Exists(logPath + ".1"), "Oversized log was not rotated");
                Assert(File.ReadAllText(logPath).Contains("second entry"), "New entry missing after rotation");
            });
            Check("stable release and architecture selection", () =>
            {
                UpdateRelease release = UpdateRelease.Parse(ReleaseJson("0.3.0"), "0.2.0", "win-arm64");
                Assert(release.PackageName.EndsWith("win-arm64.zip"), "Wrong architecture");
                Assert(UpdateRelease.Parse(ReleaseJson("0.2.0"), "0.2.0", "win-x64") == null, "Same version offered");
                Assert(UpdateRelease.Parse(ReleaseJson("0.1.0"), "0.2.0", "win-x64") == null, "Downgrade offered");
                Assert(UpdateRelease.Parse(ReleaseJson("0.2.0"), "0.2.0-rc.1", "win-x64") != null, "Stable upgrade missing");
                Assert(UpdateRelease.Parse(ReleaseJson("0.3.0", true), "0.2.0", "win-x64") == null, "Prerelease offered");
                Assert(UpdateRelease.Parse(ReleaseJson("0.3.0").Replace("\"draft\":false", "\"draft\":true"), "0.2.0", "win-x64") == null, "Draft offered");
            });
            Check("untrusted assets and malformed versions rejected", () =>
            {
                Throws(() => UpdateRelease.Parse(ReleaseJson("0.3.0").Replace("https://github.com/", "https://example.com/"), "0.2.0", "win-x64"));
                foreach (string version in new[] { "01.2.3", "1.2", "1.2.3.4", "1.2.3-rc.1", "65535.0.0", "../1.2.3" })
                    Throws(() => UpdateRelease.ParseVersion(version));
            });
            Check("checksum acceptance and tamper rejection", () =>
            {
                string file = Path.Combine(root, "test.zip");
                File.WriteAllText(file, "fixture");
                string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
                UpdatePackage.VerifyChecksum(file, hash + "  test.zip\n", "test.zip");
                Throws(() => UpdatePackage.VerifyChecksum(file, hash + "  other.zip", "test.zip"));
                File.AppendAllText(file, "tampered");
                Throws(() => UpdatePackage.VerifyChecksum(file, hash + "  test.zip", "test.zip"));
            });
            Check("ZIP traversal extra files and duplicate files rejected", () =>
            {
                foreach (string[] names in new[]
                {
                    new[] { "../outside.exe" },
                    new[] { "VerticalAppSwitcher-0.3.0-win-x64/../outside.exe" },
                    new[] { "VerticalAppSwitcher-0.3.0-win-x64/extra.dll" },
                    new[] { "VerticalAppSwitcher-0.3.0-win-x64/LICENSE", "VerticalAppSwitcher-0.3.0-win-x64/LICENSE" }
                })
                {
                    string zipPath = Path.Combine(root, Guid.NewGuid() + ".zip");
                    using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                        foreach (string name in names)
                            using (var writer = new StreamWriter(zip.CreateEntry(name).Open())) writer.Write("fixture");
                    Throws(() => UpdatePackage.Extract(zipPath, Path.Combine(root, Guid.NewGuid().ToString()), "0.3.0", "win-x64"));
                }
            });
            Check("update gate prevents another normal startup", () =>
            {
                Assert(!UpdateInstaller.IsUpdateInProgress(), "Unexpected existing update");
                using (var gate = new Mutex(false, UpdateInstaller.GateName))
                    Assert(UpdateInstaller.IsUpdateInProgress(), "Active update not detected");
                Assert(!UpdateInstaller.IsUpdateInProgress(), "Update gate retained");
            });
            Check("runtime requirements checked", () =>
            {
                Assert(UpdatePackage.IsDesktopRuntimeInstalled(new Version(10, 0, 0), UpdateRelease.CurrentRuntime), "Current runtime missing");
                Assert(!UpdatePackage.IsDesktopRuntimeInstalled(new Version(99, 0, 0), UpdateRelease.CurrentRuntime), "Unknown runtime accepted");
            });
            Check("self-contained manifest does not require installed runtime", () =>
            {
                string directory = Path.Combine(root, "manifest");
                Directory.CreateDirectory(directory);
                string manifest = Path.Combine(directory, "update.json");
                File.WriteAllText(manifest, JsonSerializer.Serialize(new
                {
                    schemaVersion = 1,
                    version = "0.3.0",
                    runtime = UpdateRelease.CurrentRuntime,
                    desktopRuntime = "99.0.0",
                    selfContained = true
                }));
                UpdatePackage.ValidateManifest(directory, "0.3.0", UpdateRelease.CurrentRuntime);
                File.WriteAllText(manifest, JsonSerializer.Serialize(new
                {
                    schemaVersion = 1,
                    version = "0.3.0",
                    runtime = UpdateRelease.CurrentRuntime,
                    desktopRuntime = "99.0.0"
                }));
                Throws(() => UpdatePackage.ValidateManifest(directory, "0.3.0", UpdateRelease.CurrentRuntime));
            });
            Check("replacement preserves unrelated files and creates backup", () =>
            {
                (string package, string target) = Fixture(root);
                string backup = UpdateInstaller.Install(package, target, _ => true);
                Assert(File.ReadAllText(target) == "new VerticalAppSwitcher.exe", "Not updated");
                Assert(File.ReadAllText(Path.Combine(backup, "VerticalAppSwitcher.exe")) == "old VerticalAppSwitcher.exe", "No backup");
                Assert(File.ReadAllText(Path.Combine(Path.GetDirectoryName(target), "state.json")) == "keep", "Profile altered");
            });
            Check("restart failure restores old files", () =>
            {
                (string package, string target) = Fixture(root);
                int attempts = 0;
                Throws(() => UpdateInstaller.Install(package, target, _ => ++attempts > 1));
                Assert(attempts == 2, "Old version not restarted");
                Assert(File.ReadAllText(target) == "old VerticalAppSwitcher.exe", "Rollback failed");
                Assert(!File.Exists(Path.Combine(Path.GetDirectoryName(target), "update.json")), "New file not removed");
            });
            Check("partial file failure restores changed files", () =>
            {
                (string package, string target) = Fixture(root);
                File.Delete(Path.Combine(package, "NOTICE"));
                Throws(() => UpdateInstaller.Install(package, target, _ => true));
                Assert(File.ReadAllText(target) == "old VerticalAppSwitcher.exe", "Partial rollback failed");
            });
            Check("HTTP failures and cancellation are safe", () =>
            {
                using var missing = new UpdateClient(new Handler(HttpStatusCode.NotFound));
                Throws(() => missing.CheckAsync(CancellationToken.None).GetAwaiter().GetResult());
                using var failed = new UpdateClient(new Handler(HttpStatusCode.Forbidden));
                Throws(() => failed.CheckAsync(CancellationToken.None).GetAwaiter().GetResult());
                using var canceled = new CancellationTokenSource();
                canceled.Cancel();
                Throws(() => missing.CheckAsync(canceled.Token).GetAwaiter().GetResult());
            });
            Check("postpone preferences and native controls", () =>
            {
                var settings = new UpdatePreferences { AutomaticChecks = false, PostponedUntil = DateTimeOffset.UtcNow.AddDays(1) };
                UpdatePreferences restored = JsonSerializer.Deserialize<UpdatePreferences>(JsonSerializer.Serialize(settings));
                Assert(!restored.AutomaticChecks && restored.PostponedUntil > DateTimeOffset.UtcNow, "Preferences lost");
                Application.EnableVisualStyles();
                using var form = new UpdateForm("0.2.0", System.Drawing.SystemIcons.Application);
                form.Show();
                Application.DoEvents();
                Button install = Descendants(form).OfType<Button>().Single(button => button.Text == "Update");
                Button later = Descendants(form).OfType<Button>().Single(button => button.Text == "Remind me tomorrow");
                Assert(!install.Enabled, "Install active before verification");
                bool postponed = false;
                form.PostponeRequested += () => postponed = true;
                form.SetStatus("Version 0.3.0 is ready.", true);
                Assert(install.Enabled, "Verified package cannot be installed");
                later.PerformClick();
                Application.DoEvents();
                Assert(postponed && !form.Visible, "Later failed");
            });
            if (arguments.Length == 2)
            {
                Check("real package checksum manifest version and architecture", () =>
                {
                    string archive = Path.GetFullPath(arguments[0]);
                    string runtime = arguments[1];
                    string name = Path.GetFileName(archive);
                    string prefix = "VerticalAppSwitcher-";
                    string suffix = "-" + runtime + ".zip";
                    Assert(name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(suffix, StringComparison.Ordinal),
                        "Unexpected package archive name: " + name);
                    string version = name.Substring(prefix.Length, name.Length - prefix.Length - suffix.Length);
                    UpdatePackage.VerifyChecksum(archive, File.ReadAllText(archive + ".sha256"), name);
                    UpdatePackage.Extract(archive, Path.Combine(root, "real-package"), version, runtime);
                });
            }
            Console.WriteLine(passed + " checks passed.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally { Directory.Delete(root, true); }
    }

    private sealed class TrayQuitFixtureWindow : NativeWindow
    {
        private readonly Action closed;

        public TrayQuitFixtureWindow(Action closed)
        {
            this.closed = closed;
            CreateHandle(new CreateParams
            {
                Caption = "Tray Quit Fixture",
                X = -32000,
                Y = -32000,
                Width = 120,
                Height = 80
            });
        }

        protected override void WndProc(ref Message m)
        {
            const int wmClose = 0x0010;
            if (m.Msg == wmClose)
            {
                DestroyHandle();
                closed();
                return;
            }

            base.WndProc(ref m);
        }
    }

    private static int RunTrayQuitFixture(string readyEventName)
    {
        try
        {
            int exitCode = 0;
            using var timeoutTimer = new System.Windows.Forms.Timer { Interval = 15000 };
            var window = new TrayQuitFixtureWindow(() =>
            {
                timeoutTimer.Stop();
                Application.ExitThread();
            });
            using (EventWaitHandle ready = EventWaitHandle.OpenExisting(readyEventName))
            {
                ready.Set();
            }

            timeoutTimer.Tick += delegate
            {
                exitCode = 2;
                timeoutTimer.Stop();
                if (window.Handle != IntPtr.Zero)
                {
                    window.DestroyHandle();
                }

                Application.ExitThread();
            };
            timeoutTimer.Start();
            Application.Run();
            return exitCode;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static int RunInstallerFixture()
    {
        try
        {
            string directory = AppContext.BaseDirectory;
            string workspace = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VerticalAppSwitcher", "Updates", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workspace);
            string name = "VerticalAppSwitcher-0.2.0-" + UpdateRelease.CurrentRuntime;
            string package = Path.Combine(workspace, name);
            Directory.CreateDirectory(package);
            File.Copy(Environment.ProcessPath, Path.Combine(package, "VerticalAppSwitcher.exe"));
            foreach (string file in new[] { "LICENSE", "NOTICE", "README.txt" })
                File.WriteAllText(Path.Combine(package, file), "Disposable helper fixture");
            File.WriteAllText(Path.Combine(package, "update.json"), JsonSerializer.Serialize(new
            {
                schemaVersion = 1,
                version = "0.2.0",
                runtime = UpdateRelease.CurrentRuntime,
                desktopRuntime = "10.0.0"
            }));
            string archive = Path.Combine(workspace, name + ".zip");
            using (ZipArchive zip = ZipFile.Open(archive, ZipArchiveMode.Create))
                foreach (string file in UpdatePackage.Files)
                    zip.CreateEntryFromFile(Path.Combine(package, file), name + "/" + file);
            string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(archive)));
            File.WriteAllText(Path.Combine(workspace, "checksum.txt"), hash + "  " + name + ".zip");
            UpdateRelease release = UpdateRelease.Parse(ReleaseJson("0.2.0"), "0.1.0", UpdateRelease.CurrentRuntime);
            string attempt = UpdateInstaller.Start(workspace, release);
            File.WriteAllText(Path.Combine(directory, "fixture-workspace.txt"), attempt);
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (Control nested in Descendants(child)) yield return nested;
        }
    }

    private static (string, string) Fixture(string root)
    {
        string folder = Path.Combine(root, Guid.NewGuid().ToString("N"));
        string package = Path.Combine(folder, "package");
        string install = Path.Combine(folder, "install");
        Directory.CreateDirectory(package);
        Directory.CreateDirectory(install);
        foreach (string name in UpdatePackage.Files)
        {
            File.WriteAllText(Path.Combine(package, name), "new " + name);
            if (name != "update.json") File.WriteAllText(Path.Combine(install, name), "old " + name);
        }
        File.WriteAllText(Path.Combine(install, "state.json"), "keep");
        return (package, Path.Combine(install, "VerticalAppSwitcher.exe"));
    }

    private static string ReleaseJson(string version, bool prerelease = false)
    {
        var assets = new List<object>();
        foreach (string runtime in new[] { "win-x64", "win-arm64" })
            foreach (string suffix in new[] { ".zip", ".zip.sha256" })
            {
                string name = "VerticalAppSwitcher-" + version + "-" + runtime + suffix;
                assets.Add(new { name, browser_download_url = UpdateRelease.RepositoryUrl + "/releases/download/v" + version + "/" + name });
            }
        return JsonSerializer.Serialize(new { tag_name = "v" + version, draft = false, prerelease, assets });
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void Throws<TException>(Action action) where TException : Exception
    {
        try { action(); }
        catch (TException) { return; }
        catch (Exception other)
        {
            throw new Exception("Expected " + typeof(TException).Name + " but got " + other.GetType().Name + ": " + other.Message, other);
        }
        throw new Exception("Expected " + typeof(TException).Name + " to be thrown.");
    }

    private static void Throws(Action action)
    {
        Throws<Exception>(action);
    }

    private sealed class Handler : HttpMessageHandler
    {
        private readonly HttpStatusCode status;
        public Handler(HttpStatusCode status) { this.status = status; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(status) { RequestMessage = request });
        }
    }
}
