# Bilingual catalog and stack preview

**[Professional 2.5.2.1 preview](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2.1)** · [MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/JerryWorkstation-2.5.2.1-x64.msix) · [CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/JerryWorkstation-2.5.2.1-x64.cer) · [Checksums](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/SHA256SUMS.txt) · [Installation](MSIX.md) · [中文使用说明](#双语选型和预制效果)

Open the gear menu and choose **语言 / Language → English → Save settings**. The five workspaces, cart, presentation and Markdown report use the selected language. The app remembers it on this PC. The default is Simplified Chinese. Project names, group names, notes and existing link labels keep their original wording. Original article titles and source checks remain in Chinese.

## Try a web application

1. In **Catalog**, choose **Frontend → React**, **API → ASP.NET Core** and **Database → SQL Server**. Add each component to the same group. Search accepts Chinese or English terms in either language.
2. In the cart, select **Preview stack**. Check the proposed React → ASP.NET Core → SQL Server path, the protocols and the suggested locations. These are editable workstation suggestions. The source links explain each component.
3. **Cancel** leaves the original untouched. **Create new group** opens an editable copy on the canvas. Identical designs reopen without creating a duplicate. At the 12-group limit you can preview and reopen matches.
4. Check **Topology**, adjust the links and locations, then save with **Ctrl+S**. To share just the new group, choose **Current group** in **F5** or **Ctrl+E**. Check shared business notes and any optional contact footer before sharing.

With an empty group, **Explore starters** offers a web application, a local desktop app and a Python API. With existing selections, preview uses only those components. Ambiguous links are left for manual editing. The preview produces an editable design diagram.

## 双语选型和预制效果

[下载 v2.5.2.1 体验版](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2.1)，按[中文安装说明](MSIX.md#中文安装说明)核对并升级。点击右上角齿轮，在 **语言 / Language** 中选择 **简体中文** 或 **English**，保存后立即生效，重启后保留。演示和 Markdown 跟随界面语言。项目名称、分组名称、业务说明和原有连线标注保持原文。笔记标题和在线复核内容保留中文，便于对照出处。

1. 在「技术选型」依次选择「前端」的 React、「API」的 ASP.NET Core 和「数据库」的 SQL Server，加入同一分组。中英文界面均支持两种语言的关键词。[查看完整分类及出处](Knowledge.md)
2. 点击购物车底部的「预览选型效果」，或从画布进入「预制效果」。预览中会列出建议连线、已存在的连线、部署位置和组件原文。
3. 「取消」保留原状。「创建方案副本」会在新分组中排列节点，保留手工连线和已分配的位置。已有相同方案时直接打开。达到 12 组后仍可预览和打开相同方案。
4. 在画布和部署拓扑中调整副本，按 **Ctrl+S** 保存。只想分享新分组时，按 **F5** 或 **Ctrl+E** 并选择「当前方案」。分享前请检查项目共用的业务说明和可选的报告署名。

空分组可通过「浏览预制示例」试用 Web 业务系统、本地桌面、Python 接口。已有选型时只用当前分组的组件，多个候选接口或数据库之间不自动猜测连接。预制效果用于预览和编辑架构，具体连线与位置是工作台建议，实际部署前需要核实。

## Build the preview

The tag `v2.5.2.1` contains this preview's source. The default release configuration and [stable index](../../releases/LATEST.md) still describe v2.5.2. Use the following overrides from the repository root with the [Windows build prerequisites](../../README.md#build-from-source). Keep preview output separate from stable packages.

体验版源代码使用标签 `v2.5.2.1`。默认发布配置仍指向正式版，构建体验版请使用以下参数和独立输出目录。自行签名生成的证书可能与项目发布者不同。

```powershell
$preview = 'artifacts/preview/2.5.2.1'
dotnet publish src/JerryWorkstation.App -c Release -r win-x64 --self-contained true `
    -p:Version=2.5.2-preview.1 -p:AssemblyVersion=2.5.2.1 -p:FileVersion=2.5.2.1 `
    -p:InformationalVersion=2.5.2.1 -p:WindowsAppSDKSelfContained=true -p:DebugType=None `
    -o "$preview/publish"
if ($LASTEXITCODE) { throw 'Publish failed' }
./tools/Packaging/Build-Msix.ps1 -PublishDirectory "$preview/publish" `
    -OutputDirectory "$preview/installer" -Version 2.5.2 -MsixVersion 2.5.2.1
```
