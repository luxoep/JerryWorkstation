# Jerry Workstation

**Professional 2.5.0** · Windows 11 x64 · WinUI 3 · SQLite · [简体中文](README.zh-CN.md)

Turn a requirements discussion into an architecture you can present and a Markdown report your team can review. Explore technologies, sketch connections, and compare deployment choices in one Windows desktop app.

**[Download the portable ZIP](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0-win-x64-portable.zip)** · [All downloads](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.0) · [Installation guide](docs/guides/MSIX.md) · [Sample report](docs/examples/Professional-CustomGroups.md)

![The technology tree with a React use case, article link and three project options in the cart](docs/assets/workstation.jpg)

## Choose a Windows build

The app interface, knowledge articles and generated report headings are in **Simplified Chinese**. The self-contained builds include the .NET and Windows App SDK runtimes.

| Build | Best for | How to start |
| --- | --- | --- |
| [Portable ZIP · 2.5.0](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0-win-x64-portable.zip) | Trying the app or using it daily | Extract the entire folder and open `JerryWorkstation.exe`. Keep the supporting files beside it. |
| [Per-user setup](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/Install-Portable.ps1) | Installing under your Windows profile | Place this optional script next to the portable ZIP, then run `.\Install-Portable.ps1` in PowerShell. It creates Start menu and desktop shortcuts without administrator privileges. |
| [MSIX · 2.5.0.0](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0.0-x64.msix) | Testing Windows package installation and updates | This build is self-signed. Read the [certificate and installation guide](docs/guides/MSIX.md) before changing machine-wide trust. |
| [Source ZIP](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0-source.zip) | Reviewing or building the app | Open `JerryWorkstation.sln` on a Windows development machine. |

Check downloads against [SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/SHA256SUMS.txt). Save your work and exit the app before upgrading. Portable and MSIX builds keep separate data folders.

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

- Canvas history keeps up to 40 edits for the current group. If you move a node, add a component and then undo the move, the new component stays in the cart. Switching projects or groups starts a fresh history.
- A saved comparison stays consistent when projects contain three or more groups. Selecting the group in the opposite column swaps the two sides.
- The floating tab bar uses its own acrylic material. Transparency and motion follow app preferences and Windows accessibility settings.

[Release notes](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.0) · [Version history](releases/CHANGELOG.md) · [Performance measurements](docs/guides/Performance.md)

## Your project files

Design, comparison, presentation and export work offline. Opening an article or requesting a source check uses the network. The app stores projects in `projects.sqlite3` and preferences in `settings.json`. The optional contact address lives in local preferences. Check the **联系作者** section before sharing an exported report.

| Build | Default data folder |
| --- | --- |
| Portable and per-user setup | `%LOCALAPPDATA%\JerryWorkstation` |
| MSIX | `%LOCALAPPDATA%\Packages\<PackageFamilyName>\LocalState` |

Close the app before backing up a data folder. Reports default to `Jerry Workstation` inside your Windows Documents folder. [Installation and migration](docs/guides/MSIX.md) covers switching builds.

## Build from source

Use Windows x64, the .NET 8 SDK, Visual Studio with Windows app development tools, the Windows SDK and PowerShell 7.2 or later. The first restore needs access to NuGet.

```powershell
dotnet build JerryWorkstation.sln -c Release
foreach ($suite in 'Core', 'Storage', 'Studio', 'Knowledge') {
    dotnet run --project "tests/JerryWorkstation.$suite.Tests" -c Release --no-build
    if ($LASTEXITCODE) { throw "$suite tests failed" }
}
```

To check the live articles, run `dotnet run --project tests/JerryWorkstation.Knowledge.Tests -c Release --no-build -- --live`. Local release builds use [Release.ps1](tools/Release.ps1), which also handles versioning, signing and packaging. See the [build guide](docs/guides/MSIX.md#build-a-local-release) before running it.

[Documentation](docs/README.md) · [Application](src/JerryWorkstation.App/) · [Core](src/JerryWorkstation.Core/) · [SQL](src/JerryWorkstation.Storage/Sql/) · [Tests](tests/) · [Development plan](PLAN.md)
