# LiteFinder 轻寻

**轻量、免安装、macOS 风格的 Windows 文件工作区管理器。**

[![Build](https://github.com/somewhater/litefinder/actions/workflows/build.yml/badge.svg)](https://github.com/somewhater/litefinder/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/somewhater/litefinder?style=flat-square)](https://github.com/somewhater/litefinder/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D4.svg)](#系统要求)
[![.NET](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4.svg)](#从源码构建)

[English](README.md) · **中文**

![LiteFinder 主界面](screenshots/preview.png)

轻寻只有一个约 250 KB 的 `.exe`，不需要安装程序，不使用 Electron/WebView，也没有第三方运行时依赖。界面完全用 GDI+ 自绘：左侧工作区、右侧文件列表、中英双语、原生文件操作和可靠的托盘入口。

## 下载

从 **[GitHub Releases](https://github.com/somewhater/litefinder/releases)** 获取最新便携版。

```text
LiteFinder-v2.0.0.zip
  LiteFinder.exe
  README.md
  README.zh-CN.md
  LICENSE
  screenshots/
  SHA256SUMS.txt
```

## 亮点

| | |
| --- | --- |
| **免安装** | 单个 exe，无安装器、无 DLL、无第三方运行时。 |
| **中英双语** | 默认英文；右上角 `中 / EN` 随时切换并记住选择。 |
| **工作区** | 左侧保存常用文件夹，快速切换。 |
| **原生操作** | Windows 文件剪贴板、回收站、属性、打开方式、PowerShell。 |
| **精致界面** | 无边框 macOS 风格、自绘菜单、快捷键面板、高 DPI 适配。 |
| **托盘** | 关闭后收进任务栏上方悬浮图标，不留下关不掉的任务栏图标。 |
| **单实例** | 再次启动或点固定任务栏图标，会唤醒并置顶已运行窗口。 |

## 截图

| 主界面 | 右键菜单 |
| --- | --- |
| ![主界面](screenshots/preview.png) | ![右键菜单](screenshots/context-menu.png) |

| 快捷键面板 | 首次启动 |
| --- | --- |
| ![快捷键](screenshots/shortcuts.png) | ![欢迎页](screenshots/welcome.png) |

> 所有截图使用虚拟演示目录，不含真实路径或个人文件名。

## 功能

- **工作区**：系统文件夹选择器、多选、左侧切换、右键移除。
- **地址栏**：单击编辑跳转；输入左侧没有的路径并回车会自动加入工作区；一键复制当前路径。
- **文件列表**：名称 / 修改日期 / 类型 / 大小，表头排序，`Ctrl`/`Shift` 多选，双击打开。
- **剪贴板**：真实 Windows 文件剪贴板，可与资源管理器和其他程序互相粘贴。
- **安全删除**：每次放入回收站前都会先确认。
- **右键菜单**：打开、打开方式、在资源管理器中显示、PowerShell、剪切、复制、删除、重命名、属性、复制路径、刷新。
- **快捷键**：`Ctrl+O`、`Ctrl+L`、`Alt+←/→`、`Ctrl+C/X/V`、`Delete`、`F2`、`F5`、`Ctrl+A`、`Esc`。
- **语言**：菜单、对话框、提示、状态栏、日期和文件类型全部本地化，并持久化选择。
- **开机自启**：可选，登录后安静地启动到托盘。
- **持久化**：工作区、当前路径、窗口位置大小、排序、隐藏文件、自启、语言。

## 系统要求

- Windows 10 或 Windows 11
- .NET Framework 4.8（当前 Windows 自带）
- 不需要管理员权限

## 安装

1. 从 [Releases](https://github.com/somewhater/litefinder/releases) 下载最新的 `LiteFinder-v*.zip`。
2. 解压到任意目录。
3. 运行 `LiteFinder.exe`。

配置写入：

```text
%LOCALAPPDATA%\LiteFinder\config.json
```

配置目录和文件会标记为隐藏，不会在 exe 旁边生成 json。

## 从源码构建

要求：Windows、PowerShell 5+、.NET Framework 4.8；不需要 Visual Studio。

```powershell
git clone https://github.com/somewhater/litefinder.git
cd litefinder
.\build.ps1
```

使用 Windows 自带的 .NET Framework C# 编译器，生成 `LiteFinder.exe`。

本地打包：

```powershell
.\package.ps1 -Version 2.0.0
```

生成 `dist/LiteFinder-v2.0.0.zip` 和 SHA-256 校验文件。

## 目录结构

```text
src/                  C# 源码（WinForms + GDI+）
assets/               内嵌图标与 PNG
screenshots/          文档截图（虚拟数据）
docs/ARCHITECTURE.md  设计与内部实现
build.ps1             单文件构建
package.ps1           便携版打包
.github/workflows/    CI 与 tag 自动发布
CHANGELOG.md          版本历史
CONTRIBUTING.md       开发指南
SECURITY.md           安全与隐私说明
```

## 架构

轻寻只使用 Windows 自带技术栈：

- 无边框 WinForms + GDI+ 自绘
- 每显示器 DPI 感知与 DPI 缩放布局
- `SHFileOperation` 复制/移动/回收站
- 原生 `CF_HDROP` 文件剪贴板
- Win32 P/Invoke 单实例唤醒与前台置顶
- `L10n` 中英文字符串
- 原子写入的隐藏 JSON 配置

详见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。

## 版本

- `main`：开发主线
- `release/2.0`：2.0 稳定分支
- `v2.0.0`：发布 tag

推送 `v*` tag 时，`.github/workflows/release.yml` 会自动构建并发布 Release。

## 贡献

欢迎提交 issue 和 PR。请先阅读 [CONTRIBUTING.md](CONTRIBUTING.md)。

## 安全与隐私

无遥测、无分析、无网络请求；所有文件操作都在本地。请在 issue 中移除个人路径和截图。报告安全问题见 [SECURITY.md](SECURITY.md)。

## 许可证

[MIT](LICENSE) © LiteFinder contributors。

---

如果轻寻对你有用，欢迎点一个 Star。