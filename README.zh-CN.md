<div align="center">

# Vertical App Switcher

**在 Windows 和 macOS 上，通过一个竖向列表切换所有桌面上的已打开窗口、重新打开最近关闭的应用，以及访问托盘或菜单栏应用。**

这款轻量窗口切换器分别使用 Windows 原生技术（WinForms + Win32）和 macOS 原生技术（SwiftUI + AppKit）开发。应用状态保存在本机，并支持自动检查更新。**Windows 支持 Xbox 及其他 XInput 手柄。**

<p>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square" alt="Windows 10 和 11">
  <img src="https://img.shields.io/badge/macOS-13%2B-333333?style=flat-square" alt="macOS 13 或更高版本">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL--3.0--only-blue?style=flat-square" alt="GPL-3.0-only"></a>
</p>

[English](README.md) · **简体中文**

[安装](#安装) · [功能](#功能) · [使用方法](#使用方法) · [参与开发](#参与开发) · [网站](https://ness001.github.io/vertical-app-switcher/)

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

从 [GitHub Releases](https://github.com/ness001/vertical-app-switcher/releases) 下载最新版本：

- **Windows：** 下载 `win-x64` 或 `win-arm64` ZIP 文件，解压后运行 `VerticalAppSwitcher.exe`。无需另外安装 .NET 运行时，也不需要管理员权限。
- **macOS：** 下载 `osx-universal` ZIP 文件，把 **Vertical App Switcher.app** 移到**应用程序**文件夹并打开，然后在**系统设置 → 隐私与安全性 → 辅助功能**中授权。

在设置界面选择并保存快捷键，然后按下快捷键打开列表并选择窗口。两个版本都会自动检查更新。Windows 安装包未签名；macOS 安装包使用临时签名，未经过公证。如果首次启动时系统弹出提示，请遵循所在组织的安全策略。

## 功能

### 三个专用视图

两个平台都有**打开**和**最近**标签页；Windows 另有**托盘**，macOS 另有**菜单栏**。**打开**按最近使用顺序平铺显示所有桌面/空间上的当前打开窗口，并在其他桌面/空间的条目上显示**其他桌面** / **其他空间**徽章；已关闭的窗口会立即移出**打开**。在 Windows 上，文件资源管理器条目还会显示可用的文件夹路径。

### 键盘操作与搜索

按窗口标题、应用名或进程名筛选当前标签页。按 `1…9` 可直接打开前九项；搜索时使用 `Ctrl` 或 `Cmd` 加 `1…9`。也可以用键盘固定应用、关闭窗口或强制退出应用。

### 浅色和深色主题

- **Windows：** 在托盘的**主题**菜单或设置窗口中选择**深色**、**浅色**或**跟随系统**。支持自动适配 Windows 高对比度设置。
- **macOS：** 在菜单栏的**外观**子菜单中选择**跟随系统**、**浅色**、**深色**或**午夜**。

## 使用方法

以下操作以当前源码为准。请参阅已安装版本的[发布说明](https://github.com/ness001/vertical-app-switcher/releases/latest)。

当前默认快捷键是 **Alt + 反引号键**（Windows）或 **Option (Alt) + 反引号键**（macOS），可打开或关闭切换器。已保存的快捷键优先。打开托盘或菜单栏菜单，可以更改快捷键、切换主题，或设置登录时启动。

在托盘或菜单栏菜单中打开 **Language**（**语言**），选择**跟随系统**、**English** 或**简体中文**。Windows 会立即应用新语言，无需重启；macOS 会自动重启。在 macOS 上从不支持语言切换的版本升级时，请从 GitHub Releases 手动安装首个支持语言切换的版本；旧更新程序无法读取新版应用包的目录结构。

| 按键或操作 | 作用 |
| --- | --- |
| `Up` / `Down` / 滚动 | 选择窗口或应用 |
| `Left` / `Right` | 切换标签页 |
| `Enter` / `Space` / 单击 | 切换到选中项或启动应用 |
| `1…9`（搜索时用 `Ctrl` / `Cmd` + `1…9`） | 快速打开前九项 |
| `S`（macOS 也支持 `Cmd + F`） | 搜索当前标签页 |
| `P` | 固定或取消固定 |
| `C` | 关闭窗口或移除已关闭的最近记录；在 Windows 上也可关闭托盘应用 |
| `Q` | 确认后强制退出选中的运行中应用；可能丢失未保存的内容 |
| `F2` | 打开快捷键设置 |
| 右键单击（Windows 也支持 `Shift + F10`） | 显示选中行的操作，包括关闭和强制退出 |

*Windows 还支持 Xbox/XInput 手柄：使用方向键或摇杆选择，按 **A** 打开，按 **B** 关闭切换器，按 **Y** 固定，按 **X** 关闭窗口或托盘应用，或移除最近记录。*

## 参与开发

如需从源码构建、运行测试或参与贡献，请参阅 [CONTRIBUTING.md](CONTRIBUTING.md) 和 [macOS 指南](macos/README.md)。

---

[架构](docs/DESIGN.md) · [界面术语](docs/UI-VOCABULARY.md) · [发布流程](docs/RELEASING.md) · [更新日志](CHANGELOG.md) · [许可证（GPL-3.0-only）](LICENSE)
