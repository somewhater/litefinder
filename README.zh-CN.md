# LiteFinder 轻寻

**轻量、免安装、macOS 风格的 Windows 文件工作区管理器。**

[![Build](https://github.com/somewhater/litefinder/actions/workflows/build.yml/badge.svg)](https://github.com/somewhater/litefinder/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/somewhater/litefinder?style=flat-square)](https://github.com/somewhater/litefinder/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

[English](README.md) · **中文**

![轻寻](screenshots/preview.png)

## 为什么要做轻寻

Windows 资源管理器适合临时看一眼，但每天在多个文件夹之间来回操作就很累：

- 桌面上会堆出很多资源管理器窗口。
- 资源管理器把标签放在顶部，在多个文件夹/窗口之间切换并不顺手。
- 关闭一个窗口后，当前路径就丢了。
- 下次再打开一个很深的目录，又得从头一层层点进去。
- 每天都在重复这些动作，时间和精力都浪费在找路上。

轻寻把这些收进一个窗口：左侧是长期保存的工作区，右侧是文件列表；关掉再打开，仍然回到上次的路径。

## 它解决什么

- **侧边栏工作区**：常用文件夹永久保存，一键切换。
- **记住位置**：关闭再打开，回到上次路径。
- **地址栏**：单击编辑；输入路径回车即可跳转，左侧没有的路径会自动加入工作区。
- **Windows 原生操作**：真实剪贴板、回收站（先确认）、重命名、属性、打开方式、在资源管理器中显示、在 Windows PowerShell 中打开、在终端中打开（Windows Terminal + PowerShell 7；Windows Terminal 不能从当前进程接窗口时改用 PowerShell 控制台）。
- **一个窗口，不堆窗口**：围绕工作区操作，不再开一堆资源管理器。
- **托盘和任务栏**：关闭后收进右下角悬浮图标；再次启动或点固定任务栏图标会唤醒并置顶窗口。
- **多屏安全**：在所在屏幕上最大化，不会跑到屏幕外；托盘菜单紧贴悬浮图标弹出。
- **坏路径不卡死**：离线网络共享或断开的驱动器不会拖住窗口。
- **版本号**：左下角显示当前版本，点它打开发布页。
- **便携、双语**：单个 `LiteFinder.exe`，默认英文，右上角 `中 / EN` 随时切换。
- **轻量**：GDI+ 自绘界面，无安装器、无 Electron/WebView、无第三方运行时。

## 下载

从 **[GitHub Releases](https://github.com/somewhater/litefinder/releases)** 获取便携版。

```text
LiteFinder-v2.1.5.zip
  LiteFinder.exe
  README.md / README.zh-CN.md
  LICENSE
  SHA256SUMS.txt
```

配置位于 `%LOCALAPPDATA%\LiteFinder\config.json`，不会写在 exe 旁边。

## 构建

```powershell
.\build.ps1
```

需要 Windows、.NET Framework 4.8、PowerShell；不需要 Visual Studio。打包用 `.\package.ps1 -Version 2.1.5`。

## 更多

- [架构说明](docs/ARCHITECTURE.md)
- [更新日志](CHANGELOG.md)
- [贡献指南](CONTRIBUTING.md)
- [安全与隐私](SECURITY.md)

所有截图都使用虚拟演示目录，不含真实路径。

## 许可证

[MIT](LICENSE)