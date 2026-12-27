**Jerry Workstation Professional 2.5.1 · Windows 11 x64 · Simplified Chinese interface**

Plan a technology stack, compare two architecture options and export a Markdown report with sources and deployment diagrams. This release keeps the project editing, saved comparisons and acrylic navigation introduced in 2.5.0.

## Install or update on Windows

Jerry Workstation ships as a signed MSIX. Version **2.5.1.0** keeps the package identity and signing certificate from 2.5.0. Look for **Jerry Workstation** in Start and on the desktop.

Download the [signed MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.msix) and check its SHA-256 against [SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/SHA256SUMS.txt).

- **First install.** Download the [public certificate](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.cer), check its SHA-256 and confirm its fingerprint independently. If this PC does not already trust the certificate, follow the [installation guide](https://github.com/luxoep/JerryWorkstation/blob/main/docs/guides/MSIX.md) to import it into **Local Machine → Trusted People**. This requires administrator approval and affects all users on the PC. In your usual Windows account, double-click the MSIX and choose **Install**.
- **Upgrade from 2.5.0.** Save your work, close Jerry Workstation and [back up your data](https://github.com/luxoep/JerryWorkstation/blob/main/docs/guides/MSIX.md#back-up-your-data). Double-click the MSIX and choose **Update** to upgrade in place. If Windows still trusts the same certificate, you can skip the import.

[Optional PowerShell helper](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/Install-Msix.ps1) · [Package verification report](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.verification.json) · [Source archive](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1-source.zip) · [中文说明](https://github.com/luxoep/JerryWorkstation/blob/main/README.zh-CN.md)

## 中文安装说明

v2.5.1 仅提供签名 MSIX，开始菜单和桌面均显示 **Jerry Workstation**。

下载[签名 MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.msix)，按[校验清单](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/SHA256SUMS.txt)核对文件的 SHA-256。

- **首次安装**　下载[公钥证书](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.cer)，核对 SHA-256，并通过独立渠道确认指纹。如果本机尚未信任该证书，请按[安装指南](https://github.com/luxoep/JerryWorkstation/blob/main/docs/guides/MSIX.md#中文安装说明)将其导入「本地计算机 → 受信任人」。此操作需要管理员确认，会影响本机所有用户。使用日常 Windows 账户双击 MSIX，选择「安装」。
- **从 v2.5.0 升级**　保存项目、退出应用并[备份数据](https://github.com/luxoep/JerryWorkstation/blob/main/docs/guides/MSIX.md#备份数据)，双击 MSIX，选择「更新」。无需卸载现有版本。若本机仍信任同一证书，无需重复导入。
