<div align="center">

# Vertical App Switcher

**Windows 和 macOS 原生 Alt+Tab 替代工具 — 在一个竖向列表中跨桌面切换已打开窗口、重开最近应用、直达托盘/菜单栏应用。**

<p>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square" alt="Windows 10 和 11">
  <img src="https://img.shields.io/badge/macOS-13%2B-333333?style=flat-square" alt="macOS 13 或更高版本">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0--only-blue?style=flat-square" alt="GPL-3.0-only"></a>
</p>

[English](README.md) · **简体中文**

[安装](#安装) · [差异与亮点](#差异与亮点) · [快捷键](#快捷键) · [参与开发](#参与开发) · [网站](https://otter.ness001.top/vertical-app-switcher/)

</div>

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/assets/windows-switcher.zh-CN.png" alt="Windows 切换器显示打开、最近和托盘三个标签页，列出了 Visual Studio Code、Windows PowerShell、已最小化的记事本、位于其他桌面的 Microsoft Edge 和文件资源管理器。" width="360"><br>
      <sub><b>Windows 10 / 11</b></sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/assets/macos-switcher.png" alt="macOS 切换器分别列出了终端、Safari 和访达窗口。" width="360"><br>
      <sub><b>macOS 13+</b></sub>
    </td>
  </tr>
</table>

## 安装

从 [GitHub Releases](https://github.com/ness001/vertical-app-switcher/releases) 下载：

- **Windows：** 解压 `win-x64` 或 `win-arm64` ZIP，运行 `VerticalAppSwitcher.exe`。
- **macOS：** 解压 `osx-universal` ZIP（不到 1 MB），将 **Vertical App Switcher.app** 移至**应用程序**，并在**系统设置 → 隐私与安全性 → 辅助功能**中授权。

默认快捷键：**Alt + `**（Windows）/ **Option + `**（macOS）。可在托盘或菜单栏菜单中更改快捷键、主题、语言（`English` / `简体中文`）和开机自启。

> Windows 包未签名；macOS 包为临时签名（未公证）。所有状态仅保存在本地。

## 差异与亮点

- **不止切换已打开窗口：** 三标签合一 — **打开**（跨桌面/空间，按最近使用排序）、**最近**（一键重开刚关闭的应用）与 **托盘 / 菜单栏**（直达后台应用，无需鼠标去点角落小图标）。
- **Windows 掌机与手柄原生支持：** 支持 ROG Ally、Legion Go 等 Windows 掌机及 Xbox / XInput 手柄——方向键/摇杆移动，**A** 打开，**B** 关闭列表，**Y** 固定，**X** 关闭/移除。
- **双平台统一心智（macOS 不到 1 MB）：** Windows 使用 WinForms/Win32，macOS 使用 SwiftUI/AppKit（通用安装包不到 1 MB，无 Electron），双端保持一致的标签页与快捷键体验。
- **键盘优先、主题与多语言：** 标题/进程名即时搜索、`1…9` 快速跳转、固定/关闭/强制退出，支持浅色/深色/跟随系统（Windows 支持高对比度，macOS 支持午夜主题），内置自动更新与 English / 简体中文界面。

## 快捷键

| 按键 | 作用 |
| --- | --- |
| ``Alt + ` `` / ``Option + ` `` | 打开或关闭切换器 |
| `Up` / `Down` / 滚动 | 选择项目 |
| `Left` / `Right` | 切换标签页（**打开**、**最近**、**托盘 / 菜单栏**） |
| `Enter` / `Space` / 单击 | 切换或启动 |
| `1…9`（搜索时 `Ctrl` / `Cmd` + `1…9`） | 快速打开前 9 项 |
| `S`（macOS 支持 `Cmd + F`） | 搜索当前标签页 |
| `P` | 固定 / 取消固定 |
| `C` | 关闭窗口、关闭托盘应用（Windows）或移除最近记录 |
| `Q` | 确认后强制退出运行中应用 |
| `F2` | 快捷键设置 |
| 右键（Windows 支持 `Shift + F10`） | 行操作菜单 |

## 参与开发

从源码构建、运行测试或参与贡献：[CONTRIBUTING.md](CONTRIBUTING.md) · [macOS 指南](macos/README.md)

---

[架构](docs/DESIGN.md) · [界面术语](docs/UI-VOCABULARY.md) · [发布流程](docs/RELEASING.md) · [更新日志](CHANGELOG.md) · [许可证](LICENSE)
