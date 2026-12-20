<div align="center">

# Vertical App Switcher

**Switch open windows across all desktops, reopen recent apps, and access tray/menu-bar apps from one vertical list on Windows and macOS.**

A native window switcher for Windows (WinForms + Win32) and macOS (SwiftUI + AppKit). App state stays on your device. Windows also supports Xbox and other XInput controllers.

<p>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/macOS-13%2B-333333?style=flat-square" alt="macOS 13 or newer">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0--only-blue?style=flat-square" alt="GPL-3.0-only"></a>
</p>

**English** · [简体中文](README.zh-CN.md)

[Install](#install) · [Features](#features) · [How to use](#how-to-use) · [Developing](#developing) · [Website](https://ness001.github.io/vertical-app-switcher/)

</div>

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/assets/windows-switcher.png" alt="Windows switcher showing Open, Recent, and Tray tabs with Visual Studio Code, Windows Terminal, minimized Notepad, Microsoft Edge on another desktop, and File Explorer." width="360"><br>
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

Choose and save your shortcut in setup, then press it to open the list and choose a window. Both versions check for updates automatically. Windows packages are unsigned; macOS packages are ad-hoc signed and are not notarized. Follow your organization’s security policy if your OS prompts on first launch.

## Features

### Three focused views
Switch between **Open**, **Recent**, and **Tray / Menu Bar** from one vertical list. **Open** lists currently open windows across all desktops/Spaces sorted by most recent use, with a compact **DESKTOP** / **SPACE** badge on rows from other desktops/Spaces and a minimized state when relevant. Closed windows drop out of **Open** immediately. On Windows, File Explorer rows also show the folder path when available.

### Instant keyboard & search flow
Filter the current tab by window title or app/process name, jump directly to any of the top 9 entries with `1…9` (or `Ctrl` / `Cmd` + `1…9` while searching), and pin, close, or force quit apps without leaving the keyboard.

### Light & Dark themes
- **Windows:** Choose **Dark**, **Light**, or **System** from the tray **Theme** menu or the settings window (with automatic Windows High Contrast support).
- **macOS:** Choose **System**, **Light**, **Dark**, or **Midnight** under **Appearance** in the menu-bar menu.

## How to use

The controls below describe the current source. Check the [release notes](https://github.com/ness001/vertical-app-switcher/releases/latest) for your installed version.

With the current defaults, press **Alt + Backtick** (Windows) or **Option (Alt) + Backtick** (macOS) to open or close the switcher. A saved shortcut takes precedence. Open the tray or menu-bar menu to change the shortcut, switch themes, or toggle launch at login.

Use **Language** in the tray or menu-bar menu to choose **System**, **English**, or **简体中文**. On Windows the new language applies immediately. On macOS the app restarts automatically. To upgrade from a macOS build whose updater predates language support, install the first language-enabled release manually from GitHub Releases; the older updater cannot read the new bundle layout.

| Keys | Action |
| --- | --- |
| `Up` / `Down` / Scroll | Select a window or app |
| `Left` / `Right` | Switch tabs (**Open**, **Recent**, **Tray / Menu Bar**) |
| `Enter` / `Space` / Click | Switch to or launch |
| `1…9` (`Ctrl` / `Cmd` + `1…9` while searching) | Quick-open top 9 results |
| `S` (or `Cmd + F` on macOS) | Search the current tab |
| `P` | Pin or unpin |
| `C` | Close a window, remove a closed Recent entry, or close a tray app on Windows |
| `Q` | Force quit the selected running app after confirmation; unsaved work may be lost |
| `F2` | Open shortcut setup |
| Right-click (or `Shift + F10` on Windows) | Row actions (including Close and Force quit) |

*Windows also supports Xbox/XInput controllers (D-pad/stick, **A** open, **B** close overlay, **Y** pin, **X** close window / close tray app / remove Recent entry).*

## Developing

Want to build from source, run tests, or contribute? See [CONTRIBUTING.md](CONTRIBUTING.md) and the [macOS guide](macos/README.md).

---

[Architecture](docs/DESIGN.md) · [UI Vocabulary](docs/UI-VOCABULARY.md) · [Releases](docs/RELEASING.md) · [Changelog](CHANGELOG.md) · [License (GPL-3.0-only)](LICENSE)
