**Jerry Workstation Professional 2.5.1 · Windows 11 x64 · Simplified Chinese interface**

Plan a technology stack, compare two architecture options and export a Markdown report with sources and deployment diagrams. This release keeps the project editing, saved comparisons and acrylic navigation introduced in 2.5.0.

## One Windows installation

The signed MSIX is the only application package. Start and the desktop both show **Jerry Workstation**. Version **2.5.1.0** retains the 2.5.0 MSIX package identity and signing certificate.

1. Save your work, exit the app and back up your data. Download the [MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.msix) and [public certificate](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.cer). Check both against [SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/SHA256SUMS.txt) and verify the certificate fingerprint independently.
2. If the certificate is new to this PC, follow the [Windows import guide](https://github.com/luxoep/JerryWorkstation/blob/v2.5.1/docs/guides/MSIX.md). Install the verified certificate in **Local Machine → Trusted People** only. First-time trust requires administrator approval and affects everyone on the PC.
3. In your everyday Windows account, double-click the MSIX to install or update. **Moving from a portable copy?** Turn off automatic launch and [copy your projects before first launch](https://github.com/luxoep/JerryWorkstation/blob/v2.5.1/docs/guides/MSIX.md#move-projects-from-a-legacy-installation).

[Optional PowerShell helper](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/Install-Msix.ps1) · [Package verification report](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.verification.json) · [Source archive](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1-source.zip) · [中文说明](https://github.com/luxoep/JerryWorkstation/blob/v2.5.1/README.zh-CN.md)

## 中文摘要

v2.5.1 仅提供签名 MSIX，开始菜单和桌面统一显示为 **Jerry Workstation**。旧版 MSIX 可直接升级。首次信任自签名证书需管理员确认，会影响本机所有用户。请在日常 Windows 账户下双击 MSIX 安装。旧普通版用户请取消安装后自动启动，在首次打开前按指引备份数据并完成[项目迁移](https://github.com/luxoep/JerryWorkstation/blob/v2.5.1/docs/guides/MSIX.md#迁移旧普通版项目)。
