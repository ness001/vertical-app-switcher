# Vertical App Switcher

Switch windows, reopen recent apps, and launch pinned apps from one vertical list on **Windows** and **macOS**.

<p>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/macOS-13%2B-333333?style=flat-square" alt="macOS 13 or newer">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0--only-blue?style=flat-square" alt="GPL-3.0-only"></a>
</p>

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

Download from [GitHub Releases](https://github.com/ness001/vertical-app-switcher/releases):

- **Windows:** Download the `win-x64` or `win-arm64` ZIP, extract it, and run `VerticalAppSwitcher.exe`.
- **macOS:** Download the `osx-universal` ZIP, move **Vertical App Switcher.app** to **Applications**, open it, and grant **Accessibility** permission in **System Settings → Privacy & Security → Accessibility**.

Both versions include automatic update checks and keep all data local.

## How to use

Press **Ctrl + Backtick** (Windows) or **Control + Backtick** (macOS) to open or close the switcher. Right-click the tray / menu-bar icon to change the shortcut, theme (macOS), or launch at login.

| Keys | Action |
| --- | --- |
| `Up` / `Down` / Scroll | Select a window or app |
| `Left` / `Right` | Switch tabs (**Open**, **Pinned**, **Recent**, **Tray / Menu Bar**, **Desktops / Spaces**) |
| `Enter` / `Space` / Click | Switch to or launch |
| `Ctrl` / `Cmd` + `1…9` | Quick-open top 9 results |
| `S` (or `Cmd + F` on macOS) | Search the current tab |
| `P` | Pin or unpin |
| `D` (`Q` to quit app on macOS) | Close window or remove Recent entry |
| Right-click | Row actions (including Force-stop / Force quit) |

*Windows also supports Xbox/XInput controllers (D-pad/stick, **A** open, **B** close overlay, **Y** pin, **X** close window).*

---

[macOS guide](macos/README.md) · [Architecture](docs/DESIGN.md) · [Contributing](CONTRIBUTING.md) · [Releases](docs/RELEASING.md) · [Changelog](CHANGELOG.md) · [License (GPL-3.0-only)](LICENSE)
