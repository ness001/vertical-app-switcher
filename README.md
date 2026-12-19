<div align="center">

# Vertical App Switcher

**Switch windows, reopen recent apps, and launch pinned apps from one vertical list on Windows and macOS.**

A fast, native window switcher built separately for Windows (WinForms + Win32) and macOS (SwiftUI + AppKit), keeping all state local with automatic update checks.

<p>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/macOS-13%2B-333333?style=flat-square" alt="macOS 13 or newer">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0--only-blue?style=flat-square" alt="GPL-3.0-only"></a>
</p>

[Install](#install) · [Features](#features) · [How to use](#how-to-use) · [Developing](#developing) · [Website](https://ness001.github.io/vertical-app-switcher/)

</div>

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/assets/windows-switcher.png" alt="Windows switcher showing Visual Studio Code, Windows Terminal, Obsidian, Microsoft Edge, and File Explorer." width="360"><br>
      <sub><b>Windows 10 / 11</b></sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/assets/macos-switcher.png" alt="macOS switcher showing separate rows for Terminal, Safari, and Finder." width="360"><br>
      <sub><b>macOS 13+</b></sub>
    </td>
  </tr>
</table>

## Install

Download the latest release from [GitHub Releases](https://github.com/ness001/vertical-app-switcher/releases):

- **Windows:** Download the `win-x64` or `win-arm64` ZIP, extract it, and run `VerticalAppSwitcher.exe`. No separate .NET runtime or administrator access is required.
- **macOS:** Download the `osx-universal` ZIP, move **Vertical App Switcher.app** to **Applications**, open it, and grant **Accessibility** permission in **System Settings → Privacy & Security → Accessibility**.

Both versions include automatic update checks and keep all data local. Packages are unsigned/unnotarized; follow your organization's security policy if your OS prompts on first launch.

## Features

### Five focused views
Switch between **Open**, **Pinned**, **Recent**, **Tray / Menu Bar**, and **Desktops / Spaces** from one vertical list. Every open window gets its own row with title, app name, and minimized state.

### Instant keyboard & search flow
Filter the current tab by window title or app/process name, jump directly to any of the top 9 entries with `1…9` (or `Ctrl` / `Cmd` + `1…9` while searching), and pin, close, or force-stop apps without leaving the keyboard.

### Light & Dark themes
- **Windows:** Choose **Dark**, **Light**, or **System** from the tray **Theme** menu or the settings window (with automatic Windows High Contrast support).
- **macOS:** Choose **System**, **Light**, **Dark**, or **Midnight** under **Appearance** in the menu-bar menu.

## How to use

Press **Alt + Backtick** (Windows) or **Option (Alt) + Backtick** (macOS) to open or close the switcher. Right-click the tray / menu-bar icon to change the shortcut, switch themes, or toggle launch at login.

| Keys | Action |
| --- | --- |
| `Up` / `Down` / Scroll | Select a window or app |
| `Left` / `Right` | Switch tabs (**Open**, **Pinned**, **Recent**, **Tray / Menu Bar**, **Desktops / Spaces**) |
| `Enter` / `Space` / Click | Switch to or launch |
| `1…9` (`Ctrl` / `Cmd` + `1…9` while searching) | Quick-open top 9 results |
| `S` (or `Cmd + F` on macOS) | Search the current tab |
| `P` | Pin or unpin |
| `D` (`Q` to quit app on macOS) | Close window or remove Recent entry |
| Right-click | Row actions (including Force-stop / Force quit) |

*Windows also supports Xbox/XInput controllers (D-pad/stick, **A** open, **B** close overlay, **Y** pin, **X** close window).*

## Developing

Want to build from source, run tests, or contribute? See [CONTRIBUTING.md](CONTRIBUTING.md) and the [macOS guide](macos/README.md).

---

[Architecture](docs/DESIGN.md) · [UI Vocabulary](docs/UI-VOCABULARY.md) · [Releases](docs/RELEASING.md) · [Changelog](CHANGELOG.md) · [License (GPL-3.0-only)](LICENSE)
