<div align="center">

# Vertical App Switcher

**Native Alt+Tab alternative for Windows and macOS — switch open windows across all desktops, reopen recent apps, and reach tray/menu-bar apps from one vertical list.**

<p>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/macOS-13%2B-333333?style=flat-square" alt="macOS 13 or newer">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0--only-blue?style=flat-square" alt="GPL-3.0-only"></a>
</p>

**English** · [简体中文](README.zh-CN.md)

[Install](#install) · [What makes it different](#what-makes-it-different) · [Shortcuts](#shortcuts) · [Developing](#developing) · [Website](https://otter.ness001.top/vertical-app-switcher/)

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

Download from [GitHub Releases](https://github.com/ness001/vertical-app-switcher/releases):

- **Windows:** Extract `win-x64` or `win-arm64` ZIP and run `VerticalAppSwitcher.exe`.
- **macOS:** Extract `osx-universal` ZIP (< 1 MB), move **Vertical App Switcher.app** to **Applications**, and grant **Accessibility** in **System Settings → Privacy & Security → Accessibility**.

Default shortcut: **Alt + `** (Windows) / **Option + `** (macOS). Change shortcut, theme, language (`English` / `简体中文`), or launch-at-login from the tray/menu-bar menu.

> Windows builds are unsigned; macOS builds are ad-hoc signed (not notarized). All state stays local.

## What makes it different

- **More than open windows:** Three focused tabs in one list — **Open** (all desktops/Spaces in MRU order), **Recent** (reopen recently closed apps), and **Tray / Menu Bar** (reach background apps without hunting corner icons).
- **Windows handheld & controller support:** Built-in Xbox / XInput gamepad navigation for Windows handhelds (ROG Ally, Legion Go, etc.) and controllers — D-pad/stick to move, **A** open, **B** close, **Y** pin, **X** close/remove.
- **One workflow across Windows & macOS (< 1 MB on macOS):** Native WinForms/Win32 on Windows and SwiftUI/AppKit on macOS (universal ZIP under 1 MB, no Electron) with matching tabs and shortcuts.
- **Keyboard-first, themed & localized:** Instant title/process search, `1…9` quick jump, pin/close/force quit, Light/Dark/System themes (+ High Contrast on Windows, Midnight on macOS), auto-updates, and English / 简体中文 UI.

## Shortcuts

| Keys | Action |
| --- | --- |
| ``Alt + ` `` / ``Option + ` `` | Open or close switcher |
| `Up` / `Down` / Scroll | Select item |
| `Left` / `Right` | Switch tabs (**Open**, **Recent**, **Tray / Menu Bar**) |
| `Enter` / `Space` / Click | Switch to or launch |
| `1…9` (`Ctrl` / `Cmd` + `1…9` in search) | Quick-open top 9 |
| `S` (or `Cmd + F` on macOS) | Search current tab |
| `P` | Pin / unpin |
| `C` | Close window, close tray app (Windows), or remove Recent entry |
| `Q` | Force quit running app (with confirmation) |
| `F2` | Shortcut setup |
| Right-click (`Shift + F10` on Windows) | Row context menu |

## Developing

Build from source, run tests, or contribute: [CONTRIBUTING.md](CONTRIBUTING.md) · [macOS guide](macos/README.md)

---

[Architecture](docs/DESIGN.md) · [UI Vocabulary](docs/UI-VOCABULARY.md) · [Releases](docs/RELEASING.md) · [Changelog](CHANGELOG.md) · [License](LICENSE)
