# Jerry Workstation

**Professional 2.5.2 stable** · Windows 11 x64 · WinUI 3 · SQLite · [简体中文](README.zh-CN.md)

Turn a requirements discussion into an architecture you can present and a Markdown report your team can review. Explore technologies, sketch connections, and compare deployment choices in one Windows desktop app.

**[Bilingual preview 2.5.2.1](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2.1)** · [Signed MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/JerryWorkstation-2.5.2.1-x64.msix) · [Public CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/JerryWorkstation-2.5.2.1-x64.cer) · [Checksums](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/SHA256SUMS.txt) · [Try the preview](docs/guides/StackPreview.md)

Switch between English and Simplified Chinese, browse eight technology categories and preview a connected stack before creating a new group. The preview updates the same app. [Back up your projects](docs/guides/MSIX.md#back-up-your-data) first.

### Stable downloads · 2.5.2

**[Download signed MSIX · 2.5.2.0](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.msix)** · **[Download public certificate · CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.cer)** · [CER from the repository](https://github.com/luxoep/JerryWorkstation/raw/refs/heads/main/packaging/JerryWorkstation-Professional.cer)

[Checksums](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/SHA256SUMS.txt) · [All downloads](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2) · [Installation guide](docs/guides/MSIX.md) · [Sample report](docs/examples/Professional-CustomGroups.md)

![The technology tree with a React use case, article link and three project options in the cart](docs/assets/workstation.jpg)

## Install on Windows 11 x64

The stable interface and report headings are in **Simplified Chinese**. The preview adds English and keeps the original Chinese references. The MSIX includes the .NET and Windows App SDK runtimes.

- **First install.** Download the MSIX and one copy of the public CER above. Check both files against [SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/SHA256SUMS.txt) and confirm the certificate fingerprint independently. If this PC has not yet trusted that certificate, [import it](docs/guides/MSIX.md) into **Local Machine → Trusted People**. This requires administrator approval and affects all users. In your usual Windows account, double-click the MSIX and choose **Install**.
- **Upgrade from 2.5.1 or 2.5.0.** Save your work, close the app and [back up your data](docs/guides/MSIX.md#back-up-your-data). Verify the new MSIX, then double-click it and choose **Update**. The package identity and signing certificate are unchanged. Skip the import if Windows still trusts this certificate.

## Try a design review

1. **Explore** the four sets of eight technologies on the home tree. Hover over a node to see its use case, then open the article behind it. The [catalog](docs/guides/Knowledge.md) maps 32 entries to 31 articles in [Jerry’s developer notes](https://luxoep.github.io/zh-Hans/docs/intro).
2. **Collect** components in the cart. For a web project, try React, ASP.NET Core and SQL Server. Duplicate the group and use a different host in the copy. A project can hold up to 12 groups.
3. **Draw** directed connections and label them, for example `HTTPS / JSON`. Drag nodes, snap to the grid or fit the diagram to the window. A connection counts as pending until both endpoints have deployment locations. The remaining connections are classified as local to one zone or crossing zones.
4. **Compare** the two groups in the order you want to present. Save with **Ctrl+S**. The comparison order is independent of the group you are editing.
5. **Present** with **F5** or export a UTF-8 Markdown report with **Ctrl+E**. The report includes sources, review items and Mermaid diagrams. Connection labels appear as literal text in the comparison summary.

A single group opens directly. With multiple groups, the current comparison is selected by default. You can choose the active group, a custom selection or all groups instead. For example, comparing C and A keeps B out of the slides and report. Check the selected groups and shared project notes before presenting. Check the optional **联系作者** contact footer before sending a report.

Presentations use a read-only snapshot. Editing shortcuts are unavailable until you press **Esc** to return.

![Architecture canvas with labeled connections and the cart beside it](docs/assets/canvas.jpg)

<details>
<summary>View the read-only presentation</summary>

![A presentation slide for walking through an architecture with a client](docs/assets/presentation.jpg)

</details>

## Safe editing and recovery

- **Move between groups.** A group that already contains the same component is disabled as a destination. For connected components, review how many links the move will remove. The deployment location follows the component. Use **撤销移动** immediately to reverse the move before another design change. At 12 groups, adding and duplicating are disabled until you remove a group.
- **Save and recover.** Reopening the same workspace activates the existing editor. If a saved project changed elsewhere, choose **另存副本** to keep both versions. The editor batches draft writes over about two seconds and keeps up to ten previous saved versions per project. Open **恢复草稿或历史版本** in the toolbar, select an entry and choose **恢复为副本**. Verify the recovered copy and press **Ctrl+S** to keep it.
- **Canvas history.** Undo and redo cover up to 40 edits in the current group. Switching projects or groups starts a fresh history. Transparency and animation follow the preferences for the app and Windows accessibility.

[Release notes](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2) · [Version history](releases/CHANGELOG.md) · [Performance measurements](docs/guides/Performance.md)

## Your project files

Design, comparison, presentation and export work offline. Opening an article or requesting a source check uses the network. The app stores projects in `projects.sqlite3`, local recovery history in `projects.sqlite3.recovery.sqlite3` and preferences in `settings.json`. The optional contact address lives in local preferences. Check the **联系作者** section before sharing an exported report.

Close the app and back up `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState` before upgrading or uninstalling. Reports default to `Jerry Workstation` inside your Windows Documents folder.

## Build from source

Use the [preview source](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2.1/JerryWorkstation-2.5.2.1-source.zip) or [stable source](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2-source.zip). The main branch includes the preview features. See the [preview build settings](docs/guides/StackPreview.md#build-the-preview) for the version overrides. Use Windows x64, the .NET 8 SDK, Visual Studio with Windows app development tools, the Windows SDK and PowerShell 7.2 or later. The first restore needs access to NuGet.

```powershell
dotnet build JerryWorkstation.sln -c Release
foreach ($suite in 'Core', 'Storage', 'Studio', 'Knowledge') {
    dotnet run --project "tests/JerryWorkstation.$suite.Tests" -c Release --no-build
    if ($LASTEXITCODE) { throw "$suite tests failed" }
}
```

To check the live articles, run `dotnet run --project tests/JerryWorkstation.Knowledge.Tests -c Release --no-build -- --live`. Local release builds use [Release.ps1](tools/Release.ps1), which also handles versioning, signing and packaging. See the [build guide](docs/guides/MSIX.md#build-a-local-release) before running it.

[Documentation](docs/README.md) · [Application](src/JerryWorkstation.App/) · [Core](src/JerryWorkstation.Core/) · [SQL](src/JerryWorkstation.Storage/Sql/) · [Tests](tests/) · [Development plan](PLAN.md)
