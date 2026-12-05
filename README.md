# CursorWpf

CursorWpf 是一个以 **WPF** 为主的桌面应用与控件库仓库，当前版本 **1.0.2**（以 `Build/version.txt` 为准）。

仓库包含一个可复用的 WPF 控件库、一个 IDE 风格桌面应用、一个 AyuUI 控件库 Gallery，以及对应的安装包工程和 CI 流水线。

## 仓库包含

| 项目 | 目标框架 | 作用 |
| --- | --- | --- |
| [`AyuUI.Controll`](AyuUI.Controll/README.md) | `net48` / `net6.0-windows` / `net8.0-windows` | 可复用 WPF 控件库：窗口、导航、状态反馈、布局、图表、开发者工具、IoC/消息总线/MVVM 与通用 Helpers |
| [`JDCloudChat`](JDCloudChat/README.md) | `net48` | AyuUI 控件库 Gallery 宿主，内置 26 个可交互示例，提供 Sample / Xaml / CSharp 三种查看方式 |
| `CursorWpf.App` | `net48` | IDE 风格桌面工作区原型：自定义标题栏、明暗主题、本地文件/文件夹打开与保存、图片预览、中英文切换命令基础、用户信息与 AI 聊天本地 UI 演示 |
| `CursorWpf.MSI` / `JDCloudChat.MSI` | WiX 5 | 两个应用的 Windows Installer 工程 |
| `Installer` | Inno Setup 6 | EXE 安装程序脚本 |

> `CursorWpf.App` 中的 AI 聊天是本地 UI 演示：未配置模型服务端点，也不会把模拟回复伪装成真实远程服务。

## 功能概览

- **AyuUI.Controll**：窗口外壳、导航与状态、布局容器、数据可视化、CodeViewer / Markdown / 图片预览、IoC、消息总线、MVVM 与常用 Helpers，完整清单见控件库文档。
- **JDCloudChat Gallery**：左侧按名称搜索，`Custom` / `Basic` 分类切换，右侧实时示例、真实模板 XAML、对应 C# 用法三段式查看。
- **CursorWpf.App**：三栏 IDE 工作区、明暗主题、本地文件/文件夹打开与保存、图片预览、中英文切换命令基础和帮助文档。
- **工程化**：本地一键构建、NuGet 打包、Inno Setup EXE、WiX MSI、GitHub Actions CI/Release。

## 环境要求

- Windows 10/11
- Visual Studio 2022（推荐）；Visual Studio 2019 仅用于构建 `net48` 应用
- .NET Framework 4.8 Developer Pack / Targeting Pack
- .NET 8 SDK（构建 `AyuUI.Controll` 的 `net8.0-windows` 目标与 MSI）
- 可选：Inno Setup 6（生成 EXE 安装包）
- MSI 使用工程内的 `WixToolset.Sdk/5.0.2`，构建时自动还原，无需单独安装 WiX

## 快速开始

1. 使用 Visual Studio 打开 `CursorWpf.sln`。
2. 选择入口：
   - 查看 AyuUI 控件库示例：按 [JDCloudChat/README.md](JDCloudChat/README.md) 的「运行」操作；
   - 查看 IDE 风格主应用：将 `CursorWpf.App` 设为启动项目，按 `F5` 运行。

## 文档导航

| 文档 | 负责内容 | 不负责内容 |
| --- | --- | --- |
| 本文件 | 仓库总览、项目组成、环境要求、构建/打包、CI 与发布 | 控件 API、Gallery 操作细节 |
| [`AyuUI.Controll/README.md`](AyuUI.Controll/README.md) | 控件库定位、安装引用、主题接入、各控件属性/API、IoC/消息总线/MVVM/Helpers、库级排障 | 仓库构建、安装包、Gallery 页面操作 |
| [`JDCloudChat/README.md`](JDCloudChat/README.md) | Gallery 运行、界面交互、26 个示例的功能与操作、新增示例步骤 | 控件属性表与完整 API 用法 |
| [`Docs/`](Docs/) | 需求、系统架构、功能使用手册、编译部署、MSI 构建、更新日志等详细文档 | — |

## 仓库结构

```text
CursorWpf.sln
├─ AyuUI.Controll/          控件库（多目标框架）
├─ JDCloudChat/             AyuUI Gallery 演示应用（net48）
├─ CursorWpf.App/           IDE 风格桌面应用（net48）
├─ CursorWpf.MSI/           CursorWpf 的 WiX 5 安装工程
├─ JDCloudChat.MSI/         JDCloudChat 的 WiX 5 安装工程
├─ Installer/               Inno Setup 安装脚本
├─ Build/                   version.txt、build.bat、legacy WPF 构建兼容目标
├─ Docs/                    需求、架构、使用、编译部署、MSI、更新日志
├─ .github/workflows/       CI 与 Release 工作流
└─ Release/                 构建产物输出目录
```

## 构建与打包

本机一键构建：

```powershell
Build\build.bat
```

脚本读取 `Build/version.txt`，依次完成：

1. 以 Release 构建 `CursorWpf.App`，暂存 `Publish`；
2. 生成 `CursorWpf_V<version>.zip`，按需生成 `.exe`（Inno Setup 6）和 `.msi`（WiX 5）；
3. 打包 `AyuUI.Controll.<packageVersion>.nupkg`（包版本取控件库 csproj 的 `<Version>`）；
4. 将 nupkg 安装到 `JDCloudChat` 的临时还原目录并构建/发布；
5. 生成 `JDCloudChat_V<version>.zip`，按需生成 `.exe` 和 `.msi`。

产物统一位于 `Release/`。版本号约定为 `X.Y.Z`，发布文件名形如 `CursorWpf_V1.0.2.zip`；`AyuUI.Controll` 的 NuGet 版本独立维护。

## CI 与发布

工作流：[`.github/workflows/release-assets.yml`](.github/workflows/release-assets.yml)

- 推送到 `main` 或提交 PR：在 `windows-2022` 上构建并产出 ZIP 工件；
- 推送 `v*` 或 `RELEASE-*` 标签：构建并发布 ZIP、EXE、MSI 与 NuGet 包到 GitHub Release；
- 支持手动 `workflow_dispatch`，可指定发布标签；
- 标签发布时会校验标签与 `Build/version.txt` 一致，发布前请先更新版本文件。

## 相关文档

- 控件库 API 与用法：[AyuUI.Controll/README.md](AyuUI.Controll/README.md)
- Gallery 示例与交互：[JDCloudChat/README.md](JDCloudChat/README.md)
- 需求/架构/部署/安装包：[Docs/](Docs/)
- 许可证：[LICENSE](LICENSE)
