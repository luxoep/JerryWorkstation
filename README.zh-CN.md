# Jerry Workstation · Professional v2.5.2

[English](README.md) · **简体中文**

**[双语体验版 v2.5.2.1](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2.1)** · [签名 MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/JerryWorkstation-2.5.2.1-x64.msix) · [公钥证书 CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/JerryWorkstation-2.5.2.1-x64.cer) · [校验清单](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/SHA256SUMS.txt) · [体验版源码](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/JerryWorkstation-2.5.2.1-source.zip)

体验版支持中英文切换、八类技术筛选和架构预览。安装后会更新现有工作台，请先[备份项目](docs/guides/MSIX.md#备份数据)。[查看体验版用法和构建参数](docs/guides/StackPreview.md)

## 正式版 v2.5.2

Jerry Workstation 是一款基于 C#、.NET 8、WinUI 3 与 SQLite 的 Windows 桌面工作台，适合现场梳理需求、设计架构和向客户演示方案。浅色悬浮导航可切换五个工作区，右侧的**全局购物车**支持自定义方案分组。所有选型、画布连线、多分组对比、部署拓扑与 Markdown 导出均可完全离线运行，仅在查阅或在线复核 [Jerry 开发笔记](https://luxoep.github.io/zh-Hans/docs/intro) 原文出处时需要联网。

**[下载签名 MSIX · 2.5.2.0](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.msix)** · **[下载公钥证书 · CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.cer)** · [从仓库下载同一证书](https://github.com/luxoep/JerryWorkstation/raw/refs/heads/main/packaging/JerryWorkstation-Professional.cer)

[全部下载](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2) · [校验清单](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/SHA256SUMS.txt) · [安装与升级](docs/guides/MSIX.md#中文安装说明) · [文档中心](docs/README.md) · [知识出处清单](docs/guides/Knowledge.md) · [性能记录](docs/guides/Performance.md) · [版本日志](releases/CHANGELOG.md) · [验收计划](PLAN.md)

## 获取 Professional v2.5.2

**Windows 11 x64 · 简体中文界面 · MSIX 2.5.2.0**。开始菜单和桌面均显示 **Jerry Workstation**。

- **首次安装**　下载上方 MSIX 和任一份公钥证书，按校验清单核对两个文件的 SHA-256，并通过独立渠道确认签名证书指纹。若本机尚未信任该证书，按[安装指南](docs/guides/MSIX.md#中文安装说明)将证书导入「本地计算机 → 受信任人」。此操作需要管理员确认，会影响本机所有用户。使用日常 Windows 账户双击 MSIX，选择「安装」。
- **从 v2.5.1 或 v2.5.0 升级**　保存项目、退出应用并[备份数据](docs/guides/MSIX.md#备份数据)。核验新包后双击 MSIX，选择「更新」。无需卸载原应用。若本机仍信任同一证书，无需重复导入。

[下载源码](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2-source.zip) · [查看签名校验报告](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.verification.json)

## 本次更新

- **保护方案**　购物车会禁用已包含同一组件的移动和复制目标。移动带连线的组件时，先核对即将移除的连线数量。确认后组件保留部署位置。若误操作，可在下一次方案变更前点击「撤销移动」还原。达到 12 组时，新建与复制分组暂时停用，删除一个分组后即可继续。
- **找回项目**　再次启动同一工作区会回到现有窗口。保存时发现其他修改，可「另存副本」保留双方内容。编辑期间约每两秒合并写入一次草稿，每个项目最多保留 10 份历史版本。点击工具栏「恢复草稿或历史版本」，选中记录并点击「恢复为副本」，核对后按 **Ctrl+S** 保存。
- **控制交付范围**　**F5** 只读演示与 **Ctrl+E** 导出共用范围选择。单组直接使用，多组默认选择当前对比双方，也可选择当前组、自定义分组或全部。比如只展示 C 和 A，B 草稿就不会进入演示和报告。项目业务说明仍会显示，分享前请核对备注和报告末尾的可选署名。

![Jerry Workstation 首页动态技术栈树与全局购物车](docs/assets/workstation.jpg)

## 从技术选型到方案汇报

新项目从空白购物车开始，已有项目可从本地数据库恢复。浏览推荐时，只有自己确认加入的组件才会进入当前分组。

1. **首页**的星光技术栈树分为 4 组，每组 8 项。悬停可预览适用方向，点击可查看笔记与出处。32 项技术对应 31 篇笔记，FastAPI 和 SQLite 共用同一篇文章。目录覆盖客户端、服务端、数据库、部署、工具及本地 AI、检索和工程桌面等使用场景。
2. **技术选型**支持搜索、按分类筛选或按需求查看候选。点击「在线核对出处」可比对原文标题和两处正文。未联网时仍可查阅本地摘要。
3. **全局购物车**可随时从右上角展开或收起，窄窗会自动折叠。可新建、改名、复制或删除最多 12 个分组，跨组移动或复制组件，查看项目需求和核对项，也可打开旧版 A/B 项目。
4. **架构画布**支持自由拖拽、滚轮或按钮缩放、自动排列、适应窗口、20 像素网格吸附、节点右键菜单与撤销重做。点击或拖动即可绘制有向贝塞尔连线，系统会阻止重复连线与自环。可在连线中部添加 `HTTPS / JSON` 等标注，对比页与 Mermaid 图会同步显示。当前分组最多保留 40 次画布操作。切换项目或分组会重新开始记录，撤销节点移动时保留在购物车中新增的组件。
5. **方案对比**允许任意选择两个分组，核对共用组件、各组独有组件、连接与部署位置差异。确认后可将左侧方案复制到右侧。选择另一列的分组会交换左右两列，保存项目时记录对比顺序。
6. **部署拓扑**按位置归类组件，区分同区、跨区与待分配连线。只要任一端未分配位置，该连线即计入待分配。可指定位置、批量应用建议位置或折叠部分区域。
7. **演示模式**按 F5 进入，使用选定方案的只读快照。可讲解项目需求、展示架构与部署拓扑、查看知识出处和播放有向数据流动画。通过浮动翻页栏或方向键、空格翻页。演示期间停用后台编辑快捷键，按 Esc 返回编辑界面。

![Jerry Workstation 专业架构画布（连线标注与全局购物车）](docs/assets/canvas.jpg)

![Jerry Workstation 只读演示模式（自定义分组幻灯片）](docs/assets/presentation.jpg)

## 快捷键、导出与联系作者

- **Ctrl+N** 新建 · **Ctrl+O** 打开 · **Ctrl+S** 保存 · **Ctrl+E** 导出 Markdown · **F5** 演示模式 · **Ctrl+Z / Ctrl+Y** 画布撤销/重做。
- 右上角齿轮打开「偏好设置」，可查看当前版本号（`v2.5.2`）、同步桌面快捷方式、配置导出目录、本机联系人邮箱（存储在本机偏好设置中）、是否在文末 `## 联系作者` 署名，以及亚克力毛玻璃与过渡动画开关（同时遵循 Windows 辅助功能设置）。
- **动态图标与系统托盘**　桌面快捷方式、开始菜单、Windows 任务栏、右下角系统托盘状态栏、窗口标题栏、应用底部状态栏、首页树根与演示模式共用同源 `J>` 品牌标志。系统托盘通知全部通过后台串行队列执行。

默认数据目录为 `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState`。升级或卸载前请退出应用并备份整个目录。导出默认写入 Windows 文档下的 `Jerry Workstation`。分享文件前检查文末是否附带邮箱。

## 项目结构

```text
JerryWorkstation/
├── releases/                 # 发布记录与本机构建结果，二进制下载见 GitHub Releases
│   ├── v2.0.0/               # 历史归档版本
│   ├── v2.1.0/               # 历史归档版本
│   ├── v2.2.0/               # 历史归档版本
│   ├── v2.3.0/               # 历史归档版本
│   ├── v2.4.0/               # 历史归档版本
│   ├── v2.5.0/               # 历史归档版本
│   ├── v2.5.1/               # 历史归档版本
│   └── v2.5.2/               # 当前最新版（installer / source）
├── docs/                     # 分层文档中心（详见 docs/README.md）
│   ├── guides/               # Knowledge.md、MSIX.md、Performance.md
│   ├── examples/             # Professional-CustomGroups.md（自定义分组示例）与 Professional-AB.md
│   ├── assets/               # 实机预览图与图标表
│   ├── measurements/         # 各版本性能基准原始 JSON（含 v2.5.0）
│   └── archive/              # v1 历史文档与示例归档
├── src/                      # 应用、核心与 SQLite 存储源码
├── tests/                    # 4 个独立测试项目（Core / Storage / Studio / Knowledge）
├── packaging/                # MSIX 清单模板和公钥证书
├── tools/                    # Release.ps1 一键发布、MSIX 签名校验、渲染基准与图标脚本
├── version.json              # 版本配置（2.5.2 / 2.5.2.0）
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

# 一键完成版本同步、测试、x64 发布、MSIX 签名校验、源码归档及 LATEST.md 刷新
pwsh -NoProfile -File .\tools\Release.ps1

# 升级发布新版本（例如 2.5.2）
pwsh -NoProfile -File .\tools\Release.ps1 -Version 2.5.2

# 实机 30 次跨页切换渲染与 CPU/GPU 基准采样
pwsh -NoProfile -File .\tools\Test-Rendering.ps1
```
