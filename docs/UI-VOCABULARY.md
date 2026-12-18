# UI vocabulary

This guide names the user-visible surfaces in Vertical App Switcher. The repository has separate native Windows and macOS interfaces; tab names differ slightly, so use the platform-specific name below. The switcher is the primary view; shortcut setup and update surfaces are secondary.

Last verified: 2026-12-18

## Windows

### Switcher overlay

Source: [SwitcherOverlay.cs](../windows/src/VerticalAppSwitcher/UI/SwitcherOverlay.cs), [SwitcherOverlay.PaintingChrome.cs](../windows/src/VerticalAppSwitcher/UI/SwitcherOverlay.PaintingChrome.cs), [SwitcherOverlay.Painting.cs](../windows/src/VerticalAppSwitcher/UI/SwitcherOverlay.Painting.cs)

| Standard name | Where it lives | What it does / contains |
| --- | --- | --- |
| Header | `SwitcherOverlay.PaintingChrome.cs` | “App Switcher”, current-tab description, and top-right shortcut chip; click the chip or press F2 to set up a shortcut. |
| Tab bar | `SwitcherOverlay.PaintingChrome.cs` | Five tabs, each with a result count: **Open**, **Pinned**, **Recent**, **Tray**, **Desktops**. Left/Right moves between them. |
| Search field | `SwitcherOverlay.cs` | Hidden until **S**; placeholder “Title or process name”; filters the current tab by title or process name. Escape closes search; Up/Down returns focus to results. |
| App list | `SwitcherOverlay.Painting.cs` | Scrollable rows with icon, app/window title, detail, selected highlight, number shortcut (1–9), and a **MINIMIZED** badge when relevant. Up/Down selects; Enter/Space opens; 1–9 (or Ctrl+1–9, including while searching) opens a numbered result. |
| App row context menu | `SwitcherOverlay.Actions.cs` | Right-click or Shift+F10: **Open window** / **Open app**, **Pin app** / **Unpin app**, **Close window** / **Remove from Recent**, and **Force-stop app…** when running. |
| Footer and action hints | `SwitcherOverlay.PaintingChrome.cs` | Navigation hints vary with search focus; selected-row hints show pin, close/remove, and 1–9 actions (Ctrl+1–9 while searching). Shows action status after an operation. |
| Force-stop confirmation | `SwitcherApplicationContext.WindowActions.cs` | Warning dialog names the selected app and warns about other windows and unsaved work; buttons **Force stop** and **Cancel** (Cancel is default). |

### Shortcut settings window

Source: [ShortcutSetupForm.cs](../windows/src/VerticalAppSwitcher/UI/ShortcutSetupForm.cs), [ShortcutSetupForm.Recording.cs](../windows/src/VerticalAppSwitcher/UI/ShortcutSetupForm.Recording.cs)

| Standard name | Where it lives | What it does / contains |
| --- | --- | --- |
| Shortcut settings | `ShortcutSetupForm.cs` | Window title “Vertical App Switcher”; compact header with **Shortcut** heading and **Dark** / **Light** / **System** theme buttons. |
| Selected shortcut | `ShortcutSetupForm.cs`, `DarkHudControls.cs` | Tactile keycap chips paired with **Record keys** (changes to **Stop recording** while active; Escape or Tab stops capture). With no key selected, the display reads **Choose keys**; it changes to **Press keys…** while recording. |
| Shortcut availability status | `ShortcutSetupForm.cs`, `ShortcutSetupForm.Recording.cs` | Compact status banner announcing availability or conflict details; **Check again** appears on errors to retry. |
| Shortcut keyboard | `ShortcutSetupForm.cs`, `ShortcutKeyboard.cs` | On-screen keyboard for selecting modifiers and one key; arrow keys navigate; Space/Enter toggles a key. |
| Dialog actions | `ShortcutSetupForm.cs`, `DarkHudControls.cs` | Fixed footer: **Clear** (accessible name “Clear selection”) on the left; **Cancel** and cobalt **Save shortcut** on the right. |

### Windows tray menu and updates

Source: [SwitcherApplicationContext.cs](../windows/src/VerticalAppSwitcher/Application/SwitcherApplicationContext.cs), [UpdateController.cs](../windows/src/VerticalAppSwitcher/Updates/UpdateController.cs)

| Standard name | Where it lives | What it does / contains |
| --- | --- | --- |
| Tray menu | `SwitcherApplicationContext.cs` | **Open switcher** (includes the current shortcut), **Set up shortcut...**, **Theme** (**Dark**, **Light**, **System**), **Start with Windows**, update commands, and **Exit**. Double-clicking the tray icon also opens the switcher. |
| Update commands | `UpdateController.cs` | **Check for updates...** (changes to an available update label) and **Check for updates automatically** toggle. |
| Updates window | `UpdateController.cs` | “Vertical App Switcher updates” with **Updates** heading; installed version, **Update status**, **Open GitHub Releases**, **Remind me tomorrow**, and **Update**. |

## macOS

### Switcher overlay

Source: [SwitcherView.swift](../macos/Sources/VerticalAppSwitcher/SwitcherView.swift), [main.swift](../macos/Sources/VerticalAppSwitcher/main.swift)

| Standard name | Where it lives | What it does / contains |
| --- | --- | --- |
| Tab bar | `SwitcherView.swift` | Five tabs with counts: **Open**, **Pinned**, **Recent**, **Menu Bar**, **Spaces**. These correspond to Windows **Open**, **Pinned**, **Recent**, **Tray**, **Desktops**. |
| Accessibility card | `SwitcherView.swift` | Appears when access is not trusted: **Allow Accessibility access**, **Allow Accessibility**, and **Check again**. |
| Message banner | `SwitcherView.swift` | Optional status/error message with **Dismiss message** control. |
| Search field | `SwitcherView.swift` | Shown when search is active; placeholder “Find a window or app”, accessible name “Search current tab”, and **⌘F** hint. A clear control appears when query is nonempty. |
| App list section | `SwitcherView.swift` | Dynamic heading: **YOUR WINDOWS** / **MATCHING WINDOWS**, **PINNED APPS**, **RECENTLY CLOSED**, **MENU-BAR APPS**, or **OTHER SPACES**. Shows loading, tab-specific empty state, or scrollable app rows. |
| App row | `SwitcherView.swift` | Icon, title, optional subtitle, pin indicator, and ⌘1–⌘9 hint for the first nine entries. Click opens/selects. Right-click opens row actions. |
| App row context menu | `SwitcherView.swift` | **Open window** / **Open document or folder** / **Open app**, **Pin app** / **Unpin app**, **Close window**, **Quit app**, **Force quit app…**, and **Remove from Recent**, when applicable. |
| Footer | `SwitcherView.swift` | Keyboard hints: ↑↓ Navigate, ↵ Open, P Pin/Unpin, D Close/Remove, Q Quit when relevant, S Search, Esc Dismiss. |
| Force-quit confirmation | `SwitcherModel.swift` | Warning “Force quit <app>?” with **Cancel** and **Force Quit**. |

### Global Shortcut window

Source: [ShortcutSetupController.swift](../macos/Sources/VerticalAppSwitcher/ShortcutSetupController.swift)

| Standard name | Where it lives | What it does / contains |
| --- | --- | --- |
| Global Shortcut window | `ShortcutSetupController.swift` | Shortcut configuration window titled **Global Shortcut**. |
| Selected shortcut | `ShortcutSetupController.swift` | Framed chord display beneath **Selected shortcut**, accessible as “Selected shortcut”. |
| Shortcut preset | `ShortcutSetupController.swift` | **Choose a preset…** popup. |
| Keyboard guide | `ShortcutSetupController.swift` | US-layout letter/key buttons, **Control ⌃**, **Option ⌥**, **Shift ⇧**, and **Command ⌘** checkboxes, plus a usage hint. |
| Shortcut recording controls | `ShortcutSetupController.swift` | **Record shortcut…** enters capture mode as **Press shortcut…**; **Clear** disables/clears the candidate. |
| Shortcut availability | `ShortcutSetupController.swift` | Status feedback, accessible as “Shortcut availability”; **Check availability** reruns the check. |
| Dialog actions | `ShortcutSetupController.swift` | **Cancel** closes without applying; **Save** saves the shortcut. |

### Menu-bar menu and updates

Source: [main.swift](../macos/Sources/VerticalAppSwitcher/main.swift), [Updates.swift](../macos/Sources/VerticalAppSwitcher/Updates.swift)

| Standard name | Where it lives | What it does / contains |
| --- | --- | --- |
| Menu-bar menu | `main.swift` | **Open Switcher**, **Shortcut…**, **Appearance**, **Launch at Login**, optional **Allow Accessibility…**, **About…**, and **Quit**. |
| Appearance submenu | `main.swift`, `Appearance.swift` | **System**, **Light**, **Dark**, **Midnight**. |
| Update commands | `Updates.swift` | **Check for Updates…** (may change to a checking/downloading/update label) and **Automatically Check for Updates**. |
| Update confirmation | `Updates.swift` | “Update Vertical App Switcher”; **Update and restart** or **Later**. |
| Update/status alert | `Updates.swift` | Reports update availability or failure with **OK** where applicable. |

## How to refer to things

- “On Windows, switch the **Switcher overlay** to **Recent**, then use the selected row’s **App row context menu**.”
- “On macOS, use **⌘F** in the **Switcher overlay** and clear the **Search field** when finished.”
- “Open **Global Shortcut** from the macOS **Menu-bar menu**, then use **Keyboard guide** and **Shortcut availability** before saving.”
