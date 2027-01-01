# Jerry Workstation documentation

[English overview](../README.md) · [简体中文](../README.zh-CN.md) · [Professional 2.5.2 for Windows](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2)

| I want to… | Start here |
| --- | --- |
| Try the development preview | [Language, categories and stack previews](guides/StackPreview.md) |
| Install or update Jerry Workstation | [Signed MSIX installation and upgrades](guides/MSIX.md) |
| Download the public certificate | [Release CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.cer) · [Repository CER](https://github.com/luxoep/JerryWorkstation/raw/refs/heads/main/packaging/JerryWorkstation-Professional.cer) |
| Recover an interrupted edit | [Drafts and saved versions](guides/MSIX.md#recover-a-project) |
| Choose which groups to show or export | [Design review](../README.md#try-a-design-review) |
| Back up projects and settings | [Back up your data](guides/MSIX.md#back-up-your-data) |
| Find the source behind a component | [Catalog and article references](guides/Knowledge.md) · [Jerry’s developer notes](https://luxoep.github.io/zh-Hans/docs/intro) |
| Read a sample export | [Custom groups](examples/Professional-CustomGroups.md) · [Classic A/B](examples/Professional-AB.md) |
| Preview the app | [Home](assets/workstation.jpg) · [Canvas](assets/canvas.jpg) · [Presentation](assets/presentation.jpg) · [Icons](assets/icons.png) |
| Inspect performance data | [Measurement method](guides/Performance.md) · [Raw JSON](measurements/) |
| Review previous versions | [Changelog](../releases/CHANGELOG.md) · [Original guide](archive/README-v1.md) |

The preview supports English and Simplified Chinese. The stable app, article collection, sample reports and historical records use Simplified Chinese. The installation guide is bilingual.

---

# 文档中心 · Jerry Workstation

本目录按职责分层管理项目文档、示例、视觉预览、性能样本与历史归档，避免与可分发的安装包混淆。

> [签名 MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.msix) · [公钥证书 CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.cer) · [仓库证书](https://github.com/luxoep/JerryWorkstation/raw/refs/heads/main/packaging/JerryWorkstation-Professional.cer) · [校验清单](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/SHA256SUMS.txt) · [全部附件](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2) · [恢复项目](guides/MSIX.md#恢复项目)

## 目录总览

[v2.5.2.1 体验版](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2.1)的语言设置、分类与预制示例见[双语选型和预制效果](guides/StackPreview.md#双语选型和预制效果)。

| 目录 / 文件 | 状态 | 说明 |
| --- | --- | --- |
| [`guides/Knowledge.md`](guides/Knowledge.md) | 现行 | 技术组件与 [Jerry 开发笔记](https://luxoep.github.io/zh-Hans/docs/intro) 出处清单与在线核验命令 |
| [`guides/MSIX.md`](guides/MSIX.md) | 现行 | Windows x64 MSIX 自签名安装包校验、证书信任范围与实机安装/升级说明 |
| [`guides/Performance.md`](guides/Performance.md) | 现行 | 30 次跨页切换渲染回调间隔、CPU 与 GPU 3D 引擎实测对比 |
| [`examples/Professional-CustomGroups.md`](examples/Professional-CustomGroups.md) | 现行 | Professional v2.3.0 自定义方案分组导出示例（含带标注连线与多分组 Mermaid 架构/部署拓扑图） |
| [`examples/Professional-AB.md`](examples/Professional-AB.md) | 兼容示例 | 经典 A/B 双方案导出示例（含 4 张 Mermaid 架构与部署拓扑图） |
| [`assets/workstation.jpg`](assets/workstation.jpg) | 现行 | 紧凑浅色 Apple 风格首页动态技术栈树（同心光环光标）与常驻全局购物车实机预览 |
| [`assets/canvas.jpg`](assets/canvas.jpg) | 现行 | 专业架构画布与全局购物车实机预览（含居中连线语义标签、网格吸附与撤销/重做） |
| [`assets/presentation.jpg`](assets/presentation.jpg) | 现行 | 面向观众的只读演示模式实机预览（按自定义方案分组动态生成幻灯片） |
| [`assets/icons.png`](assets/icons.png) | 现行 | 品牌与功能系列图标多尺寸预览 |
| [`measurements/`](measurements/) | 现行 | 性能采样原始 JSON（渲染回调、CPU、GPU 及历史基线） |
| [`archive/README-v1.md`](archive/README-v1.md) | 历史归档 | 第一版（v1.0.0）四层固定选型说明 |
| [`archive/技术选型方案 - 仓库管理系统 (v1).md`](archive/技术选型方案%20-%20仓库管理系统%20%28v1%29.md) | 历史归档 | 第一版 Markdown 导出示例 |
