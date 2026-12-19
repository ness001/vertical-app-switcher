# Changelog

Notable changes to Vertical App Switcher are documented here.

## [Unreleased]

### Changed

- Organize the Windows and macOS implementations into peer `windows/` and `macos/` directories, add `windows/VerticalAppSwitcher.sln`, and move source-build instructions from `README.md` into `CONTRIBUTING.md`.
- Move Windows developer builds into the ignored `bin/dev/<runtime>` folder so local release updates do not place generated files in the source root.
- Align the Windows and macOS source versions with the latest release and verify that both platform versions match in CI.
- Add contributor instructions, security reporting guidance, issue and pull request templates, and repository formatting defaults.

## [0.2.5] - 2026-12-05

### Changed

- Improved the interface and bundled the Windows .NET runtime in release packages.

## [0.2.4] - 2026-12-05

### Changed

- Centered the switcher on the desktop.

## [0.2.3] - 2026-10-28

### Added

- Published the project website with GitHub Pages.

## [0.2.2] - 2026-10-28

### Changed

- Updated the product preview to show multiple Terminal windows.

## [0.2.1] - 2026-10-26

### Added

- Released the native macOS switcher alongside Windows.

## [0.2.0] - 2026-10-15

### Added

- Added automatic update checks and safe in-app installation.
- Started automatic releases for checked changes merged into `main`.

## [0.1.0] - 2026-10-15

### Added

- First release of Vertical App Switcher.
