# LiteFinder 轻寻

一个轻量、免安装、macOS 风格的 Windows 文件工作区管理器。

[English](README.md) | **中文**

![LiteFinder 预览](screenshots/preview.png)

轻寻只有一个约 250 KB 的 `.exe`，不需要安装程序，不使用 Electron/WebView，也没有第三方运行时依赖。界面完全用 GDI+ 自绘；左侧保存常用工作区，右侧是文件列表，支持 Windows 原生文件操作，关闭后可收进右下角托盘。

## 功能

- **免安装单文件**：双击 `LiteFinder.exe` 即可运行；配置写入当前用户的隐藏目录，不会在 exe 旁边生成 json。
- **中英双语**：默认英文；右上角 `中 / EN` 可随时切换并记住选择。
- **工作区**：用系统文件夹选择器添加多个文件夹，左侧切换，右键可移除。
- **地址栏**：单击编辑并跳转；输入一个左侧没有的路径并回车，会自动加入工作区。右侧按钮复制当前路径。
- **文件列表**：名称、修改日期、类型、大小四列；点击表头排序；`Ctrl/Shift` 多选；双击打开。
- **原生文件操作**：系统剪贴板剪切/复制/粘贴，删除到回收站（先确认），重命名、属性、打开方式、在资源管理器中显示、在 PowerShell 中打开。
- **自绘右键菜单**：macOS/Windows 混合风格，带图标和快捷键提示，同时保持 Windows 资源管理器操作语义。
- **快捷键面板**：地址栏与窗口按钮之间的 `?` 按钮可打开完整快捷键列表。
- **托盘行为**：关闭窗口后隐藏到任务栏上方的右下角悬浮托盘图标。左键恢复，右键只有「打开轻寻 / 退出轻寻」。隐藏后任务栏按钮消失，不会留下关不掉的图标。
- **固定任务栏**：再次启动或点击已固定的任务栏图标，会唤醒并置顶已运行的窗口，而不是另起进程。
- **开机自启**：可选；启动时隐藏到托盘。
- **记住一切**：工作区、当前目录、窗口位置和大小、排序、隐藏文件、自启状态、语言都会保存。

## 截图

| | |
| --- | --- |
| ![主界面](screenshots/preview.png) | ![右键菜单](screenshots/context-menu.png) |
| ![快捷键](screenshots/shortcuts.png) | ![欢迎页](screenshots/welcome.png) |

所有截图使用虚拟演示目录，不包含真实路径或个人文件名。

## 运行

下载 release，或者从源码构建：

```powershell
cd litefinder
.\build.ps1
.\LiteFinder.exe
```

要求：Windows 10/11，带 .NET Framework 4.8（当前 Windows 自带）。构建脚本使用 Windows 自带的 .NET Framework C# 编译器，不需要 Visual Studio。

配置文件位置：

```text
%LOCALAPPDATA%\LiteFinder\config.json
```

文件夹和文件会标记为隐藏。设置 `LITEFINDER_DATA_DIR` 可使用自定义数据目录（便于测试）。

## 快捷键

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl+O` | 打开工作区 |
| `Ctrl+L` | 编辑地址栏 |
| `Alt+←` | 后退 |
| `Alt+→` | 前进 |
| `Enter` / 双击 | 打开文件或文件夹 |
| `Ctrl+C` | 复制选中项；无选中时复制当前路径 |
| `Ctrl+X` | 剪切选中项 |
| `Ctrl+V` | 粘贴 |
| `Delete` | 移到回收站（先确认） |
| `F2` | 重命名 |
| `F5` | 刷新 |
| `Ctrl+A` | 全选 |
| `Esc` | 取消编辑 / 关闭快捷键面板 |

## 构建

- 源码：`src/*.cs`（C# 5，.NET Framework 4.8）
- 资源：`assets/app.ico`、`assets/app.png`
- 构建：`build.ps1`
- 产物：`LiteFinder.exe`

```powershell
.\build.ps1
```

项目刻意不引入第三方库；图标和界面资源都内嵌在 exe 中。

## 目录结构

```text
src/        C# 源码
assets/     程序图标与内嵌 PNG
screenshots/ 演示截图（虚拟数据）
build.ps1   单文件构建脚本
LICENSE     MIT
```

## 说明

- 轻寻是 Windows 应用，复制/移动/删除、属性、打开方式、资源管理器集成都走 Windows Shell API。
- 托盘入口使用任务栏上方常驻的悬浮图标，而不是依赖 Windows 11 通知区域的隐藏区，保证关闭后一定能找到。
- 出于稳定性和免安装考虑，右键菜单不加载第三方 Shell 扩展。
- 截图使用虚拟演示工作区。

## 许可证

MIT，见 [LICENSE](LICENSE)。