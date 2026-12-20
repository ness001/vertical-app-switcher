# UI testing

Use this procedure for focused checks of Vertical App Switcher. It describes
expected behavior, not completed test results. Read the current source when a
change affects this contract. See [README.md](../README.md) for controls and
[DESIGN.md](./DESIGN.md) for the design.

## Scope and safety

- Select only checks that cover the change and its main failure paths. Do not
  run the full matrix for each change.
- Use the normal app and user profile for visual checks. Keep the existing
  startup setting, shortcut, pins, and history. Do not replace the normal app
  with a preview build or reset its data to make a test pass.
- Use disposable test windows with no user work for activation and close
  checks. Identify the selected row before each action. Never close an actual
  user app to test a binding.
- Use fake entries and a temporary state store in a test harness for pin and
  history mutations. Do not change the user's pins or remove their Recent
  entries. Closing even a disposable window in the normal app can add Recent
  history and remove its oldest entry. Use a test overlay with temporary state
  for close checks when this would affect user history; record that limit.
  A callback-only test does not prove a real state change or close.
- Do not test force-stop on user apps. A disposable target is required. Check
  the warning and its No path first. A Yes-path test needs explicit approval.
- Preserve unrelated processes and unsaved work. Do not stop processes by name
  alone. Do not delete or overwrite profile files.

The normal profile files are under `%LOCALAPPDATA%\VerticalAppSwitcher`:
`state.json` holds pins and recent history, `settings.json` holds shortcut
settings, and `switcher.log` holds diagnostics.

## Build and app lifecycle

Run commands from the repository root in Windows PowerShell. The project at
`windows\src\VerticalAppSwitcher\VerticalAppSwitcher.csproj` (in `windows\VerticalAppSwitcher.sln`) uses native Windows Forms
and targets `net10.0-windows`. Build with an installed .NET SDK that supports
.NET 10; this repository does not pin an SDK version. The default target is
Windows x64. Developer builds are framework-dependent and need the matching
.NET 10 Desktop Runtime.

Build only if the changed code has not already been built:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\Build.ps1
```

`windows\Build.ps1` publishes Release output under `bin\publish\win-x64`, with `LICENSE`
and `NOTICE` beside the single-file executable. It copies the executable to the
ignored developer folder `bin\dev\win-x64\VerticalAppSwitcher.exe`.
Before replacement, it finds a running instance by its full executable path,
requests a normal shutdown, and waits for exit. If that instance was running,
it restarts the developer executable with `--background`. If it was stopped,
the script does not start it. A shutdown failure stops the build replacement;
use the switcher's tray-menu Exit command instead of force-stopping it.

Do not rerun a completed build just to open the overlay. If the app is stopped,
launch it explicitly. If it is already running, the same command opens the
existing overlay rather than starting a second instance:

```powershell
.\bin\dev\win-x64\VerticalAppSwitcher.exe
```

The supported lifecycle options are:

| Command | Behavior |
| --- | --- |
| `.\bin\dev\win-x64\VerticalAppSwitcher.exe` | Start and show the overlay, or show the existing instance. |
| `.\bin\dev\win-x64\VerticalAppSwitcher.exe --background` | Start quietly if no instance is running. First-run setup or a shortcut conflict can still show setup. If an instance is running, this also asks it to show. |
| `.\bin\dev\win-x64\VerticalAppSwitcher.exe --shutdown` | Ask the existing instance to exit normally. Do nothing if none is running. |

Use `--shutdown` only when a shutdown is needed for the task and the existing
instance has been identified. The app uses a session-local single-instance
mutex; a launch from another folder does not create an isolated profile.
Automatic startup uses the executable path with `--background`. Leave the
user's startup setting unchanged.

## Choose focused checks

Use native Windows UI Automation (UIA) for available control names and focus
state, plus a direct desktop or window screenshot for rendered appearance.
The app paints its own rows; do not assume every row is a separate UIA element.
The search text box is named **Search current tab**. The overlay's accessible
description includes the current tab, result count, match, and input mode.
Do not install an unrelated browser or Electron test stack for this app.

| Change | Small check set | Evidence or limit to record |
| --- | --- | --- |
| Layout, color, or text | Inspect the changed state, one populated list, and a relevant empty state. | Direct screenshot; record screen size and Windows scale. |
| Search or keyboard input | Run the physical keyboard flow below with disposable windows. Check mouse focus transfer if affected. | Record the actual keys, focus, selected row, and outcome. |
| Font or layout lifetime | Repeat search opening and overlay reopening; check the font regression below. | Rendered text, new log entries, and any message-loop exception. |
| Tabs or state updates | Check the affected tab and one transition with controlled test data. | Record query, row order, count, and selection before and after. |
| Controller input | Use a connected XInput controller for the affected actions. | Record controller availability and actions used. A direct method call is not a device test. |
| DPI or screen placement | Check the current display. Add a second scale or display only if available and relevant. | Record each actual configuration. State unavailable configurations as not tested. |
| Launch or startup | Check only the changed lifecycle path against the developer executable. | Record executable path and whether the instance was already running. Do not change startup settings without approval. |

For visual checks, inspect tab labels, row text and icons, number labels,
selection highlight, search border, empty-state text, and footer hints where
relevant. Capture the overlay without unrelated private content. A screenshot
shows one state; it does not prove keyboard delivery or later behavior.

## File Explorer subtitles (Windows)

Open a disposable folder in File Explorer. Check that the **Open** row shows
its folder path under its title. Pin the folder, then close it and check that
its path remains visible in **Pinned** and **Recent**. Check **Desktops** with
a folder on another virtual desktop if one is available. If Windows does not
provide a folder path, the row keeps its usual subtitle.

## Language changes (Windows and macOS)

- Use an isolated profile for tests that persist language settings. Verify **System** follows a Simplified Chinese preference and falls back to English for an unsupported language. Check that selecting **English** overrides Simplified Chinese and that **简体中文** overrides English. On Windows, verify the next opening of the tray menu and switcher uses the new language and the process ID stays the same. Check even baselines and regular weight for Chinese, version numbers, and shortcut labels in the root tray menu and submenus. On macOS, verify exactly one replacement starts automatically and reads the saved language. Selecting the checked language again must leave the process running on either platform.
- Inspect the switcher with one fixture window and with no matches, then open shortcut settings. Check the five tab labels, status text, shortcut hints, and accessible names in both languages. Capture Chinese text at the active display scale and confirm that it fits without missing glyphs. An off-screen render can verify layout without taking focus; it does not verify menu interaction or restart behavior.
- Verify resources in the packaged app, not just the development build: the Windows updater expects a single executable, and the macOS updater accepts only known bundle paths.

## Search and keyboard flow

Prepare disposable windows with distinct titles. Use a query with at least two
known matches, then one with no matches. For shortcuts that activate a result,
ensure every possible target is a test window; otherwise use fake entries and
record that real activation was not tested.

1. Open the overlay. Search is hidden, with no blank search area. Tabs are
   **Open, Pinned, Recent, Tray, Desktops**, in that order.
2. Press `S`. Search appears and receives focus. This first `S` is consumed;
   it is not part of the query. Type part of a known title or process name.
   Matching ignores letter case and keeps the current tab's existing order.
   Counts show matching entries. Clearing the query restores the full list.
3. While search has focus, type `D`, `P`, and `S`. They must be text, not close,
   pin, or search commands. Check `Left`, `Right`, `Home`, `End`, and `Delete`
   as text-editing keys. `Ctrl + A` then `Backspace` or `Delete` clears text.
   No app row has the selection highlight while search has focus.
4. Restore the query. Press `Up` or `Down` once. Focus moves to the current
   match without skipping it, and its selection highlight appears. Later
   arrow presses move through the list. Press `S` to return to the unchanged
   query. `Tab` and `Shift + Tab` also return from search to list controls
   without clearing the query.
5. With a disposable window selected and list focus confirmed, press `D`.
   It must request only a normal close. Repeat this flow with a test window
   that cancels its close request if repeated-close behavior changed. Repeated
   presses must never become force-stop. This physical **S, query, arrow, D**
   flow is required for input changes; a handler-only check is not a substitute.
   If physical input or a safe test target is unavailable, report this check
   as blocked. Do not close user apps or report an unobserved pass.
6. With a live disposable row selected, check that `C` and `Delete` do not
   close it. `D` is the only keyboard close key. On a closed Recent entry,
   `D`, controller `X`, and `Delete` remove its history, not its saved pin.
   Test that mutation with fake data and a temporary state store, not user
   history. Check the Remove footer label and that an offline pin without
   Recent membership is unchanged.
7. Enter a query with no matches. The list shows **No matches** and
   **Change or clear the search.** `Up` and `Down` keep focus
   in search. `Enter` must not activate an unrelated app.
8. Check `Enter` with a known match. Check `Ctrl + 1` through `Ctrl + 9` as
   needed for the change, including keypad digits. They refer to the first
   nine entries in the filtered list, not the first visible row after scroll.
   A missing numbered result must not activate another row. Both search and
   list focus support these activation shortcuts. With search focused, confirm
   the badges show `Ctrl+1`, `Ctrl+2`, etc. and plain digits enter the query.
   Move focus to the list without clearing the filter and check that the badges
   revert to `1`, `2`, etc. and plain digits open the corresponding results.
9. Change tabs with a click, or return to the list and use `Left` or `Right`.
   The query remains and filters each tab without changing its base order.
   Search stays visible after focus returns to the list. Dismiss and invoke
   the overlay again: search is hidden and the query is cleared.

On macOS, repeat the numbered-result check with `⌘1`–`⌘9` while typing and
plain digits after returning focus to the list. In both focus states, verify
that the numbering follows the filtered results and the badges fit beside long
row text.

The Pinned tab includes pinned entries in any state: open, tray, another
desktop, recent, or not running. Pinning does not remove an entry from its
normal tab or give it priority there. Pinned uses its own saved pin order.
Use fake data to cover these states without changing user pins.

If a close changes the visible list, check that the current tab and query stay
in place. Selection moves to the nearest remaining match when necessary. An
empty result stays in the same tab. A tray-only entry has no window handle;
normal close must report the limit, not force-stop the process.

Windows can block close requests to elevated or protected windows. The reported
Task Manager permission issue is still unresolved. Do not use Task Manager as a
close-test target or report this issue as fixed without separate evidence.

## Controller and context-menu safety

Run these checks only when the changed behavior needs them:

- With a real XInput controller, check the affected direction or `A`/`B`
  action. `X` requests normal close for live windows or removes closed Recent
  entries. Use disposable windows and controlled history. `Y` toggles pins;
  use a controlled fixture, not a user pin.
- Search is keyboard/mouse only; no controller search binding is required.
  Do not add or test a controller search menu as part of these checks.
- Check that controller input shows gamepad hints and keyboard or mouse input
  restores keyboard hints. Check the search-to-list focus transition if it
  changed.
- Inspect the row context menu with a disposable target. Normal close and
  force-stop are separate actions. Force-stop must show a Force stop/Cancel warning
  with Cancel as the default. While the warning is open, navigation and action inputs
  must not act on another row. Cancel the warning.
- Check mouse selection, search focus, tab clicks, and wheel navigation only
  where the change can affect them.

## Search font regression

A repeated layout can assign an equal `Font` value while WinForms retains the
old instance. If code then disposes that retained instance, later text layout
or painting can fail. A successful build does not detect this fault.

For a relevant change, open the overlay, press `S`, type, return to the list,
and return to search. Dismiss and reopen the overlay a few times at the same
scale. Confirm that the search font remains usable and the text still renders.
Include normal closing or disposal of a test overlay. For a real app exit,
use only a task-approved normal shutdown and restore the app as needed.

A focused harness must use the current source project at
`windows\src\VerticalAppSwitcher\VerticalAppSwitcher.csproj`. After the default build,
the managed assembly is
`windows\src\VerticalAppSwitcher\bin\Release\net10.0-windows\win-x64\VerticalAppSwitcher.dll`.
Use `win-arm64` instead of `win-x64` for an Arm build. Do not use a DLL from an
old root build or a previous temporary fixture.

A harness can check repeated layout, `searchBox.Font` measurement, painting,
and disposal on an STA thread with a WinForms message loop. If it creates fake
`AppWindow` entries, supply an owned real icon, for example a clone of
`SystemIcons.Application`; a null icon can fail painting before the font path
is tested. Keep fixture icons and fonts alive for their full use.
Observe message-loop exceptions as well as direct-call exceptions. Reflection
calls alone may miss failures raised later by native control messages.

Do not claim a DPI change was tested by repeating layout at one scale. If no
second display or scale was used, record that limit.

## Update checks

Run the dependency-free update check executable on Windows:

```powershell
dotnet run --project windows/test/UpdateChecksTests/UpdateChecksTests.csproj --configuration Release
```

It checks version and architecture selection, trusted asset URLs, checksum
failure, unsafe archive entries, runtime requirements, isolated replacement and
rollback, HTTP errors/cancellation, preferences, and native update dialog state.
Replacement tests use disposable text files and fake restart callbacks, not
the normal app. The dialog check uses direct control actions, not physical input.
The harness also supports `--installer-fixture` when published as a single file
and copied to `VerticalAppSwitcher.exe` in a disposable folder. This mode tests
the real helper handshake and restart without opening the normal app or loading
its profile. It writes only disposable packages under `Updates` and fixture
files in its own folder.

For a freshly published local x64 package, also validate the real archive:

```powershell
dotnet run --project windows/test/UpdateChecksTests/UpdateChecksTests.csproj --configuration Release -- `
    bin/release/VerticalAppSwitcher-0.2.0-win-x64.zip win-x64
```

In the normal app, open the tray menu and select **Check for updates...**.
Confirm the installed version, check status, GitHub Releases link, and disabled
installation button when no newer package exists. Repeated clicks must focus
the same window. Check offline/error status without treating it as an update.
Do not install an older release or change the user's profile to simulate an
available update. Test replacement/restart with disposable app instances only;
never use a helper against unrelated processes or the normal app as a fixture.

## Evidence and completion

Record the tested executable path, build status, selected checks, observed
results, and any skipped checks. Compare only new diagnostic log entries from
the test period; an old error is not evidence of a new failure.

Keep these evidence types separate:

- Source inspection proves what the code says, not what ran.
- A build proves compilation and publishing, not rendered UI behavior.
- A direct handler call or native window message can check a narrow path but
  bypasses real key delivery. Label these as direct-handler or native-message
  checks, separate from injected input and physical input.
- Injected input that produces no visible response is inconclusive. Do not
  report it as a passed keyboard test or a confirmed app defect without more
  evidence.
- Physical keyboard and controller checks require actual device input.
  Record missing devices or access limits; do not claim those checks passed.
- Screenshots, UIA state, logs, and observed actions support different claims.
  Report only the behavior each check actually verified.

Clean up only test-owned windows and files. Leave user state and unrelated
processes unchanged. Report runtime checks that were not run.
