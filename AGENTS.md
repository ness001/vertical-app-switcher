# Agent notes for Vertical App Switcher

## Architecture and layout

- Windows (`net10.0-windows` C# WinForms + Win32 P/Invoke in `windows/`) and macOS (Swift 5.9 + AppKit in `macos/`) are peer native implementations with zero shared application source code, released together under one GitHub Release version tag.
- Windows uses the `.NET` layout under `windows/`: `windows/VerticalAppSwitcher.sln`, `windows/Build.ps1`, `windows/src/VerticalAppSwitcher/`, and `windows/test/UpdateChecksTests/`. Keep root `src/` absent unless genuinely cross-platform code is introduced.
- Keep `docs/UI-VOCABULARY.md` synchronized with every user-visible UI change across Windows and macOS. Recheck the affected UI source, update the vocabulary and its `Last verified: YYYY-MM-DD` date in the same change, and preserve platform-specific labels.

- Check the shortcuts and tab labels shown in README and Pages screenshots. Refresh outdated screenshots with fixtures when possible. Otherwise leave captions focused on the workflow and report stale visuals in the audit.

## Tooling and CI gotchas

- **`.NET` `global.json` resolution:** `dotnet` resolves `global.json` upward from the current working directory, ignoring `--project`. Keep `global.json` at the repository root and run `dotnet` commands from the repository root (or inside `windows/`). `windows/Build.ps1` and `scripts/Publish-Release.ps1` `Push-Location` to the repo root automatically.
- **Running Windows dev binary locks `bin\dev\win-x64\VerticalAppSwitcher.exe`:** `windows/Build.ps1` automatically stops and restarts a running `bin\dev\<RID>\VerticalAppSwitcher.exe`, whereas manual directory cleanup on `bin/` fails if the tray process is still running. Check `Get-Process -Name VerticalAppSwitcher -ErrorAction SilentlyContinue` before moving or deleting Windows build outputs.
- **Cross-platform version parity & path coupling:** The release version is stored in both `windows/src/VerticalAppSwitcher/VerticalAppSwitcher.csproj` (`<Version>`) and `macos/Info.plist` (`VerticalAppSwitcherReleaseVersion`). Moving or renaming the Windows `.csproj` or test project requires updating all coupled paths together:
  - `.github/workflows/macos.yml` (`push.paths` trigger)
  - `.github/workflows/build-packages.yml` and `.github/workflows/release.yml` (version parity check + `dotnet format` / test / publish steps)
  - `scripts/Get-ReleaseVersion.ps1`, `scripts/Publish-Release.ps1`, and `scripts/Test-ReleaseAutomation.ps1`
  - `windows/Build.ps1`, `scripts/perf/audit.py`, `CONTRIBUTING.md`, `docs/DESIGN.md`, and `docs/UI-TESTING.md`
- **Required GitHub ruleset checks (`main-ci`):** Merging to `main` requires `build / Package win-x64`, `build / Package win-arm64`, and `Package macOS universal` (with strict up-to-date branch enforcement), and every push to `main` triggers the automated release workflow (`release.yml`). Preserve those exact job names when editing `.github/workflows/`.
- **Windows `dotnet publish` with unmounted network cache env vars:** If `dotnet publish --runtime <RID>` fails when inherited `NUGET_*` or `NugetMachineInstallRoot` environment variables point to an unmounted drive, clear those session environment variables before running `windows/Build.ps1` or `scripts/Publish-Release.ps1` so NuGet falls back to `%USERPROFILE%\.nuget\packages` and the configured feed.
- **Explicit Swift file lists & perf trace assertions:** When splitting or renaming files in `macos/Sources/VerticalAppSwitcher/`, update the explicit `xcrun swiftc` source lists for `SmokeChecks.swift` and `UpdateChecks.swift` in `.github/workflows/macos.yml`, `CONTRIBUTING.md`, and `macos/README.md`. Keep `PerfTrace` defined in `windows/src/VerticalAppSwitcher/UI/SwitcherOverlay.cs` (`scripts/perf/audit.py` checks that exact file).
- **Localized release resources:** Keep Windows satellite resources inside the single-file executable. For new macOS bundle resource paths, update both `macos/build.sh` and `UpdateArchive.swift`; older installed updaters only accept their original path list and may need a manual upgrade.
- **Non-intrusive Windows UI screenshots:** Do not pop Windows dialogs into the foreground or send `SendKeys` to live windows just to inspect layout. Render forms off-screen (`StartPosition.Manual`, `Location = (-32000, -32000)`, `ShowWindow(hwnd, SW_SHOWNOACTIVATE)`) and capture with `PrintWindow(hwnd, hdc, PW_RENDERFULLCONTENT)` so user focus is never interrupted.
