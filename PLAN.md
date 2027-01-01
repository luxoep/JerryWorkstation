# Jerry Workstation · 技术选型工作台计划

第一版为 Jerry 现场操作的 Windows 桌面应用，优先完成 Professional 专业模式。会话在本机完成，选型结果默认交付为 Markdown。

## 验收约定

完成一个可验证的工作项就执行对应检查。只有检查通过才把该行的 `[ ]` 改成 `[x]`，在下方记录命令、结果或可复核的文件。遇到回归须重新打开该项。编译、交互、性能分开验收。

## 01 · 工程与基础设施

- [x] 01.1 建立 WinUI 3、核心逻辑、SQLite 存储、测试与资源分层，解决方案可以在 Windows x64 编译。
- [x] 01.2 SQLite 的 SQL 全部保存在独立的 Sql 目录。验证首次建库、重复初始化、创建、更新、列表与重新读取。

## 02 · 专业选型

- [x] 02.1 维护技术目录、业务条件和可解释的建议，测试条件变化、冲突提示和人工覆盖。
- [x] 02.2 可新建或打开项目，设置名称、业务需求，切换技术，查看架构与理由，保存后可恢复。
- [x] 02.3 默认导出 UTF-8 Markdown，包含需求、技术栈、选型依据、风险和可控的作者联系方式。验证中文、特殊字符与重名文件。

## 03 · 桌面体验

- [x] 03.1 参考开发笔记的视觉语言，交付应用图标与同系列功能图标，验证资源加载与缩小后的辨识度。
- [x] 03.2 实现 Windows 11 窗口、磨砂玻璃与细腻过渡，支持关闭动画和透明效果时的回退。实机检查布局与交互。
- [x] 03.3 使用 Windows 原生合成与后台任务，验证选型、存储和导出路径不会在界面线程执行阻塞式磁盘操作。
- [x] 03.4 在目标设备上实测 GPU 合成、CPU 开销与帧时间并记录条件。未经测量不宣称达到特定帧率。

## 04 · 交付

- [x] 04.1 提供可启动的 x64 客户端、源码、构建与使用说明、示例 Markdown。复验发布版本的启动和主流程。

## 第二阶段 · Professional 购物车与架构设计

先看每项技术的适用方向和笔记出处，自主加入 A 或 B 购物车，再整理节点、连接、部署与差异。保留第一阶段记录，以下每项通过复验后单独勾选。

- [x] 05.1 对接 Jerry 中文知识库。核对每款上架技术的实际文章、标题和适用方向，保留来源清单、可复验命令及原文入口。明确区分原文依据、工作台规则与用户选择。
- [x] 05.1a 技术详情可按需在线复核原文标题、章节与关键内容。失败时保留离线指引。需求建议仅使用有出处的候选，未经操作者选择不加购。
- [x] 05.2 重做 Professional 首页与浮动标签导航。检查玻璃层次、过渡、紧凑窗口、关闭动效回退和组件方向优先的浏览流程。
- [x] 05.2a 首页动态技术栈树。实测悬停高亮、星光、适用方向预览、原文跳转入口和加入购物车，停用动效时保留可操作的静态视图。
- [x] 05.2b 六个独立页面通过悬浮毛玻璃选项卡切换。首页和技术选型分开，另有购物车、架构画布、方案对比、部署拓扑。复验切页状态和实色回退。
- [x] 05.2c 统一使用白净透亮的浅色主题。核对六个页面、悬浮玻璃选项卡、架构节点、拓扑图和对话框，确保浅色背景上的文字、连线与星光清晰可辨。
- [x] 05.3 验收技术组件库与双购物车。可搜索、按类别筛选、加入、移除，空购物车不填充推荐，旧项目可读，新项目可跨进程恢复。
- [x] 05.4 验收自由架构画布。拖动、缩放、创建和删除连线、阻止重复和自环，移除组件无残留连线，保存后还原坐标和连接。
- [x] 05.5 验收 A/B 独立编辑与并排对比。核对新增、移除、共用项及连接差异，切换或复制后两边互不串改。
- [x] 05.6 验收部署拓扑。按实际组件与部署位置展示，支持调整部署归属并保存，未配置时准确提示，拓扑与架构图语义分开。
- [x] 05.7 验收 Markdown 导出。核对 A/B 选项、结构关系、部署位置、知识出处与限制，启用署名后仅在末尾显示「联系作者」。
- [x] 05.8 优化重复切页时的控件、图标、画刷和玻璃材质复用，并打磨浅色 Apple 风格细节（页脚对齐、星光悬停反馈、连线模式状态与切页平顺度），比较同一负载下 30 次切页的回调间隔，复查状态更新与 CPU、GPU 采样。
- [x] 06.1 构建最终 x64 MSIX，使用专用不可导出代码签名证书签名（高清晰度应用图标与完整 WinRT 注册）。核对发布者、资源、包完整性、签名与公钥，私钥不进项目、压缩包或交付目录。
- [x] 06.2 交付与回归。验证新发布版的真实界面（含窄窗、空车、关特效回退与对话弹窗）、关键流程、知识库在线核对、存储与测试，更新 README、示例、性能记录、浅色实机预览与发布包，说明证书信任与安装验证范围。

本次仍聚焦专业模式。后续另行规划面向观众的演示模式。

### 第二阶段验收记录

- **05.1** 运行 `dotnet run --project tests/JerryWorkstation.Knowledge.Tests -c Release -- --live`，知识库目录、23 篇文章、24 个目标及 48 处正文检查全部通过。已整理[来源清单](docs/guides/Knowledge.md)。
- **05.3** 实机从树和技术选型页加入组件，组合分类与关键词筛选、跨页保留条件、从 B 移除 SQL Server 后 A 保持 4 项、B 剩 3 项。`JerryWorkstation.Studio.Tests` 已通过空车、旧方案迁移和独立进程重新读取检查。
- **05.2b** 六个独立 WinUI Page 由亚克力浮动导航切换。已实际进入首页、技术选型、购物车、画布、对比和部署拓扑；回到技术选型时仍保留搜索与分类。透明回退与整体浅色合并复验见 05.2c。
- **05.5** 从 A 复制到 B 时显示覆盖确认，两边初始共享 4 项和 2 条线。从 B 移除 SQL Server 后，对比页显示 3 项共用、1 项仅 A、1 条共用连线和 1 条仅 A 连线。测试还覆盖反向复制与位置差异。
- **05.2a** 实际悬停 Docker 时分支和预览切到容器发布笔记，成功加入 A。关闭动画后星光静态保留，切到第二组可读 Tauri 原文入口。
- **05.2c** 已在浅色窗口打开全部六页和复制、设置、部署位置对话框。关闭两项特效后读取隔离设置确认 Glass 与 Motion 都为 false，仍可浏览技术树。
- **06.1 初版** 已运行 `Build-Msix.ps1` 和 `Test-Msix.ps1`。版本 2.0.0.0 x64，核对 537 个文件、3,732 个数据块、26 项 WinRT 注册、发布者与公钥，签名匹配。私钥留在当前用户个人证书库。系统返回 UntrustedRoot，未修改信任库，未安装。见 [签名和安装说明](docs/guides/MSIX.md)。
- **05.4** 实测拖动、110% 缩放、点击和拖动连线、阻止自环、删线和删节点，自动测试检查重复边。发布版重启后 A 保留 4 个节点和手工位置，React → ASP.NET Core → SQL Server 两条线按原方向恢复。
- **05.6** 从待分配状态应用位置建议，手工把 ASP.NET Core 移到 Docker 所在的容器主机。保存后重新载入，3 个部署位置及 2 条跨区连接均与编辑结果一致。
- **05.7** 用发布版从界面导出并逐项核对 A 4 项、B 3 项、7 个出处、两张架构图、两张拓扑图与核对项。隔离测试邮箱只出现在文末联系作者。另用 Mermaid 11.12.0 解析通过[示例](docs/examples/Professional-AB.md)中的 4 张图。
- **05.1a** 发布版「按需求」列出 4 个有笔记来源的候选。打开 IIS 在线核对后显示站点绑定、权限和健康检查的标题与正文匹配，关闭后购物车仍为 A 4 项、B 3 项。离线指引来自内置清单，复核器另覆盖文章章节锚点。
- **05.2** 已实测从 1466 × 933 窗口缩至 1101 × 686。六个玻璃页面入口、树形预览与加购按钮可见，A/B 和导出按钮缩短，切回组件库后保留按需求筛选，三列显示适用方向和原文入口。关闭动画与透明效果的检查见 05.2c。
- **05.8** 优化全局画刷/亚克力材质/光晕缓存、六页常驻骨架与按组件池化复用，并完成页脚基线对齐、连线蓝底高亮与首页星光缩放打磨。同一 30 次跨页切换负载下（`pwsh -NoProfile -File .\tools\Test-Rendering.ps1`），回调数由 500 提升至 725，P95 间隔由 57.43 ms（中期 45.10 ms）降至 **13.63 ms**，超 33.34 ms 间隔由 83 降至 **6**（集中于首次建页），CPU 占整机容量由 14.69% 降至 **4.73%**，最忙 3D 引擎 3.21%。样本已保存至 [性能记录](docs/guides/Performance.md) 与 `docs/measurements/`，并完成 11 张实机页面/弹窗/窄窗/回退截图及 8 步全流程交互复验。
- **06.1** 基于最终优化版发布目录 `artifacts/Professional-win-x64` 重新运行 `pwsh -NoProfile -File .\tools\Packaging\Build-Msix.ps1` 与 `Test-Msix.ps1`（高质量双三次重采样生成应用图标）。版本 `2.0.0.0 x64`，核对 537 个文件、3,732 个数据块、26 项 WinRT 注册、发布者 `CN=Jerry Workstation`、证书 SHA-256 `3CA697EBDE723C3932852AA5134F97590198A9DD261B95C1718391CCBF69BD3F` 与包 SHA-256 `AD1FA265E8F8F97804270923950D03E17F20389C28364DDA08F8D7EAF018DB04`，`SignatureMatches = True`。仓库与交付目录扫描 0 个私钥文件（不可导出 RSA-3072 私钥仅保留于 `Cert:\CurrentUser\My`）。系统离线链返回 `UntrustedRoot`，未修改本机信任库，未执行安装。见 [签名和安装说明](docs/guides/MSIX.md)。
- **06.2** 完成全量 Release 编译（0 警告、0 错误）与四套测试项目回归（`Core`、`Storage`、`Studio`、`Knowledge --live` 在线核对 23 篇原文与 48 处正文全部通过），并复核 [Professional-AB.md](docs/examples/Professional-AB.md) 与当前导出输出逐字一致。已实机验收六页浅色界面、1100 × 686 窄窗、空白购物车、关闭玻璃与动效回退、偏好设置弹窗以及 8 步端到端流程（含文末「联系作者」唯一署名）。已更新 [README.md](README.md)、[性能记录](docs/guides/Performance.md)、[签名和安装说明](docs/guides/MSIX.md) 与浅色实机预览图（[首页技术栈树](docs/assets/workstation.jpg)、[架构画布](docs/assets/canvas.jpg)）。已生成并校验交付包：`artifacts/JerryWorkstation-Professional-2-win-x64.zip`（532 项，SHA-256 `F278000CDC6EBD4984677A8B09552A21A957D5CBEAB9EE3D31636C4963AF13CA`）与 `artifacts/JerryWorkstation-Professional-2-source.zip`（93 项，SHA-256 `DC5BB0B41DC8275E184929457BC364EE5FCC59F531C96BC7DFF34986005C9C1E`），均含 0 个私钥、本地设置或数据库文件；MSIX 自签名证书信任与安装验证边界已在 [MSIX 说明](docs/guides/MSIX.md) 明确写明。

第二阶段全部验收通过。

## 第三阶段 · 目录治理、版本管理、实机安装与演示模式（v2.1.0）

先完成目录分层与版本真源治理，确保源码、文档与对外分发安装包一目了然；再扩展知识库、增强架构画布并交付面向客户汇报的只读演示模式，最后完成实机 MSIX 安装/升级测试与 `v2.1.0` 发布归档。

- [x] 07.1 清晰化目录结构与文档导航。清理 `artifacts/` 历史散落临时目录，建立 `releases/`（按版本号管理对外分发包 + `LATEST.md` + `CHANGELOG.md`）与分层 `docs/`（`README.md`、`guides/`、`examples/`、`assets/`、`measurements/`、`archive/`），更新全部工程、测试与脚本引用并验收。
- [x] 07.2 统一语义化版本管理与一键发布流水线。建立 `version.json` 与 `Directory.Build.props` 单一版本真源，自动同步 `.NET` 程序集、`AppxManifest.xml`、客户端版本号显示、MSIX / 便携 / 源码交付命名，并交付 `tools/Release.ps1` 与 `Install-Msix.ps1` 生成统一 `SHA256SUMS.txt`。
- [x] 08.1 知识库扩充至 32 项（4 组 × 8 项，与首页技术栈树 `01 / 04`–`04 / 04` 对齐）。新增 8 项来自 `https://luxoep.github.io/zh-Hans/docs/` 的真实文章条目（LightGBM、ONNX Runtime、Lucene.NET、向量检索与 RAG、React Router v8、JWT Bearer、ADO.NET、SOLIDWORKS PDM），通过 `Knowledge.Tests --live` 全部 32 目标与 64 处正文核验。
- [x] 08.2 专业架构画布增强。支持连线语义标注（画布中点胶囊显示、对比页与 Mermaid 同步、向后兼容旧数据库）、撤销/重做（`Ctrl+Z` / `Ctrl+Y`）、20px 网格吸附开关以及节点右键快捷菜单，并补充 `Studio.Tests` 覆盖。
- [x] 08.3 面向观众的演示模式（Presentation Mode）与应用内版本展示。顶部悬浮入口（`F5` 进入、`Esc` 退出），提供纯净白净透亮的只读幻灯片演示（需求概览、A/B 架构与拓扑、A/B 差异决策，自动跳过空方案），支持只读点击看知识出处、按需播放有向连线微光数据流动画与动效关闭回退；在标题栏/设置展示当前版本号。
- [x] 07.3 实机 MSIX 安装、启动、独立存储与版本升级验收。校验 `v2.0.0` 与 `v2.1.0` 签名包，在当前 Windows 11 x64 实机通过官方开发者模式 `Add-AppxPackage -Register` 完成包身份注册、`2.0.0.0 → 2.1.0.0` 就地升级、真实 `LocalState` SQLite 跨升级读写、包身份启动截图，并核实签名 `.msix` 在未信任证书前的系统拦截提示及管理员信任安装脚本。
- [x] 08.4 第三阶段全量回归、30 次切页性能复测与 `v2.1.0` 正式归档。生成完整 `releases/v2.1.0/{installer,portable,source}/`、更新 `docs/assets/` 三张浅色实机预览、`README.md`、`docs/README.md`、`releases/LATEST.md` 与 `releases/CHANGELOG.md`。

### 第三阶段验收记录

- **07.1** 已清理 `artifacts/` 下第一/二阶段遗留的散落测试目录与旧包，仅保留 `.gitignore` 覆盖的临时构建目录 `artifacts/publish/`；建立对外分发根目录 `releases/`（已归档 `releases/v2.0.0/` 并生成 `SHA256SUMS.txt` 与 `CHANGELOG.md`）；建立分层文档中心 `docs/`（[文档导航](docs/README.md)、`guides/`、`examples/`、`assets/`、`measurements/`、`archive/`）；同步更新 `.csproj`、`tools/` 脚本路径并验证 `dotnet build -c Release`（0 警告、0 错误）、`Knowledge.Tests` 与 `releases/v2.0.0/installer/JerryWorkstation-2.0.0.0-x64.msix` 校验通过。
- **08.1** 新增 8 项均来自 `https://luxoep.github.io/zh-Hans/docs/` 真实原文（`LightGBM`、`ONNX Runtime`、`Lucene.NET`、`向量检索与 RAG`、`React Router v8`、`JWT Bearer`、`ADO.NET`、`SOLIDWORKS PDM`）。运行 `dotnet run --project tests/JerryWorkstation.Knowledge.Tests -c Release --no-build -- --live` 通过 31 篇原文 + 目录、32 个目标与 64 处正文核验，首页星光树实机验证 `01 / 04`–`04 / 04` 全部正常显示。
- **08.2** 完成 `DesignEdge.Label` 向后兼容模型、Mermaid 转义与 `Studio.Tests` 新增断言；实机验证画布中点语义标注胶囊（`HTTPS / JSON`、`反向代理`、`SQL 读写`）、20px 网格吸附开关、撤销/重做（`Ctrl+Z` / `Ctrl+Y` 与工具栏按钮）及节点右键菜单。
- **08.3** 实机验证顶部 `v2.1.0` 版本标识与「演示」入口、全白净无透底苹果 Keynote 风格 6 页只读演示（需求概览、A/B 架构与拓扑、A/B 决策对比）、`▷ 数据流演示` 激活态高对比蓝底白字与沿线微光粒子动画，以及「偏好设置」内版本号与 32 项知识库信息。`v2.1.0` 30 次跨页切换基准复测：P95 保持 **13.63 ms**、超 33 ms 间隔 **6**、CPU **5.28%**、3D 引擎 **3.09%**，无性能回归。
- **07.2** 建立 `version.json` + `Directory.Build.props` 单一版本真源，已实跑 `pwsh -NoProfile -File .\tools\Release.ps1` 自动同步 `AppxManifest.xml`、完成 0 警告构建、四套测试、自包含发布、MSIX 打包签名与 `Test-Msix.ps1` 核验、便携与源码归档、生成 `releases/v2.1.0/SHA256SUMS.txt` 与 `releases/LATEST.md`。
- **07.3** 实机验证未导入本机 `LocalMachine\TrustedPeople` 时直接安装签名 `.msix` 正常触发 Windows 安全拦截（`HRESULT 0x80073CF0`）；随后解包已签名的 `v2.0.0.0` 与 `v2.1.0.0` MSIX 载荷，通过官方开发者模式 `Add-AppxPackage -Register` 实测：① 注册 `2.0.0.0`（`PFN = JerryWorkstation_jvymgfzchnqr2`）并以包身份启动保存至 `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState\projects.sqlite3`（16,384 B）；② 就地升级至 `2.1.0.0`（`SAME_PFN = True`），启动确认顶部 `v2.1.0`、原项目数据零丢失且演示模式正常；③ 测毕清理临时开发注册。管理员信任安装脚本已随包交付于 `releases/v2.1.0/installer/Install-Msix.ps1`。
- **08.4** 运行完整 `pwsh -NoProfile -File .\tools\Release.ps1`（含 0 警告构建、四套测试、`Knowledge.Tests --live` 31 篇原文 / 32 目标 / 64 处正文全部通过），产出并校验 `releases/v2.1.0/` 全套交付物：
  - `installer/JerryWorkstation-2.1.0.0-x64.msix`（537 文件 / 3,733 块 / 26 项 WinRT 注册，`SignatureMatches = True`，SHA-256 `043A93DF4689282C5E6A60198FA89E34092F3E7919594D2765AB6C7E1C66DE06`）+ `.cer` + `.verification.json` + `Install-Msix.ps1`；
  - `portable/JerryWorkstation-2.1.0-win-x64-portable.zip`（532 项，SHA-256 `6E0FECC628527E2D5DCEF49224C5ED63F0EFDAD99B49F35787912E066CB8424A`）；
  - `source/JerryWorkstation-2.1.0-source.zip`（102 项，SHA-256 `E22C106BCED2C2DE182347B4DD3556203D4B98379A39EC9D70E7827F094C1D22`）；
  - 全部归档包与仓库扫描 **0 个私钥、数据库或个人配置文件**；已更新 [README.md](README.md)、[docs/README.md](docs/README.md)、[releases/LATEST.md](releases/LATEST.md)、[releases/CHANGELOG.md](releases/CHANGELOG.md) 及三张实机浅色预览（[workstation.jpg](docs/assets/workstation.jpg)、[canvas.jpg](docs/assets/canvas.jpg)、[presentation.jpg](docs/assets/presentation.jpg)）。

第三阶段（`v2.1.0`）全部验收通过。

## 第四阶段 · 快捷入口自动化、状态栏托盘与动态品牌图标统一（v2.2.0）

确保桌面快捷方式、开始菜单、任务栏、系统托盘状态栏、应用标题栏、应用状态栏与演示模式全程图标一致，并基于现有 `J>` 品牌标志升级苹果质感动态矢量图标与自动快捷方式创建。

- [x] 09.1 统一品牌视觉与动态图标设计。基于现有 `Brand.svg` 轮廓升级苹果质感微渐变与高光细节，重建 7 档 `Brand.ico`（16–256 px）及状态联动托盘图标与全套 MSIX 高分/unplated 图标资源；实现 WinUI Composition 动态矢量控件 `BrandMark`（柔和玻璃扫光、星光点呼吸与已保存/未保存/演示状态色联动，关闭动效时自动静态回退），统一替换标题栏、底部状态栏、首页树根与演示模式图标。
- [x] 09.2 任务栏与系统托盘状态栏图标全程匹配。显式绑定进程 `AppUserModelID` 与 Win32 `WM_SETICON` 大小图标，新增轻量 Win32 系统托盘状态栏服务 `TrayIconService`（复用同源 `Brand` 图标并随运行/未保存/演示状态柔和切换，实时同步项目与状态提示，支持单击唤起窗口与右键菜单，退出时彻底清理零残留）。
- [x] 09.3 开始菜单与桌面快捷方式自动创建。实现纯 Windows COM `ShortcutService`（绑定 `AppUserModelID` 与 `Brand.ico`），非隔离正常运行自动检查补齐并在「偏好设置」与托盘菜单提供一键同步；升级 `Install-Msix.ps1` 自动验证开始菜单并创建/清理桌面快捷方式，新增 `Install-Portable.ps1` 一键安装至 `%LOCALAPPDATA%\Programs\JerryWorkstation\` 并自动创建开始菜单与桌面快捷方式。
- [x] 09.4 本机实装验收与 `v2.2.0` 发布归档。执行 `tools/Release.ps1 -Version 2.2.0` 完成编译、四套测试（含 32 项 `--live`）、30 次切页性能复测与全套归档；在本机实跑 `Install-Portable.ps1` 落盘安装，实测开始菜单、桌面快捷方式启动、任务栏/托盘/窗口图标一致性，更新预览图、文档与 `releases/LATEST.md`。

### 第四阶段验收记录

- **09.1** 升级 [Brand.svg](src/JerryWorkstation.App/Assets/Icons/Brand.svg) 与 [build.cjs](tools/Icons/build.cjs)，生成 7 档 `Brand.ico`（16–256 px）、3 套状态托盘图标（`Brand-Pulse.ico` / `Brand-Dirty.ico` / `Brand-Present.ico`）与浅色预览表 [docs/assets/icons.png](docs/assets/icons.png)；[Build-Msix.ps1](tools/Packaging/Build-Msix.ps1) 生成全套 11 枚高分/unplated MSIX 图标；实现 WinUI Composition 动态矢量控件 [BrandMark.cs](src/JerryWorkstation.App/Controls/BrandMark.cs)，已实机截图核对已就绪（薄荷青）、未保存（琥珀金）、演示模式（天际蓝）三态联动及标题栏/底部状态栏/首页树根/演示模式全覆盖。
- **09.2** 在 [App.xaml.cs](src/JerryWorkstation.App/App.xaml.cs) 启动阶段绑定 `JerryWorkstation.Professional` `AppUserModelID`，在 [MainWindow.xaml.cs](src/JerryWorkstation.App/MainWindow.xaml.cs) 同步 `AppWindow.SetIcon` 与 Win32 `WM_SETICON` 大小图标；新增 [TrayIconService.cs](src/JerryWorkstation.App/Services/TrayIconService.cs) 挂载同源状态托盘图标、实时项目提示与右键菜单，退出进程后清理零残留（`REMAINING_PROCS = 0`）。
- **09.3** 新增纯 Windows COM [ShortcutService.cs](src/JerryWorkstation.App/Services/ShortcutService.cs)（绑定 `AppUserModelID` 与 `Brand.ico`），集成正常启动自动补齐及「偏好设置」/托盘一键同步入口；升级 [Install-Msix.ps1](tools/Packaging/Install-Msix.ps1) 支持开始菜单核验与桌面快捷方式自动创建/卸载清理；新增 [Install-Portable.ps1](tools/Packaging/Install-Portable.ps1) 一键部署至 `%LOCALAPPDATA%\Programs\JerryWorkstation\` 并自动创建开始菜单与桌面快捷方式。
- **09.4** 完整执行 `pwsh -NoProfile -File .\tools\Release.ps1`（0 警告编译、四套测试及 `Knowledge.Tests --live` 31 篇原文 / 32 目标 / 64 处正文全部通过），`v2.2.0` 30 次跨页切换基准复测：723 次回调、中位数 **13.33 ms**、P95 **13.64 ms**、超 33.34 ms 间隔 **6**。产出并校验 `releases/v2.2.0/` 全套交付物：
  - `installer/JerryWorkstation-2.2.0.0-x64.msix`（548 文件 / 3,746 块 / 26 项 WinRT 注册，`SignatureMatches = True`，SHA-256 `0BA2F85E3BD0DEF2E556FF2E7FBAF20F7501895C6B64EBB31F8419ADDFC4D43E`）+ `.cer` + `.verification.json` + `Install-Msix.ps1`；
  - `portable/JerryWorkstation-2.2.0-win-x64-portable.zip`（535 项，SHA-256 `14651DB1CA6D5A8727FA73936ED8DD37AD93A7B76B7AA43301315CF926D9E29C`）+ `Install-Portable.ps1`；
  - `source/JerryWorkstation-2.2.0-source.zip`（111 项，SHA-256 `78884AFE25AC760D19F16EE9BF6A5FAAD34A8C7C6DC9431132177F41213AAB87`）；
  - 已在本机实跑 `releases/v2.2.0/portable/Install-Portable.ps1` 完成正式安装，验证开始菜单检索（`Get-StartApps`: `Jerry Workstation` / `JerryWorkstation.Professional`）、桌面快捷方式（`%USERPROFILE%\Desktop\Jerry Workstation.lnk`）双击启动与干净退出，所有历史与当前版本归档包及仓库均扫描为 **0 个私钥、数据库或个人配置**。

第四阶段（`v2.2.0`）全部验收通过。

## 第五阶段 · 全局购物车自定义分组、丝滑导航与紧凑秀气 UI 重塑（v2.3.0）

针对实机反馈彻底修复首页切组卡死、悬浮导航跳变与多层材质卡顿渲染问题；取消左上角固定 A/B 切换，升级为任意页面常驻可见的全局购物车与自定义方案分组，并对全应用做紧凑秀气的 Apple 风格精修及文档同步。

- [x] 10.1 核心领域模型支持购物车自定义方案分组（`PlanGroup`）。支持新建、重命名、复制、删除自定义分组以及跨分组移动/复制组件，100% 向后兼容旧版 A/B SQLite 项目与 Markdown 导出，补充 `Studio.Tests` 全覆盖测试。
- [x] 10.2 彻底修复悬浮导航切换动画与渲染/卡顿根因。重写悬浮胶囊滑块为连续 Composition `Translation.X` 动画（消除 `Grid.SetColumn` 跳变与快速点击闪烁）；彻底消除共享 `AcrylicBrush` 切页生命周期竞态与多层全屏渐变重绘；将 `TrayIconService` 的 `Shell_NotifyIconW` 移至后台串行队列并取消 1.8 秒 UI 线程定时 RPC；保留页面缓存避免切项目反复销毁重建。
- [x] 10.3 全局购物车常驻壳层与取消左上角 A/B 切换。移除左上角固定「方案 A / 方案 B」，在主窗口右侧构建任意页面均可见、可折叠的全局购物车面板（支持自定义分组标签、新建/重命名/复制/删除分组、组内组件归类与项目需求/核对项摘要）；悬浮导航精简为 5 项专注工作区（首页、技术选型、架构画布、方案对比、部署拓扑），「方案对比」支持自由选择任意两个自定义分组对照。
- [x] 10.4 彻底修复首页切组卡死并重构全应用紧凑秀气 UI。重构 `HomePage` 一次性建树、切组原地复用 8 槽位（零 `_sky.Children.Clear()`、零 `_centerBrand` 重挂、零悬停 `Measure()`），实机连续快速切换 40 次零无响应；按紧凑秀气 Apple 比例统一收紧顶栏、悬浮导航、状态栏、组件卡片、画布节点与拓扑面板间距字号，实机全量逐页视觉与交互检查并复测 30 次切页性能。
- [x] 10.5 同步更新全部项目文档、`v2.3.0` 正式发布与本机实装升级。更新 `README.md`、`docs/README.md`、`docs/guides/{Knowledge,MSIX,Performance}.md`、`docs/examples/`、`docs/assets/` 最新实机预览、`releases/CHANGELOG.md` 与 `releases/LATEST.md`，运行 `tools/Release.ps1 -Version 2.3.0`（含 32 项 `--live`）并刷新本机开始菜单与桌面安装。

### 第五阶段验收记录

- **10.1** 在 [Studio.cs](src/JerryWorkstation.Core/Studio.cs) 新增 `PlanGroup` 与 `WorkspaceDesign` 自定义分组操作（`AddGroup` / `RenameGroup` / `DuplicateGroup` / `RemoveGroup` / `CopyGroupAcross` / `CopyItemToGroup` / `MoveItemToGroup`），[DesignReport.cs](src/JerryWorkstation.Core/DesignReport.cs) 按自定义分组导出并在旧版 `Groups == null` 时 100% 保持 A/B 格式；`JerryWorkstation.Studio.Tests` 全部 6 组断言通过（含 12 组上限、重名/空名校验、跨分组移动保留部署位置及 SQLite 二次进程恢复）。
- **10.2** [MainWindow.xaml.cs](src/JerryWorkstation.App/MainWindow.xaml.cs) 悬浮胶囊滑块改用连续 WinUI Composition `Translation.X`（240 ms 单目标关键帧，无 `Grid.SetColumn` 跳变），`ShowPlan` 保留 `_pages` 缓存；[Ui.cs](src/JerryWorkstation.App/Pages/Ui.cs) 消除共享 `AcrylicBrush` 单例生命周期竞态；[TrayIconService.cs](src/JerryWorkstation.App/Services/TrayIconService.cs) 移除 1.8 秒 UI 定时 RPC 并全部迁至后台串行任务队列；[BrandMark.cs](src/JerryWorkstation.App/Controls/BrandMark.cs) 紧凑尺寸（`≤22 px`）关闭扫光动效；[App.xaml](src/JerryWorkstation.App/App.xaml) 将默认焦点框调整为柔和苹果蓝。
- **10.3** 彻底移除左上角固定「方案 A / 方案 B」与冗余分组标签，删除旧 `CartPage.cs`，新增常驻右侧 [GlobalCartPane.cs](src/JerryWorkstation.App/Controls/GlobalCartPane.cs)（任意页面可见、右上角「购物车」按钮随时展开/收起、窄窗自动收起、支持自定义分组增删改复制与组件归类）；悬浮导航精简为居中 5 项，[ComparisonPage.cs](src/JerryWorkstation.App/Pages/ComparisonPage.cs) 支持自由选择任意双分组对比，[PresentationOverlay.cs](src/JerryWorkstation.App/Pages/PresentationOverlay.cs) 按自定义分组动态生成幻灯片；实机 UIA 核验 `CHECK_NO_OLD_AB_OR_LEFT_CHIP: A=True B=True LeftChip=True`、`CHECK_GLOBAL_CART_ON_HOME: Toggle=True AddGroup=True`、`CHECK_CART_GROUP_SWITCH: ActiveGroupSwitched=True`。
- **10.4** 重构 [HomePage.cs](src/JerryWorkstation.App/Pages/HomePage.cs) 一次性建树与 8 槽位原地复用，实机连续 40 次快速切组仅用时 **2,360 ms**（`Responding=True, HasExited=False`），5 项导航快速往返切换 **1,335 ms** 零卡顿；同步精修 [LibraryPage.cs](src/JerryWorkstation.App/Pages/LibraryPage.cs)、[DesignerPage.cs](src/JerryWorkstation.App/Pages/DesignerPage.cs)、[ArchitectureView.xaml.cs](src/JerryWorkstation.App/Controls/ArchitectureView.xaml.cs)、[DesignWire.cs](src/JerryWorkstation.App/Controls/DesignWire.cs)（画布横向间距拓宽至 `304 px` 避免连线标注触碰节点）与 [DeploymentPage.cs](src/JerryWorkstation.App/Pages/DeploymentPage.cs)，已逐页高清截图实检 1466×933、1020×680 窄窗及关闭玻璃/动效静态回退；`v2.3.0` 30 次跨页切换基准（含常驻全局购物车）：712 次回调、中位数 **13.34 ms**、P95 **17.15 ms**、最长回调 **118.38 ms**（较 `v2.2.0` 降 20.1%）、超 33.34 ms 间隔 **5**、进程 CPU **5.73%**（较 `v2.2.0` 降 28.6%）、GPU 3D 引擎 **1.39%**，样本已存至 `docs/measurements/{rendering,hardware}-v2.3.json`。
- **10.5** 已同步更新 [README.md](README.md)、[docs/README.md](docs/README.md)、[Knowledge.md](docs/guides/Knowledge.md)、[MSIX.md](docs/guides/MSIX.md)、[Performance.md](docs/guides/Performance.md)、[CHANGELOG.md](releases/CHANGELOG.md)、[LATEST.md](releases/LATEST.md)、新增自定义分组导出示例 [Professional-CustomGroups.md](docs/examples/Professional-CustomGroups.md) 及三张 `v2.3.0` 高清浅色预览图（[workstation.jpg](docs/assets/workstation.jpg)、[canvas.jpg](docs/assets/canvas.jpg)、[presentation.jpg](docs/assets/presentation.jpg)）；完整执行 `pwsh -NoProfile -File .\tools\Release.ps1 -Version 2.3.0`（0 警告编译、四套测试与 `Knowledge.Tests --live` 31 篇原文 / 32 目标 / 64 处正文全部通过），产出并核验 `releases/v2.3.0/` 全套交付物：
  - `installer/JerryWorkstation-2.3.0.0-x64.msix`（548 文件 / 3,746 块 / 26 项 WinRT 注册，`SignatureMatches = True`，SHA-256 `CDAB737804976AE6F6DEFB56A64A2B61E21D4B623F68F701005308232D6301EB`）+ `.cer` + `.verification.json` + `Install-Msix.ps1`；
  - `portable/JerryWorkstation-2.3.0-win-x64-portable.zip`（535 项，SHA-256 `89A426B30B18BD5216DA09A97CD45D7412D12C185DF3D956F7762D49578AC612`）+ `Install-Portable.ps1`；
  - `source/JerryWorkstation-2.3.0-source.zip`（114 项，SHA-256 见 `releases/v2.3.0/SHA256SUMS.txt` 与 `releases/LATEST.md`）；
  - 已在本机运行 `releases/v2.3.0/portable/Install-Portable.ps1` 将正式安装升级至 `v2.3.0`（`Product=2.3.0 / File=2.3.0.0`），验证开始菜单（`Jerry Workstation | JerryWorkstation.Professional`）与桌面快捷方式双击启动和干净退出（`REMAINING_PROCS=0`），全部归档包与仓库扫描 **0 个私钥、数据库或个人配置文件**。

第五阶段（`v2.3.0`）全部验收通过。

## 第六阶段 · 导航条悬浮精修与全应用苹果级缓冲动效体系（v2.4.0）

针对实机交互反馈彻底修复导航条 Hover 视觉冲突，并为侧边全局购物车开合、首页技能树光标切换/切组、五页定向切换、演示模式出入与幻灯片切换及各页卡片/分组/弹窗补齐统一的 WinUI Composition 缓冲过渡动画，彻底消除任何突兀闪现或骤隐。

- [x] 11.1 升级统一 Composition 缓冲动效引擎（`Visuals.cs`）。引入 Apple 缓出/缓入缓出曲线、可中断单关键帧动画与 `CompositionScopedBatch` 安全退场机制，提供 `Reveal`、`CrossFadeOut`、`ZoomReveal`、`ZoomHide`、`GlideTo`、`AnimateOpacity`、`AnimateScale`、`AnimateTransform` 等原语，全程尊重系统与偏好设置中的动效开关并保持零泄漏静态回退。
- [x] 11.2 彻底修复悬浮导航条 Hover 并补齐壳层/侧边栏/窗口缓冲动画。清除 WinUI 默认 `Button` 灰框 Hover 覆盖，新增独立 Composition `HoverIndicator` 丝滑跟手胶囊与激活态微缩放；重构全局购物车侧边栏为带生成序号防竞争的平滑滑入/滑出缓冲动画（含工作区轻缓让位）；五页切换改为带方向的入场滑入 + 退场淡出缓冲；主窗口首次展现与对话框内容增加轻缓入场缓冲。
- [x] 11.3 重塑首页技能树光标切换缓冲动画与全页面丝滑过渡。在 `HomePage` 新增跟随选中节点的 Composition 柔和光环光标（`_cursorRing` 平滑滑移）及节点悬浮缩放/抬升、光晕、分支透明度、节点连接点与右侧预览卡全链路可中断缓冲动画，切组增加轻盈交错波浪过渡（零 XAML 重建、不回归 40 次快切稳定）；补齐 `GlobalCartPane` 分组切换、`LibraryPage` 筛选与卡片抬升、`DesignerPage`/`ArchitectureView` 节点入场与微悬浮、`ComparisonPage` 分组对照、`DeploymentPage` 区域展开及 `PresentationOverlay` 进出与定向翻页缓冲动画。
- [x] 11.4 全链路实机交互验证、渲染基准复测、`v2.4.0` 文档同步与本机正式升级。实机逐项验证导航条 Hover、侧边购物车开合缓冲、首页技能树悬停/切组缓冲（含 40 次快切压测）、五页切入切出与演示模式进出动画；复测 30 次跨页切换渲染与 CPU/GPU 基准；更新文档、运行 `tools/Release.ps1 -Version 2.4.0`（含 32 项 `--live`）并刷新本机开始菜单与桌面安装。

### 第六阶段验收记录

- **11.1** 在 [Visuals.cs](src/JerryWorkstation.App/Services/Visuals.cs) 实现统一 Apple Composition 动效原语（`EaseOut (0.16,1,0.30,1)`、`EaseInOut`、`Reveal`、`CrossFadeOut`、`ZoomReveal`、`ZoomHide`、`GlideTo`、`AnimateOpacity`、`AnimateScale`、`AnimateTransform`、`WaveIn`），所有退场采用 `CompositionScopedBatch` 安全收口并在 `Motion` 或系统动画关闭时立即静态复位。
- **11.2** 在 [MainWindow.xaml](src/JerryWorkstation.App/MainWindow.xaml) 新增无默认灰框的极简 `DockTab` 模板与独立 `HoverIndicator` 胶囊，[MainWindow.xaml.cs](src/JerryWorkstation.App/MainWindow.xaml.cs) 实现跟手悬停滑移与激活态微缩放、全局购物车侧边栏 `Width` 缓动（`0 ↔ 278 px`）+ 裁剪与淡入滑移开合（连续快切 4 次 `CART_RAPID_TOGGLE_OK: Visible=True`）、五页定向交叉淡入滑出及主窗口/演示模式 `ZoomReveal`/`ZoomHide`；[MainWindow.Commands.cs](src/JerryWorkstation.App/MainWindow.Commands.cs) 为对话框内容补齐 `ZoomReveal` 入场缓冲。
- **11.3** [HomePage.cs](src/JerryWorkstation.App/Pages/HomePage.cs) 新增严格同心（`88×88` / `80×80` 对齐 `-5 px` 节点浮起）跟随光环光标 `_cursorRing` 及 8 槽位全链路可中断 Composition 缓冲过渡、右侧预览卡平滑揭示与切组交错波浪（实机真实 `mouse_event` 中间帧抓拍验证滑移轨迹，40 次快切压测 `2,482 ms`、`Responding=True`）；同步补齐 [GlobalCartPane.cs](src/JerryWorkstation.App/Controls/GlobalCartPane.cs)、[LibraryPage.cs](src/JerryWorkstation.App/Pages/LibraryPage.cs)、[DesignerPage.cs](src/JerryWorkstation.App/Pages/DesignerPage.cs)、[ArchitectureView.xaml.cs](src/JerryWorkstation.App/Controls/ArchitectureView.xaml.cs)、[ComparisonPage.cs](src/JerryWorkstation.App/Pages/ComparisonPage.cs)、[DeploymentPage.cs](src/JerryWorkstation.App/Pages/DeploymentPage.cs) 与 [PresentationOverlay.cs](src/JerryWorkstation.App/Pages/PresentationOverlay.cs) 全链路缓冲过渡；`v2.4.0` 30 次跨页切换基准：712 次回调、中位数 **13.34 ms**、P95 **18.15 ms**、最长回调 **116.53 ms**、超 33.34 ms 间隔 **5**、进程 CPU **6.68%**、GPU 3D 引擎 **1.76%**（`docs/measurements/{rendering,hardware}-v2.4.json`）。
- **11.4** 已同步更新 [README.md](README.md)、[docs/README.md](docs/README.md)、[MSIX.md](docs/guides/MSIX.md)、[Performance.md](docs/guides/Performance.md)、[CHANGELOG.md](releases/CHANGELOG.md)、[LATEST.md](releases/LATEST.md) 及三张 `v2.4.0` 实机高清预览；完整执行 `pwsh -NoProfile -File .\tools\Release.ps1 -Version 2.4.0`（0 警告、四套测试与 `Knowledge.Tests --live` 31 篇原文 / 32 目标 / 64 处正文全部通过），产出并校验 `releases/v2.4.0/` 全套交付物：
  - `installer/JerryWorkstation-2.4.0.0-x64.msix`（548 文件 / 3,747 块 / 26 项 WinRT 注册，`SignatureMatches = True`，SHA-256 `6478BEA2469759AE0183B49714B9D3EED2117566B50CCF53A4AED9FD2F8F42DB`）+ `.cer` + `.verification.json` + `Install-Msix.ps1`；
  - `portable/JerryWorkstation-2.4.0-win-x64-portable.zip`（535 项，SHA-256 `88D8464AD69B371D9ED2505A96AC21CCE9B668300DC855C757E882E38804E81E`）+ `Install-Portable.ps1`；
  - `source/JerryWorkstation-2.4.0-source.zip`（116 项，SHA-256 见 `releases/v2.4.0/SHA256SUMS.txt` 与 `releases/LATEST.md`）；
  - 已实跑 `releases/v2.4.0/portable/Install-Portable.ps1` 将本机正式安装升级至 `v2.4.0`（`Product=2.4.0 / File=2.4.0.0`），验证桌面快捷方式启动与干净退出（`REMAINING_PROCS=0`），全部归档包与仓库安全扫描 `SECURITY_ARCHIVE_HITS=0 / REPO_HITS=0`。

第六阶段（`v2.4.0`）全部验收通过。

## 第七阶段 · 数据一致性、浅色毛玻璃与英文发布（v2.5.0）

从 v2.4.0 继续，保留历史版本和项目。先通过本地验收，再向指定的 GitHub 仓库发布。每项通过后单独标记并写入证据。

- [x] 12.1 保护编辑历史。验证同组加购、移除、部署位置变更后撤销或重做不会覆盖外部编辑，切换项目和分组隔离，保留旧 SQLite 项目。
- [x] 12.2 统一任意两组的对比选择、顺序、保存恢复、Markdown 和只读演示。覆盖三组以上、空组、改名、删除及旧版 A/B。
- [x] 12.3 在白净浅色导航栏实现独立亚克力毛玻璃和可中断动效，实测悬停、快速切换、购物车、窄窗与关闭特效的回退。
- [x] 12.4 使用正常切页路径测量 30 次完整过渡，记录渲染回调、CPU、GPU 和局限，复验优化效果。
- [x] 12.5 核对作者署名、历史文件链接和知识出处。仓库首页、版本说明、安装与升级指引以英文为主，保留中文内容和原有功能。
- [x] 12.6 构建 v2.5.0，执行四套测试和知识库在线复核，验收便携程序、签名 MSIX、证书及归档完整性，记录安装验证范围和个人数据排除结果。
- [x] 12.6a 本机实装与升级。备份并比对本地数据，实装便携版及签名 MSIX，检查版本、快捷方式、启动、存储和退出，区分包身份和便携目录。
- [x] 12.6b 清理实装测试产生的重复桌面入口。仅保留已核验的 MSIX 快捷方式，验证重启后桌面仍只有一个入口，保留便携版程序和数据。
- [x] 12.7 本地验收通过后将源码和文档提交到 luxoep/JerryWorkstation，在 GitHub Release 发布安装包等交付文件，复核远端版本、链接和校验值。

### 第七阶段验收记录

- **12.4** v2.5.0 开启动效和独立 Acrylic，正常切页 30 次，进入和退出计数均为 30。716 次回调，中位数 13.34 ms、P95 18.47 ms、最长 71.56 ms，4 次超过 33.34 ms。CPU 6.62%，最忙 3D 引擎 2.80%。见[渲染原始记录](docs/measurements/rendering-v2.5.json)与[资源记录](docs/measurements/hardware-v2.5.json)。

- **12.1** 核心测试验证历史重算、删除重加、分组和项目边界及 40 步上限，Studio 和 Storage 验证旧数据与跨进程读回。实机拖动 React 后从技术库新增 Nginx，撤销保留 5 项、3 条线。切到拓扑分配到反向代理服务器，再返回重做，部署归属仍正确。

- **12.2** Studio.Tests 七组检查通过。实机将轻量服务与离线桌面（第三组、第二组）并排对比，当前编辑保持在第一组。画面、演示第 8 页、Markdown 对比标题和重启读回一致，导出保留三组的全部 6 张图。

- **12.5** 在线核对目录、31 篇文章、32 个目标和 64 处正文通过。实机导出只有文末一处测试邮箱。修正旧版引用，核对 75 个本地链接目标，更新英文优先 README、MSIX 和升级指南、发布说明及实机截图。中文说明单独保留。

- **12.6** Release 构建无警告、无错误，四套测试含在线知识库通过。签名包校验 548 个文件、3,747 个块和 26 项 WinRT 注册。安装包、便携 ZIP 和源码 ZIP 通过 CRC、SHA-256、源码逐文件比对和隐私扫描。独立签名和本机安装检查见 12.6a。

- **12.3** 独立 AcrylicBrush 实机检查通过。导航悬停和选中状态分离，正常动画路径连续切换 30 次并收起购物车。关闭透明与动效后重开，在 1062 × 685 窗口核对五个入口、对比组与按钮，确认浅色回退。

- **12.6a** 先备份数据，实测签名 MSIX 从 2.4.0.0 正常安装后原位升级到 2.5.0.0。系统返回 Ok、非开发注册，包系列和数据库哈希不变。便携版从 2.4.0 升级，535 项文件校验匹配。分别从两个桌面入口启动并核对进程、版本与退出，两套数据库在升级前均为空，非空项目恢复在隔离库中复验。

- **12.6b** 核对两个快捷方式的实际目标，将便携版快捷方式移入本地备份。从保留的 MSIX 入口启动，系统包版本 2.5.0.0，进程来自 WindowsApps，主窗口正常响应，桌面只剩一个工作台图标。

- **12.7** [GitHub Release v2.5.0](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.0) 对应提交 `7dff408`，已设为最新正式版。8 个附件逐项比对文件大小和 SHA-256，公开 API 与英文文档的下载地址均一致。MSIX、便携包和校验清单的匿名访问均返回 HTTP 200。发布后的本次提交只补充验收记录。

## 第八阶段 · 统一认证安装与 GitHub 分发（v2.5.1）

正式版本只通过同一发布者签名的 MSIX 安装。保留既有功能、中文资料和开发测试环境，正式安装入口统一显示 Jerry Workstation。先核对数据，再执行实装、迁移和公开发布。

- [x] 13.1 调整应用入口和安装助手，确认签名证书、发布者与包身份，正确处理旧快捷方式，桌面无 MSIX 后缀。
- [x] 13.2 统一发布脚本、英文首页、中文版、安装和升级指引。只提供 MSIX 作为客户端分发格式，保留源码、检查脚本和校验材料。
- [x] 13.3 执行 Release 构建、四套测试、在线知识核对、代码签名和文件检查。比对公钥、签名、安装身份、归档及隐私。
- [x] 13.4 本机先备份，再安装、迁移和核对项目与设置。验证新版启动和入口后，移除普通版安装，复查桌面、开始菜单、系统包和项目数据。
- [x] 13.5 GitHub 正式发布、旧版公开入口整理。核对远端代码、版本、附件、英文说明和匿名下载，确保仅保留 MSIX 安装渠道。
- [x] 13.6 统一中英文首页、安装指南和 GitHub 发行说明，仅介绍签名 MSIX 的首次安装、升级与备份。核对线上正文和链接，保留已发布的安装包、证书与历史版本。

### 第八阶段验收记录

- **13.2** 已移除普通版打包与安装脚本。双语首页、安装指南和发布说明的下载链接与 6 个交付文件相符。发布清单只允许 MSIX、公开证书、校验报告、安装助手和源码，实测拒绝额外客户端归档。

- **13.3** Release 构建 0 警告、0 错误，四套测试及在线核对通过（31 篇文章、32 个目标、64 处正文）。原发布者签署的 2.5.1.0 通过 548 项文件、3,747 个数据块校验及 Windows 签名验证。124 个源码文件与工作区逐字节一致，未打入本地设置、项目库或私钥。

- **13.1** Windows PowerShell 5.1 与 PowerShell 7 的只读检查均确认包身份和签名有效。用分发助手实装后，桌面启动目标为同一包的 Professional 入口。实测程序启动可清理指向本包的旧后缀链接，开始菜单由系统注册。

- **13.4** 已备份原始项目库与偏好设置，确认系统重定向目录归属后迁移到当前用户的 LocalState。桌面启动实测 2.5.1.0 从 WindowsApps 运行，状态 Ok，非开发注册。原安装校验通过后已移除，桌面、开始菜单各仅一个 Jerry Workstation。证书信任保留，两份文件与备份散列相同，SQLite 完整性正常，本机存量为 0 个项目。

- **13.5** [GitHub v2.5.1](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.1) 与源码提交 `96f673e` 一致。公开最新版跳转、双语首页和英文安装说明已核对，6 个附件均可匿名下载且 SHA-256 与本地一致。v2.5.0 保留原签名包、校验材料和源码，更新说明和清单。旧普通版 ZIP 和安装脚本已撤下，原下载地址均返回 404。

- **13.6** 已同步中英文首页、安装指南、文档索引、更新日志及两个 GitHub 发行页。8 份文档通过 83 处本地链接及锚点检查。匿名访问双语首页、指南、v2.5.1 与 v2.5.0 发行页均返回 HTTP 200，安装说明只介绍签名 MSIX。两个版本的 12 个附件 ID 与 SHA-256 保持不变。

## 第九阶段 · 项目保护与可控交付（v2.5.2）

基于 v2.5.1 保持既有项目、浅色毛玻璃与签名包身份。逐项核验后再勾选。发布前备份本机数据，仅在确认安装包身份和签名后原位升级。

- [x] 14.1 保护跨组移动。目标重复时阻止覆盖，涉及连线时说明影响并允许取消，核对源、目标和部署位置。
- [x] 14.2 处理 12 组上限。新建、复制、按钮和回车提交均须安全拒绝超限操作，释放名额后可继续。
- [x] 14.3 增加保存冲突检测和单实例管理，验证旧库升级、过期副本、删除后的保存以及重复启动。
- [x] 14.4 增加异常恢复草稿与可校验的安全备份。正常保存、放弃、切换项目时正确处理，恢复失败不覆盖原项目。
- [x] 14.5 演示与 Markdown 共用交付范围，支持当前方案、当前对比、指定分组和全部，核对顺序与草稿隔离。
- [x] 14.6 统一部署拓扑和演示的同区、跨区、待分配统计与明细，保留连线标注。
- [x] 14.7 准确表达需求条件，修复 Markdown 连线标注的特殊字符处理。
- [x] 14.8 隔离只读演示，冻结快照，阻止后台命令，验证退出后正常操作。
- [x] 14.9 补充数据边界、异常操作及界面回归测试，核查浅色布局、动效和知识出处。
- [x] 14.10 更新双语文档，构建签名 MSIX，实机升级、性能复测，发布 GitHub 并核验仓库与发布页的公开 CER、公钥指纹和附件。

### 第九阶段验收记录

- **14.1** Studio 测试通过入边、出边、取消、重复目标、部署位置与撤销快照。隔离窗口实测移动 React 时 10 个已有目标禁用，向其余目标移动提示 1 条关联连线，取消后数量、保存状态不变。

- **14.2** 第 13 组新建与复制、异常名称、释放名额均通过测试。真实 WinUI 窗口确认 12 组时两个入口禁用，11 组时恢复，按钮和回车共用同一提交检查。

- **14.3** 并发升级 v2.5.1 库保留原 JSON，两个实例从同一版本提交仅一次成功，过期更新及已删除记录保存均被拒绝。隔离窗口重复启动时第二进程正常退出，首个编辑器保持运行。

- **14.4** 通过独立存储的草稿、进程重启、十份历史保留、放弃与保存清理、损坏拒绝恢复和备份失败回滚测试。实机隔离窗口 2 秒定时写入，恢复后首个 Ctrl+S 成功保存，原项目和副本具有不同 ID。

- **14.5** 四种交付范围、选择顺序、空组、旧 A/B、快照隔离通过。12 组实机项目选 C/A，仅生成两组共 6 张演示页，导出的 Markdown 正文与摘要均为 C/A，不含内部草稿 B。

- **14.6** 测试覆盖同区、跨区和单端或双端待分配。演示实测一端未分配时显示同区 0、跨区 0、待分配 1，明细与报告一致并保留标注。

- **14.7** 未确认 Windows Server、未限定内网的表述通过回归测试。共用与独有连线标注均测试星号、链接、竖线与尖括号，实机报告内 `**API**` 按字面转义。

- **14.8** 演示快照测试通过。12 组 26 张演示页可达，演示中实测 Ctrl+N/O/S/E 均未打开编辑或导出窗口，Esc 后可正常导出。

- **14.9** Release 0 警告、0 错误，核心、存储、Studio、知识四套测试通过，在线覆盖 31 篇文章、32 个目标、64 处正文。新增 tools/Test-Window.ps1 在隔离目录验证实际 WinUI 五页、浅色、分组上限、定时草稿、只读演示与关闭特效回退。性能记录包含窗口检查工具连接时未完成动画的样本及结束检查会话后两次 30/30 复测。

- **14.10 本机** 原位升级 2.5.1.0 → 2.5.2.0，保留证书与包系列，系统状态 Ok、非开发注册。桌面、开始菜单各一个入口，重复启动仅保留一个进程。升级前本机库为空，迁移后完整性与设置核对通过。另用含项目的旧库验证内容和版本兼容。签名验证覆盖 548 个文件和 3,747 个数据块。见[性能实测](docs/guides/Performance.md)。

- **14.10** [v2.5.2](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2) 对应源码 `61bb4a8`，已设为最新正式版。英文首页、中文首页与发布页均可直接下载 MSIX 和 CER。6 个附件均通过匿名下载与 SHA-256 核对，仓库 `packaging/JerryWorkstation-Professional.cer` 与发布证书、安装包签名者一致且仅含公钥。v2.5.1 的 6 个附件保留并已复核。

## 第十阶段 · Professional 项目管理与专业交付（暂定 v2.6.0）

**根据 v2.5.2 体验反馈，先实施 15.11–15.13。** 原有 15.1–15.10 保留为候选任务。沿用白净透亮的浅色毛玻璃风格、WinUI 3、SQLite 与签名 MSIX 分发方式，保留现有项目和历史记录。

### 本轮 · 双语选型与预制效果

- [x] 15.11 简体中文与 English 可切换并记住偏好。检查各工作区、设置、知识指引、演示和 Markdown，保留用户原文、笔记来源与旧项目数据。
- [x] 15.12 按前端、API、后端、数据库等职责整理技术目录。检查 32 项覆盖、双语搜索、分类筛选、购物车及知识出处。
- [x] 15.13 按已选组件生成可视化预制方案，预览架构、连线和部署建议。确认后才应用，验证取消、保留原方案、重复操作、保存和恢复。

### 优先考虑 · 项目管理与交付保护（P0）

- [ ] 15.1 项目管理中心。支持搜索、复制、归档和还原，验证同名项目可区分、复制后独立编辑、归档后可找回。
- [ ] 15.2 外部备份与跨电脑恢复。支持一键备份到应用目录之外，导入前校验完整性。核对项目、草稿和历史版本，验证损坏备份或重名项目不会覆盖已有数据。
- [ ] 15.3 演示与导出前的隐私检查。支持按次隐藏业务备注和报告署名，核对单组与多组交付内容，保留原始项目及长期偏好。

### 体验增强 · 选型、对比与画布（P1）

- [ ] 15.4 多方案横向对比。保留双栏详情，增加三组及以上的组件、连线和部署位置对比，验证分组顺序、空组、窄窗及 12 组场景。
- [ ] 15.5 架构画布增强。支持多选、框选、对齐和批量操作，验证连线跟随、撤销重做与保存后的位置还原。
- [ ] 15.6 选型决策记录。支持人工填写选择理由、备选方案与风险，在演示和 Markdown 中区分个人判断、工作台建议与知识原文。
- [ ] 15.7 知识库更新检查。识别原文链接失效、标题或章节变更和正文差异，保留可核验的出处与离线指引。
- [ ] 15.8 浅色毛玻璃界面与大型画布性能。实测密集连线下的拖拽、缩放和切组，对照窗口检查工具开启与关闭时的动画完成情况，记录响应时间、CPU 与 GPU 开销。

### 发布准备 · 文档与验收（P2）

- [ ] 15.9 更新中英文文档、导出示例与历史链接，核对仓库公钥证书、发行证书和安装包签名者的一致性，安排换证升级演练。
- [ ] 15.10 完成全量回归、知识出处在线复核与本机签名 MSIX 原位升级测试。核对备份、项目和入口后再发布 GitHub，验证公开下载及校验值。

### 第十阶段体验反馈与验收记录

体验反馈可记录使用场景、操作步骤、实际表现和期望效果。共同确认后再关联任务编号。开始实施后逐项附上验收证据，检查通过才勾选。

- **15.11** 通过四套 Release 测试和 `tools/Test-Window.ps1` 隔离实机检查。英文冷启动、五个工作区、演示及双向切换均正常。保留未保存项目、搜索词、原始笔记链接及手工标注。中英文 Markdown 已验证需求、拓扑统计、用户原文和署名。

- **15.12** `Knowledge.Tests --live` 通过 8 类、32 项、31 篇文章、32 个目标、64 处正文检查。两种界面的中文和英文检索均通过。1004 × 671 窄窗的 10 个筛选入口分两排显示，无文字截断。实机按类别加入 React、ASP.NET Core 和 SQL Server，数据库筛选仅显示 3 款存储引擎。

- **15.13** `Studio.Tests` 验证三套示例、歧义与重复处理、12 组上限、过期预览保护、原有连线与位置保留、SQLite 保存重开。实测取消不加购，确认后得到可编辑的三节点、两条带标注连线的副本，原分组不变。见[双语使用说明](docs/guides/StackPreview.md)。

- **本轮体验包** 本地 x64 MSIX 2.5.2.1 沿用原签名证书。Windows 签名有效，已校验 548 个文件、3,748 个数据块和 26 项 WinRT 注册。仅验证安装包，窗口检查使用独立数据目录。已安装的 v2.5.2 和 GitHub 正式发布未变更。

- **切页复测** 对打包使用的同一份程序运行 `tools/Test-Rendering.ps1`。窗口检查会话连接期间完成 18/30 次退场，关闭会话后两轮均为 30/30，渲染回调间隔 P95 分别为 18.40 和 19.30 ms，最长间隔分别为 192.78 和 193.37 ms。原因仍待排查，15.8 的大型画布性能验收保留。

## 第一阶段验收记录

- **01.2** `dotnet run --project tests/JerryWorkstation.Storage.Tests -c Release` 通过 7 项检查，包括重复初始化、同名隔离、更新恢复、删除和写锁。SQL 资源位于 `src/JerryWorkstation.Storage/Sql/`。
- **01.1** Windows x64 上执行 `dotnet build JerryWorkstation.sln -c Release`，五个项目通过，0 警告、0 错误。
- **02.1** `dotnet run --project tests/JerryWorkstation.Core.Tests -c Release` 通过 6,912 组手动组合、64 组推荐条件和人工覆盖断言。
- **02.3** 核心测试通过中文、特殊字符、长名称、UTF-8、邮箱开关及 8 个并发同名导出检查。已复核 [示例](docs/archive/技术选型方案%20-%20仓库管理系统%20%28v1%29.md)。
- **03.1** 已在 WinUI 窗口核对品牌、四层技术组件和四枚操作图标，已检查 [多尺寸预览](docs/assets/icons.png) 并用 Windows 原生图标接口验证 ICO 的 7 档尺寸。
- **03.3** 已核对选型使用内存目录，SQLite 与导出在 `Task.Run` 中执行同步磁盘操作。独占写锁让出调用线程的测试及同名并发写入测试均通过。界面过渡使用 Windows Composition，正常模式没有逐帧回调。
- **02.2** 通过实际窗口在独立数据库中创建两个中文项目。离线推荐切到 WinUI 3，另一个项目手选 SQLite 触发写入风险。分别验证重启自动载入、列表打开、选型还原和 Markdown 内容。
- **03.2** 实机检查 100% 缩放的 1424 × 895 客户区、默认玻璃效果和四层图标，在独立设置中关闭玻璃与动效后确认实色面板、文字对比度及项目状态。
- **03.4** 交付版实测 30 次切换，渲染回调间隔 P95 为 13.84 ms。6 秒采样中进程 CPU 占整机容量 3.17%，最忙 3D 引擎平均利用率 1.57%。[测试方法和原始记录](docs/guides/Performance.md) 说明了这些指标与显示器实际帧率的区别。
- **04.1** 自包含发布目录 `artifacts/JerryWorkstation-win-x64/` 已通过窗口启动、小窗口布局、保存退出与导出检查。发布步骤会校验 XBF 与 PRI 资源。ZIP 共 523 个条目，全部通过 CRC 校验，不含个人设置或项目数据库。[使用和构建说明](README.md) 已就绪。

第一阶段 10 项验收通过。下一轮增加功能或发现回归时，先在上方补充或重新打开对应条目。
