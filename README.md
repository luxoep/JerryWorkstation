# Jerry Workstation

**Professional 2.5.1** · Windows 11 x64 · WinUI 3 · SQLite · [简体中文](README.zh-CN.md)

Turn a requirements discussion into an architecture you can present and a Markdown report your team can review. Explore technologies, sketch connections, and compare deployment choices in one Windows desktop app.

**[Download signed MSIX · 2.5.1.0](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.msix)** · [All downloads](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.1) · [Installation guide](docs/guides/MSIX.md) · [Sample report](docs/examples/Professional-CustomGroups.md)

![The technology tree with a React use case, article link and three project options in the cart](docs/assets/workstation.jpg)

## Install on Windows 11 x64

The interface, knowledge articles and report headings are in **Simplified Chinese**. The MSIX includes the .NET and Windows App SDK runtimes.

1. Save your work, exit the app and back up your data. Download the [MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.msix) and [public certificate](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.cer). Check both against [SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/SHA256SUMS.txt) and verify the certificate fingerprint independently.
2. If the certificate is new to this PC, follow the [Windows import guide](docs/guides/MSIX.md). Install the verified certificate in **Local Machine → Trusted People** only. First-time trust requires administrator approval and affects everyone on the PC.
3. In your everyday Windows account, double-click the MSIX to install or update. **Moving from a portable copy?** Turn off automatic launch and [copy your projects before first launch](docs/guides/MSIX.md#move-projects-from-a-legacy-installation).

## Try a design review

1. **Explore** the four sets of eight technologies on the home tree. Hover over a node to see its use case, then open the article behind it. The [catalog](docs/guides/Knowledge.md) maps 32 entries to 31 articles in [Jerry’s developer notes](https://luxoep.github.io/zh-Hans/docs/intro).
2. **Collect** components in the cart. For a web project, try React, ASP.NET Core and SQL Server. Duplicate the group and use a different host in the copy. A project can hold up to 12 groups.
3. **Draw** directed connections and label them, for example `HTTPS / JSON`. Drag nodes, snap to the grid, or fit the whole diagram to the window. Assign deployment locations to see which connections cross boundaries.
4. **Compare** the two groups in the order you want to present. Save with **Ctrl+S**. Version 2.5 keeps the selected pair and its order in the project, presentation and report summary.
5. **Present** the read-only slides with **F5**, then press **Esc** to return. **Ctrl+E** exports a UTF-8 Markdown report with sources, review items and Mermaid diagrams.

![Architecture canvas with labeled connections and the cart beside it](docs/assets/canvas.jpg)

<details>
<summary>View the read-only presentation</summary>

![A presentation slide for walking through an architecture with a client](docs/assets/presentation.jpg)

</details>

## What changed in 2.5

- Version 2.5.1 ships as a signed MSIX only. It keeps the 2.5.0 package identity and uses **Jerry Workstation** for both Start and the desktop.
- Canvas history keeps up to 40 edits for the current group. If you move a node, add a component and then undo the move, the new component stays in the cart. Switching projects or groups starts a fresh history.
- A saved comparison stays consistent when projects contain three or more groups. Selecting the group in the opposite column swaps the two sides.
- The floating tab bar uses its own acrylic material. Transparency and motion follow app preferences and Windows accessibility settings.

[Release notes](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.1) · [Version history](releases/CHANGELOG.md) · [Performance measurements](docs/guides/Performance.md)

## Your project files

Design, comparison, presentation and export work offline. Opening an article or requesting a source check uses the network. The app stores projects in `projects.sqlite3` and preferences in `settings.json`. The optional contact address lives in local preferences. Check the **联系作者** section before sharing an exported report.

Close the app and back up `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState` before upgrading or uninstalling. If you used an older portable copy, follow the [migration steps](docs/guides/MSIX.md#move-projects-from-a-legacy-installation) before removing it. Reports default to `Jerry Workstation` inside your Windows Documents folder.

## Build from source

Open the [source archive](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1-source.zip) or clone the repository. Use Windows x64, the .NET 8 SDK, Visual Studio with Windows app development tools, the Windows SDK and PowerShell 7.2 or later. The first restore needs access to NuGet.

```powershell
dotnet build JerryWorkstation.sln -c Release
foreach ($suite in 'Core', 'Storage', 'Studio', 'Knowledge') {
    dotnet run --project "tests/JerryWorkstation.$suite.Tests" -c Release --no-build
    if ($LASTEXITCODE) { throw "$suite tests failed" }
}
```

To check the live articles, run `dotnet run --project tests/JerryWorkstation.Knowledge.Tests -c Release --no-build -- --live`. Local release builds use [Release.ps1](tools/Release.ps1), which also handles versioning, signing and packaging. See the [build guide](docs/guides/MSIX.md#build-a-local-release) before running it.

[Documentation](docs/README.md) · [Application](src/JerryWorkstation.App/) · [Core](src/JerryWorkstation.Core/) · [SQL](src/JerryWorkstation.Storage/Sql/) · [Tests](tests/) · [Development plan](PLAN.md)
