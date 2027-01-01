# Jerry Workstation changelog

## v2.5.2.1 · Professional preview

[Preview downloads](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2.1) · [Release notes](RELEASE-v2.5.2.1.md) · [Guide](../docs/guides/StackPreview.md)

The preview adds a saved English or Simplified Chinese preference, bilingual search across eight categories, and editable architecture previews for the selected stack. The stable release remains v2.5.2.

体验版支持中英文切换、八类技术检索和可编辑的预制架构。确认后才创建分组，保留原方案。正式版仍为 v2.5.2。

## v2.5.2 · Professional for Windows 11 x64

[Signed MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.msix) · [Public certificate](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.cer) · [Installation guide](../docs/guides/MSIX.md) · [Release notes](RELEASE-v2.5.2.md)

- The cart blocks duplicate destinations, confirms moves that remove connections and offers immediate undo. It disables add and duplicate at 12 groups.
- A workspace reuses its editor. The app detects conflicting saves and preserves drafts and up to ten previous versions per project. [Recover a copy](../docs/guides/MSIX.md#recover-a-project)
- Presentations and Markdown exports use the chosen groups. A read-only presentation keeps its own snapshot. Shared project notes remain visible across scopes.
- Deployment totals distinguish pending connections, requirement labels avoid assuming the hosting environment and Markdown summaries preserve connection labels as text.

### 中文摘要

v2.5.2 增加跨组移动保护与撤销、分组上限提示、保存冲突检测和[项目恢复](../docs/guides/MSIX.md#恢复项目)。演示与导出可以限定方案范围。只读演示使用独立快照，部署统计区分待分配连线，需求条件与报告标注更准确。

## v2.5.1 · Professional for Windows 11 x64

[Archived release notes](RELEASE-v2.5.1.md)

- **Distribution.** The signed MSIX is now the only Windows installer. The source archive remains available for review and development.
- **Upgrades.** The package identity and signing certificate carry over from 2.5.0. Both Start and the desktop display **Jerry Workstation**.
- **Projects.** Save your work, close the app and [back up your data](../docs/guides/MSIX.md#back-up-your-data) before updating in place.

### 中文摘要

v2.5.1 仅提供签名 MSIX，沿用原有包身份和签名证书。开始菜单和桌面均显示 **Jerry Workstation**。从 v2.5.0 升级时，请保存项目、退出应用并[备份数据](../docs/guides/MSIX.md#备份数据)，然后双击 MSIX，选择「更新」。

## v2.5.0 · Professional for Windows 11 x64

[Archived release notes](RELEASE-v2.5.0.md)

- **Project integrity.** Cart and deployment edits stay intact when you revisit the canvas and use undo or redo.
- **Comparison.** Save the left and right groups you want to compare. The on-screen review, Markdown summary and presentation follow that selection.
- **Navigation.** The tab bar has a separate acrylic surface, with a light, opaque fallback. The rendering benchmark now exercises the navigation transitions used during regular work.
- **Documentation.** The project overview and installation instructions open in English. [Chinese documentation](../README.zh-CN.md) remains available. The application interface is in Simplified Chinese.

### 中文摘要

v2.5.0 保护购物车和部署位置的改动，统一对比页、Markdown 摘要和演示使用的方案组合与左右顺序，加入独立亚克力导航栏，并按日常切页流程采样。新增英文首页和安装说明，保留中文文档。

## 历史版本

本机构建结果按版本保存在 `releases/v<版本号>/` 下。GitHub 可下载文件见 [Releases](https://github.com/luxoep/JerryWorkstation/releases)。

## v2.4.0（2026-12-26）

- **彻底修复悬浮导航条 Hover 视觉冲突**：为顶部 5 项导航按钮构建极简无灰框 `DockTab` 控件模板，彻底根除 WinUI 3 默认 `PointerOver` 灰框叠加；新增独立 Composition `HoverIndicator` 柔光悬停胶囊平滑跟手滑移，并在悬停激活项时呈现细腻微抬升反馈。
- **全局购物车平滑侧边栏动画**：升级右侧全局购物车开合为带裁剪保护与生成序号防竞争的真实 `Width` 缓动动画（`0 ↔ 278px`，配合 `ZoomReveal` / `ZoomHide` 淡入滑移），主工作区同步平滑让位零跳变，连续快速开关 4 次稳定复位。
- **首页技能树光标滑移与全应用 Apple 缓冲动效体系**：升级 [Visuals.cs](../src/JerryWorkstation.App/Services/Visuals.cs) 统一 Composition 缓冲原语；首页技能树新增严格同心的跟随光环光标 `_cursorRing` 及节点浮起缩放、光晕、分支透明度、连接点、右侧预览卡与切组交错波浪缓冲（40 次快切仅 2.48 秒零卡死）；五页切换改为定向交叉淡入滑出；演示模式进出与翻页、购物车分组切换、组件库筛选与卡片抬升、架构画布节点入场、方案对比、部署拓扑区域展开与弹窗内容全面接入丝滑缓冲过渡（30 次跨页切换最长回调降至 `116.53 ms`，GPU 3D 平均利用率仅 `1.76%`）。

## v2.3.0（2026-12-26）

- **常驻全局购物车与自定义方案分组**：取消左上角固定「方案 A / 方案 B」，改为在任意页面右侧常驻可见、可随时展开/收起的「全局购物车」面板；核心领域模型新增 `PlanGroup` 支持自由新建、重命名、复制、删除自定义分组（最多 12 组）及跨分组移动/复制组件，100% 向后兼容旧版 A/B SQLite 项目与 Markdown 导出；「方案对比」支持自由挑选任意两个自定义分组并排对照，「演示模式」自动按自定义分组动态生成幻灯片。
- **彻底修复悬浮导航动画与首页切组卡死**：顶部悬浮导航精简为居中 5 项，胶囊滑块重写为连续 WinUI Composition `Translation.X` 动画（消除 `Grid.SetColumn` 跳变与连续点击闪烁）；重构 `HomePage` 一次性构建 8 节点树并原地复用槽位切换（零 `Children.Clear()`、零 `_centerBrand` 重挂、零悬停 `Measure()`），实机连续 40 次快速切组仅 2.36 秒零无响应。
- **渲染/卡顿根因清理与紧凑秀气 Apple 精修**：消除跨隐藏页面共享 `AcrylicBrush` 的生命周期竞态与多层渐变重绘，将 `TrayIconService` 的 Explorer RPC 全部迁至后台串行队列并移除 1.8 秒 UI 线程定时器，全应用统一收紧顶栏、悬浮导航、卡片、画布节点与标签通道比例，并将默认焦点外框优化为柔和苹果蓝；30 次跨页切换 CPU 占用较 `v2.2.0` 下降 28.6%（`8.02% → 5.73%`），最长建页尖峰下降 20.1%（`148.21 ms → 118.38 ms`），GPU 3D 平均利用率仅 1.39%。

## v2.2.0（2026-12-26）

- **开始菜单与桌面快捷方式自动化**：新增纯 COM `ShortcutService`（自动绑定 `AppUserModelID` 与 `Brand.ico`）、旧版安装脚本（已于 v2.5.1 停止分发）、升级 `Install-Msix.ps1` 安装后自动创建桌面快捷方式与核验开始菜单，并在「偏好设置」与系统托盘菜单提供一键同步入口。
- **全链路统一图标与动态品牌图标**：基于现有 `J>` 标志升级苹果质感渐变、高光描边与星光点，重建 7 档 `Brand.ico`（16–256 px）、3 套状态托盘图标与 11 枚 MSIX 高分/unplated 图标；新增 WinUI Composition 动态矢量控件 `BrandMark`（玻璃扫光、星光呼吸、已就绪薄荷青 / 未保存琥珀金 / 演示天际蓝状态联动，关闭动效时静默回退），统一覆盖标题栏、底部状态栏、首页树根与演示模式。
- **系统托盘状态栏图标同步**：新增轻量 Win32 `TrayIconService`（同步 `AppUserModelID` 与 `WM_SETICON`，随状态柔和切换同源托盘图标并显示项目状态提示，支持单击唤起窗口与右键快捷菜单，退出零残留）。

## v2.1.0（2026-12-26）

- **目录治理与版本管理**：建立 `releases/` 分发目录与分层 `docs/` 文档中心，引入 `version.json` + `Directory.Build.props` 单一版本真源及 `tools/Release.ps1`、`Install-Msix.ps1` 一键流水线。
- **知识库扩充至 32 项**：新增 8 项来自 `https://luxoep.github.io/zh-Hans/docs/` 的真实文章出处（LightGBM、ONNX Runtime、Lucene.NET、向量检索与 RAG、React Router v8、JWT Bearer、ADO.NET、SOLIDWORKS PDM），首页星光树对齐 `01 / 04`–`04 / 04`。
- **专业架构画布增强**：新增连线语义标注（同步呈现在画布曲线中点、对比页与 Mermaid 图）、撤销/重做（`Ctrl+Z` / `Ctrl+Y`）、20px 网格吸附开关与节点右键快捷菜单。
- **演示模式（Presentation Mode）**：新增白净透亮只读演示模式（`F5` 进入、`Esc` 退出），支持多页聚焦幻灯片、只读知识出处浮卡与按需数据流微光动画，并在界面中展示当前版本号。
- **实机 MSIX 注册与升级验证**：在 Windows 11 x64 实机验证 `2.0.0.0 → 2.1.0.0` 包身份注册、独立 `LocalState` SQLite 跨升级读写与启动验收。

## v2.0.0（2026-12-26）

- 全新白净透亮浅色 Apple 风格 UI、六页悬浮毛玻璃导航、首页动态星光技术栈树。
- 无预设购物车模式（A/B 独立双方案）、自由拖拽与有向连线架构画布、并排方案对比、部署拓扑图与四图 Mermaid Markdown 导出（支持文末「联系作者」署名）。
- 24 项技术与 `https://luxoep.github.io/zh-Hans/docs/` 在线正文核验对接。
- 全局画刷/亚克力材质与六页控件池化复用优化（30 次跨页切换 P95 回调间隔 13.63 ms、CPU 4.73%）。
- 首次交付自签名 x64 MSIX 安装包和源码归档。

## v1.0.0（2026-12-26）

[第一版使用说明](../docs/archive/README-v1.md)

- 初版四层技术选型工作台（WinUI 3 + SQLite + Markdown 导出）。
