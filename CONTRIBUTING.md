# Contributing

Thanks for helping improve Vertical App Switcher. Changes should preserve the platform-specific behavior described in the [README](README.md) and [design guide](docs/DESIGN.md).

## Development setup

- **Windows:** Windows 10 or 11, PowerShell, and the .NET 10 SDK. Build with `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`; run `bin\dev\win-x64\VerticalAppSwitcher.exe`. See [Windows UI testing](docs/UI-TESTING.md).
- **macOS:** macOS 13 or newer, Xcode or Command Line Tools, and a matching macOS SDK. Run `bash macos/build.sh`; see the [macOS guide](macos/README.md).

## Checks

Run checks for the platform you change before opening a pull request.

### Windows

```powershell
pwsh -NoProfile -File .\scripts\Test-ReleaseAutomation.ps1
dotnet format .\src\VerticalAppSwitcher\VerticalAppSwitcher.csproj --verify-no-changes --no-restore --verbosity quiet
dotnet format .\tests\UpdateChecks\UpdateChecks.csproj --verify-no-changes --no-restore --verbosity quiet
dotnet run --project .\tests\UpdateChecks\UpdateChecks.csproj --configuration Release
dotnet build .\src\VerticalAppSwitcher\VerticalAppSwitcher.csproj --configuration Release
```

### macOS

```bash
swift test --package-path macos
xcrun swiftc macos/Sources/VerticalAppSwitcher/{Appearance,State,GlobalShortcut,WindowCatalog,MacSpaces,MenuBarAppCatalog,ClosedWindowTracker,WindowFocusObserver,DiagnosticLog,SwitcherModel}.swift macos/Tests/SmokeChecks.swift -o "$TMPDIR/model-checks"
"$TMPDIR/model-checks"
xcrun swiftc macos/Sources/VerticalAppSwitcher/Updates.swift macos/Sources/VerticalAppSwitcher/UpdatesInstaller.swift macos/Tests/UpdateChecks.swift -o "$TMPDIR/update-checks"
"$TMPDIR/update-checks"
```

The Windows UI and the macOS permission, signing, and accessibility paths also need the manual checks in their platform guides. Automated checks do not replace them.

## Pull requests

Open a pull request against `main`. Explain the user-visible change, list the checks you ran, and call out platform-specific behavior or compatibility effects. Do not include real user window titles, local file paths, diagnostic logs, or other private data in screenshots, test fixtures, or issue reports.

Every push to `main` starts the automated release process. Read [docs/RELEASING.md](docs/RELEASING.md) before changing versioning, packaging, update metadata, or release workflows. Do not publish a release manually to work around a failed check.

## Style and architecture

Follow the surrounding C# and Swift conventions. Keep platform APIs at the platform boundary and test core behavior without relying on a user's real windows or applications. Do not commit generated packages, build output, signing identities, credentials, or personal diagnostic data.
