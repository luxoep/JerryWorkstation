**Windows 11 x64 · Professional 2.5.0 · Simplified Chinese interface**

Jerry Workstation helps you shortlist technologies, draw connections and turn an architecture review into a Markdown report. You can work offline and open the linked articles when you need to verify a recommendation.

## What changed

- **Safer editing.** Undoing a canvas edit protects later changes made in the cart or deployment view.
- **One comparison across views.** Choose any two groups and save their order. The same comparison appears in the report summary and read-only presentation.
- **Lighter navigation.** The floating tab bar has its own acrylic background and a solid fallback when transparency is disabled.

## Choose your download

| Asset | Use it for |
| --- | --- |
| [Portable ZIP](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0-win-x64-portable.zip) | **Recommended for most users.** Extract the complete ZIP and launch `JerryWorkstation.exe`. No certificate installation is needed. |
| [Per-user installer](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/Install-Portable.ps1) | Keep this script next to the portable ZIP. Run `.\Install-Portable.ps1` in PowerShell to install under your profile with Start menu and desktop shortcuts. |
| [MSIX 2.5.0.0](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0.0-x64.msix) | For Windows package testing. This build uses a self-signed certificate. See the [installation guide](https://github.com/luxoep/JerryWorkstation/blob/v2.5.0/docs/guides/MSIX.md) before granting machine-wide trust. |
| [Source ZIP](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0-source.zip) | Build or review the C# and WinUI 3 project. |

**Upgrading from 2.4.0?** Save and close the app, then back up your project folder. The portable build uses `%LOCALAPPDATA%\JerryWorkstation`. MSIX uses its own package folder. Switching builds requires copying the data separately.

[SHA-256 checksums](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/SHA256SUMS.txt) · [Public certificate](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0.0-x64.cer) · [MSIX helper](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/Install-Msix.ps1) · [Package verification report](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0.0-x64.verification.json) · [中文使用说明](https://github.com/luxoep/JerryWorkstation/blob/v2.5.0/README.zh-CN.md)
