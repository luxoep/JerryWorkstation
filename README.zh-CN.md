# Jerry Workstation · Professional v2.5.0

[English](README.md) · **简体中文**

Jerry Workstation 是一款基于 C#、.NET 8、WinUI 3 与 SQLite 的 Windows 桌面工作台，适合现场梳理需求、设计架构和向客户演示方案。浅色悬浮导航可切换五个工作区，右侧的**全局购物车**支持自定义方案分组。所有选型、画布连线、多分组对比、部署拓扑与 Markdown 导出均可完全离线运行，仅在查阅或在线复核 [Jerry 开发笔记](https://luxoep.github.io/zh-Hans/docs/intro) 原文出处时需要联网。

[最新安装包入口](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.0) · [验收计划](PLAN.md) · [文档中心](docs/README.md) · [知识出处清单](docs/guides/Knowledge.md) · [MSIX 安装与升级说明](docs/guides/MSIX.md) · [性能记录](docs/guides/Performance.md) · [版本日志](releases/CHANGELOG.md)

## 获取 Professional v2.5.0

**Windows 11 x64 · 简体中文界面**。首次体验可[下载便携版 ZIP](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0-win-x64-portable.zip)，完整解压后启动 `JerryWorkstation.exe`。程序需使用同目录的运行时和资源文件。

| 版本 | 使用方式 |
| --- | --- |
| 便携版 2.5.0 | 无需管理员权限。若希望固定安装位置，可将 [Install-Portable.ps1](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/Install-Portable.ps1) 与 ZIP 放在同一目录运行，程序会安装到 `%LOCALAPPDATA%\Programs\JerryWorkstation` 并创建桌面和开始菜单快捷方式。 |
| MSIX 测试版 2.5.0.0 | 适合验证 Windows 包身份和升级。使用自签名证书，首次信任会影响本机所有用户。请先阅读[证书与安装指引](docs/guides/MSIX.md)。 |
| 源码包 | [下载源码 ZIP](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0-source.zip)，或克隆本仓库。 |

从 [GitHub Releases](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.0) 获取安装包、证书、安装脚本与[校验清单](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/SHA256SUMS.txt)。升级前保存项目并退出客户端。便携版与 MSIX 的数据目录独立，切换版本类型时请先备份。

v2.5.0 将所选两组及其左右顺序用于对比页、演示与 Markdown 摘要。画布撤销与重做会保护其他页面产生的购物车和部署改动。浅色悬浮导航使用独立亚克力材质，可随系统设置回退。

![Jerry Workstation 首页动态技术栈树与全局购物车](docs/assets/workstation.jpg)

## 从技术选型到方案汇报

新项目从空白购物车开始，已有项目可从本地数据库恢复。浏览推荐时，只有自己确认加入的组件才会进入当前分组。

1. **首页**的星光技术栈树分为 4 组，每组 8 项。悬停可预览适用方向，点击可查看笔记与出处。32 项技术对应 31 篇笔记，FastAPI 和 SQLite 共用同一篇文章。目录覆盖客户端、服务端、数据库、部署、工具及本地 AI、检索和工程桌面等使用场景。
2. **技术选型**支持搜索、按分类筛选或按需求查看候选。点击「在线核对出处」可比对原文标题和两处正文。未联网时仍可查阅本地摘要。
3. **全局购物车**可随时从右上角展开或收起，窄窗会自动折叠。可新建、改名、复制或删除最多 12 个分组，跨组移动或复制组件，查看项目需求和核对项，也可打开旧版 A/B 项目。
4. **架构画布**支持自由拖拽、滚轮或按钮缩放、自动排列、适应窗口、20 像素网格吸附、节点右键菜单与撤销重做。点击或拖动即可绘制有向贝塞尔连线，系统会阻止重复连线与自环。可在连线中部添加 `HTTPS / JSON` 等标注，对比页与 Mermaid 图会同步显示。当前分组最多保留 40 次画布操作。切换项目或分组会重新开始记录，撤销节点移动时保留在购物车中新增的组件。
5. **方案对比**允许任意选择两个分组，核对共用组件、各组独有组件、连接与部署位置差异。确认后可将左侧方案复制到右侧。选择另一列的分组会交换左右两列，保存项目时记录对比顺序。
6. **部署拓扑**按位置归类组件，显示跨区有向连线。可指定位置、批量应用建议位置或折叠部分区域。
7. **演示模式**按 F5 进入，支持讲解项目需求、展示各组架构与部署拓扑、查看知识出处和播放有向数据流动画。通过浮动翻页栏或方向键、空格翻页，按 Esc 返回编辑界面。

![Jerry Workstation 专业架构画布（连线标注与全局购物车）](docs/assets/canvas.jpg)

![Jerry Workstation 只读演示模式（自定义分组幻灯片）](docs/assets/presentation.jpg)

## 快捷键、导出与联系作者

- **Ctrl+N** 新建 · **Ctrl+O** 打开 · **Ctrl+S** 保存 · **Ctrl+E** 导出 Markdown · **F5** 演示模式 · **Ctrl+Z / Ctrl+Y** 画布撤销/重做。
- 右上角齿轮打开「偏好设置」，可查看当前版本号（`v2.5.0`）、一键同步开始菜单与桌面快捷方式、配置导出目录、本机联系人邮箱（存储在本机偏好设置中）、是否在文末 `## 联系作者` 署名，以及亚克力毛玻璃与过渡动画开关（同时遵循 Windows 辅助功能设置）。
- **动态图标与系统托盘**　桌面快捷方式、开始菜单、Windows 任务栏、右下角系统托盘状态栏、窗口标题栏、应用底部状态栏、首页树根与演示模式共用同源 `J>` 品牌标志。系统托盘通知全部通过后台串行队列执行。

默认项目库为便携版的 `%LOCALAPPDATA%\JerryWorkstation\projects.sqlite3` 或 MSIX 的 `%LOCALAPPDATA%\Packages\<包系列名称>\LocalState\projects.sqlite3`。导出默认写入 Windows 文档下的 `Jerry Workstation`。分享文件前检查文末是否附带邮箱。

## 项目结构

```text
JerryWorkstation/
├── releases/                 # 发布记录与本机构建结果，二进制下载见 GitHub Releases
│   ├── v2.0.0/               # 历史归档版本
│   ├── v2.1.0/               # 历史归档版本
│   ├── v2.2.0/               # 历史归档版本
│   ├── v2.3.0/               # 历史归档版本
│   ├── v2.4.0/               # 历史归档版本
│   └── v2.5.0/               # 当前最新版（installer / portable / source）
├── docs/                     # 分层文档中心（详见 docs/README.md）
│   ├── guides/               # Knowledge.md、MSIX.md、Performance.md
│   ├── examples/             # Professional-CustomGroups.md（自定义分组示例）与 Professional-AB.md
│   ├── assets/               # 实机预览图与图标表
│   ├── measurements/         # 各版本性能基准原始 JSON（含 v2.5.0）
│   └── archive/              # v1 历史文档与示例归档
├── src/                      # 应用、核心与 SQLite 存储源码
├── tests/                    # 4 个独立测试项目（Core / Storage / Studio / Knowledge）
├── packaging/                # MSIX 清单模板
├── tools/                    # Release.ps1 一键发布、MSIX 签名校验、渲染基准与图标脚本
├── version.json              # 版本配置（2.5.0 / 2.5.0.0）
├── Directory.Build.props     # 统一注入 .NET 程序集版本号
├── PLAN.md                   # 全阶段研发与验收进度总表
└── artifacts/                # （.gitignore）本地临时发布缓存
```

## 编译、测试与一键版本发布

请在 Windows x64 开发机安装 .NET 8 SDK、Visual Studio Windows 应用开发工具、Windows SDK 与 PowerShell 7.2+（`pwsh`）。

```powershell
# 编译并运行全部 4 套测试（含 32 项 / 64 处正文线上实时核对）
dotnet build JerryWorkstation.sln -c Release
dotnet run --project tests/JerryWorkstation.Core.Tests -c Release --no-build
dotnet run --project tests/JerryWorkstation.Storage.Tests -c Release --no-build
dotnet run --project tests/JerryWorkstation.Studio.Tests -c Release --no-build
dotnet run --project tests/JerryWorkstation.Knowledge.Tests -c Release --no-build -- --live

# 一键完成版本同步、测试、x64 发布、MSIX 签名校验、便携与源码归档及 LATEST.md 刷新
pwsh -NoProfile -File .\tools\Release.ps1

# 升级发布新版本（例如 2.5.0）
pwsh -NoProfile -File .\tools\Release.ps1 -Version 2.5.0

# 实机 30 次跨页切换渲染与 CPU/GPU 基准采样
pwsh -NoProfile -File .\tools\Test-Rendering.ps1
```
