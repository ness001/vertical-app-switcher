# Contributing

Thanks for helping improve Vertical App Switcher. Changes should preserve the platform-specific behavior described in the [README](README.md) and [design guide](docs/DESIGN.md).

## Build from source

The Windows (`windows/`) and macOS (`macos/`) implementations are native peer projects released together under one version tag.

### Windows

Install a [.NET SDK](https://dotnet.microsoft.com/download) on Windows 10 or 11 that supports the .NET 10 target framework. No SDK version is pinned by this repository. Run these commands in **Windows PowerShell** from the repository root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\windows\Build.ps1
.\bin\dev\win-x64\VerticalAppSwitcher.exe
```

The default build targets **win-x64**. For Arm64, pass `-RuntimeIdentifier win-arm64`. The target PC needs a compatible .NET Desktop Runtime for framework-dependent developer builds. Distributable files, including `LICENSE` and `NOTICE`, are written to `bin\publish\<runtime>`.

If `dotnet publish` reports `SDK not found` or exits with `-2147450725`, first verify that `dotnet --version` from the repository root reports an SDK that supports the target framework. If it does, stale inherited NuGet paths may point to an unavailable drive. Open a new PowerShell window; if needed, run `windows\Build.ps1` again so it can ignore only unavailable NuGet cache/plugin paths for that build process. The script restores the original environment when it exits.

Developer builds are copied to the ignored `bin\dev\<runtime>` folder, separate from `bin\publish\<runtime>`. If `bin\dev\<runtime>\VerticalAppSwitcher.exe` is already running, `windows\Build.ps1` requests a normal exit, replaces that executable, and restarts it in background mode. If normal exit fails, use the app's tray-menu **Exit** command before rebuilding. See [Windows UI testing](docs/UI-TESTING.md) for lifecycle options and focused manual checks.

### macOS

With macOS 13 or newer, Xcode or Command Line Tools, and a matching macOS SDK, run from the repository root:

```bash
bash macos/build.sh
open 'bin/macos/Vertical App Switcher.app'
```

Enable this exact app bundle in **System Settings → Privacy & Security → Accessibility** and choose a shortcut in setup. Quit the output app before rebuilding. A persistent local signing identity preserves Accessibility approval across development rebuilds; ad-hoc builds can require reapproval. See [build and signing details](macos/README.md#build-from-source).

## Checks

Run checks for the platform you change before opening a pull request. Run `.NET` commands from the repository root so they resolve the same installed SDK and project configuration.

### Windows

```powershell
pwsh -NoProfile -File .\scripts\Test-ReleaseAutomation.ps1
dotnet format .\windows\VerticalAppSwitcher.sln --verify-no-changes --verbosity quiet
dotnet format .\windows\src\VerticalAppSwitcher\VerticalAppSwitcher.csproj --verify-no-changes --verbosity quiet
dotnet format .\windows\test\UpdateChecksTests\UpdateChecksTests.csproj --verify-no-changes --verbosity quiet
dotnet build .\windows\VerticalAppSwitcher.sln --configuration Release
dotnet run --project .\windows\test\UpdateChecksTests\UpdateChecksTests.csproj --configuration Release
```

### macOS

```bash
swift test --package-path macos
xcrun swiftc macos/Sources/VerticalAppSwitcher/{L10n,Appearance,State,GlobalShortcut,WindowCatalog,MacSpaces,MenuBarAppCatalog,ClosedWindowTracker,WindowFocusObserver,DiagnosticLog,SwitcherModel}.swift macos/Tests/SmokeChecks.swift -o "$TMPDIR/model-checks"
"$TMPDIR/model-checks"
xcrun swiftc macos/Sources/VerticalAppSwitcher/L10n.swift macos/Sources/VerticalAppSwitcher/Updates.swift macos/Sources/VerticalAppSwitcher/UpdateArchive.swift macos/Sources/VerticalAppSwitcher/UpdatesInstaller.swift macos/Tests/UpdateChecks.swift -o "$TMPDIR/update-checks"
"$TMPDIR/update-checks"
```

The Windows UI and the macOS permission, signing, and accessibility paths also need the manual checks in their platform guides. Automated checks do not replace them.

## Pull requests

Open a pull request against `main`. Explain the user-visible change, list the checks you ran, and call out platform-specific behavior or compatibility effects. Do not include real user window titles, local file paths, diagnostic logs, or other private data in screenshots, test fixtures, or issue reports.

Every push to `main` starts the automated release process. Read [docs/RELEASING.md](docs/RELEASING.md) before changing versioning, packaging, update metadata, or release workflows. Do not publish a release manually to work around a failed check.

## Style and architecture

Follow the surrounding C# and Swift conventions. Keep platform APIs at the platform boundary and test core behavior without relying on a user's real windows or applications. Do not commit generated packages, build output, signing identities, credentials, or personal diagnostic data.
