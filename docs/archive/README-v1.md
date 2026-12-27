# Jerry Workstation · Professional

用 Windows 桌面工作台把一次需求沟通整理成可复核的技术方案。第一版采用 C#、WinUI 3 和 SQLite，选型与导出可以离线进行。点击技术文档链接时才需要网络。

[验收计划](PLAN.md) · [Markdown 示例](docs/examples/技术选型方案%20-%20仓库管理系统.md) · [图标预览](docs/icons.png) · [性能记录](docs/Performance.md)

## 运行

在 Windows 11 x64 上打开 `artifacts/JerryWorkstation-win-x64/JerryWorkstation.exe`。使用压缩包时先完整解压，再运行目录中的 EXE。程序目录含 .NET、Windows App SDK、系统界面资源和 SQLite 本机库，请保留整个目录。

![Jerry Workstation 实机界面](docs/workstation.jpg)

## 进行一次选型

1. 直接使用首次启动的「仓库管理系统」示例，或按 **Ctrl+N**。在左侧编辑项目名称、预计人数和需求开关。业务说明会写进文档，推荐规则只读取结构化条件。
2. 打开「离线操作」，当前 Web 方案会出现 IndexedDB 暂存提示。点左下角的「应用推荐方案」查看差异并确认。再打开「手机访问」，观察 Windows 专用客户端与手机要求之间的冲突。
3. 点击架构节点，在右侧更换技术、阅读依据与限制。改动需求会刷新检查结果，并保留人工选择。播放键演示业务请求和读写路径，缩放百分比可重置画布。
4. 点画布下方的检查摘要，逐条核对风险和上线前的验证事项。当前规则覆盖四层、13 种常用技术，适用于初步沟通。实际许可、并发能力、硬件与环境适配仍需按项目验证。
5. **Ctrl+S** 保存项目，**Ctrl+O** 打开本地列表。下次启动自动读取最近保存的项目。离开有改动的项目时会询问是否保存。
6. **Ctrl+E** 导出当前快照，默认生成 UTF-8 Markdown。名称相同会追加编号。文件含需求、Mermaid 架构图、技术资料链接、选型理由和验证清单。存在冲突时可返回修改或确认导出草案。导出和保存各自独立。

右上角的齿轮可修改导出目录、联系人邮箱、邮箱署名开关、透明效果和过渡动画。动画与透明效果同时遵循 Windows 设置。默认不在文档中署名。支持 Mermaid 的 Markdown 查看器可以显示流程图，普通文本编辑器仍可查看其余内容。

## 数据和目录

| 路径 | 用途 |
| --- | --- |
| `%LOCALAPPDATA%\JerryWorkstation\projects.sqlite3` | 本地项目库。关闭应用后可复制此文件备份 |
| `%LOCALAPPDATA%\JerryWorkstation\settings.json` | 每个 Windows 用户独立的明文偏好设置，包含可选邮箱 |
| Windows「文档」下的 `Jerry Workstation` | 默认 Markdown 导出目录 |
| `src/JerryWorkstation.App/` | 窗口布局、命令、选型交互和可选性能探针 |
| `src/JerryWorkstation.App/Controls/` | 架构画布、缩放、节点和数据流动效 |
| `src/JerryWorkstation.App/Services/` | 本地偏好、合成动画 |
| `src/JerryWorkstation.App/Assets/Icons/` | SVG 系列和七尺寸 ICO，延续 [开发笔记](https://luxoep.github.io/) 的品牌标记 |
| `src/JerryWorkstation.Core/` | 模型、技术目录、选型规则、Markdown 导出 |
| `src/JerryWorkstation.Storage/Sql/` | 独立 SQL 文件，随存储程序集嵌入 |
| `tests/` | 核心和存储两个可执行测试项目 |
| `tools/` | 图标构建、进程采样和渲染复验脚本 |

如需隔离试验，启动前在当前进程设置环境变量 `JERRY_WORKSTATION_HOME` 指向独立数据目录，再在偏好设置中选择试验导出目录。项目库和设置不随程序打包。自定义共享目录时请自行确认访问范围。

## 编译与验收

开发机需能编译 .NET 8 和 WinUI 3 的 Windows x64 项目。使用 Visual Studio 的 Windows 应用开发工具与 Windows SDK。首次还原需要访问 NuGet。打开 `JerryWorkstation.sln`，启动项目为 `JerryWorkstation.App`。也可在项目根目录执行以下 PowerShell 命令。

```powershell
dotnet build JerryWorkstation.sln -c Release
dotnet run --project tests/JerryWorkstation.Core.Tests -c Release --no-build
dotnet run --project tests/JerryWorkstation.Storage.Tests -c Release --no-build
dotnet run --project src/JerryWorkstation.App -c Debug
```

两个测试项目通过退出码报告结果。调试运行依赖本机 Windows App Runtime 1.8。自包含发布用以下命令，发布目标会检查编译后的 XAML 与 PRI 是否完整。更新已有发布目录前请关闭其中运行的程序。

```powershell
dotnet publish src/JerryWorkstation.App -c Release -r win-x64 --self-contained true -p:WindowsAppSDKSelfContained=true -p:DebugType=None -o ./artifacts/JerryWorkstation-win-x64 --nologo -v:minimal
.\tools\Test-Rendering.ps1
```

[性能记录](docs/Performance.md) 中给出了测量方法与限制。图标已随工程提供，日常编译无需 Node.js。重建图标时可按 [build.cjs](tools/Icons/build.cjs) 文件顶部说明执行。
