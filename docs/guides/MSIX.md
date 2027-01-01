# Install Jerry Workstation on Windows

**Professional 2.5.2 stable** · Windows 11 x64 · [Download files](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2) · [中文安装说明](#中文安装说明)

For the [bilingual preview](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2.1), use the **2.5.2.1** MSIX, CER and checksums from that release together. The steps below use the stable **2.5.2.0** filenames. Both packages share the same app identity, storage and signer. Back up your projects before upgrading. [Preview guide](StackPreview.md)

Install or update Jerry Workstation with the signed MSIX. Version 2.5.2 keeps the package identity and signing certificate used in 2.5.1 and 2.5.0.

## Verify the downloads

Download **[JerryWorkstation-2.5.2.0-x64.msix](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.msix)** and **[JerryWorkstation-2.5.2.0-x64.cer](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.cer)** into an empty folder. The [repository copy of the public CER](https://github.com/luxoep/JerryWorkstation/raw/refs/heads/main/packaging/JerryWorkstation-Professional.cer) has the same contents under a different name. You only need one certificate. Compare the two files with [SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/SHA256SUMS.txt). The [verification report](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.verification.json) records package hashes and signature checks.

> [!IMPORTANT]
> This desktop app runs with full trust. Trusting a self-signed certificate in `LocalMachine\TrustedPeople` affects all users of the computer and also applies to other packages signed with the same key. Confirm the certificate fingerprint with the publisher through an independent trusted channel. Stop if you cannot verify the signer or do not want to change certificate trust. See [Microsoft’s security guidance](https://learn.microsoft.com/en-us/windows/apps/dev-tools/winapp-cli/security) and [MSIX signing guide](https://learn.microsoft.com/en-us/windows/msix/package/sign-msix-package-guide).

| Certificate detail | Value |
| --- | --- |
| Publisher | `CN=Jerry Workstation` |
| Public certificate SHA-256 | `3CA697EBDE723C3932852AA5134F97590198A9DD261B95C1718391CCBF69BD3F` |
| Thumbprint | `2F99CE7DAE947313F90EE940B1EC1C6DD0C3F4B7` |
| Expiration | 26 December 2027, 08:11:44 UTC |

The release certificate contains only the public key. The package has no timestamp. A successful signature check confirms integrity against the selected certificate. Windows independently checks trust at installation.

```powershell
# Use the name of the certificate you downloaded.
Get-FileHash .\JerryWorkstation-2.5.2.0-x64.cer -Algorithm SHA256
# For the repository copy, use Get-FileHash .\JerryWorkstation-Professional.cer -Algorithm SHA256
Get-FileHash .\JerryWorkstation-2.5.2.0-x64.msix -Algorithm SHA256
```

## Install or upgrade with Windows

**Upgrading?** First, save your projects, exit Jerry Workstation and [back up your data](#back-up-your-data). Leave the existing package installed.

1. If Windows already trusts this certificate, skip to step 2. Otherwise, double-click the verified `.cer` and select **Install Certificate**. Choose **Local Machine** and approve the administrator prompt. Select **Place all certificates in the following store**, browse to **Trusted People**, then finish the wizard. Never select **Trusted Root Certification Authorities**. See [Microsoft’s certificate import instructions](https://learn.microsoft.com/en-us/windows/win32/appxpkg/how-to-troubleshoot-app-package-signature-errors).
2. In the Windows account you use every day, double-click the `.msix`. Choose **Install** or **Update**. If someone else approved the certificate import, make sure you are back in your own account.
3. Open **Jerry Workstation** from Start. A normal first launch creates `Jerry Workstation.lnk` on the desktop when the location is available. Check Preferences (偏好设置) for **v2.5.2**. The following optional check should return version **2.5.2.0** and package family **JerryWorkstation_jvymgfzchnqr2**.

```powershell
Get-AppxPackage -Name JerryWorkstation | Select-Object Name, Version, PackageFamilyName
```

### Optional PowerShell helper

Windows installation works without a script. If your policy permits the [PowerShell helper](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/Install-Msix.ps1), save it next to the package and certificate. Check its SHA-256 against the release list before running it. The helper looks for the release CER beside the MSIX. For the repository copy, add `-Certificate .\JerryWorkstation-Professional.cer` to the command. If Windows blocks the downloaded script, use the wizard above and leave the execution policy unchanged.

- Run `.\Install-Msix.ps1 -VerifyOnly` to inspect the package identity and signer without installing the app or changing certificate trust.
- Run `.\Install-Msix.ps1` under the account that should receive the app. First-time trust requires an administrator session and a `YES` confirmation after verification. If a different administrator account is required, use the wizard above.
- To uninstall, close the app and back up its data. Use **Settings → Apps → Installed apps** or run `.\Install-Msix.ps1 -Uninstall` with the installer files together. Add `-RemoveCert` only if no other installation or user needs this certificate. Removing machine trust requires administrator privileges.

## Recover a project

Edits start a two-second timer that groups changes into a draft. A sudden stop can lose changes that are still waiting to be written. **Ctrl+S** saves the project. Saving or explicitly discarding edits clears the current session’s draft. Each project keeps up to ten previous saved versions.

1. Open **恢复草稿或历史版本** on the toolbar. Check the project name, identifier and time.
2. Select the draft or version and choose **恢复为副本**. The app checks the data and opens a separate project. Review the copy and press **Ctrl+S** to keep it.
3. To remove an old unsaved draft, select it and confirm **删除草稿**. If saving an open project reports a conflict, choose **另存副本** to keep your changes under a new ID.

## Back up your data

Before an update or uninstall, save your projects and close Jerry Workstation. Copy the entire data folder to a safe place outside the package directory. The default folder is `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState`. If you set `JERRY_WORKSTATION_HOME`, back up the folder it points to instead.

Check the backup for `projects.sqlite3` and, where present, `projects.sqlite3.recovery.sqlite3` and `settings.json`. Recovery history lives in the same app data folder and can be lost on uninstall. Preferences can include a plain-text contact email. Keep backups private and review the contact section before sharing Markdown reports.

## Build a local release

From the project root, use PowerShell 7.2 or later with the [Windows build prerequisites](../../README.md#build-from-source). The release script synchronizes versions, runs the tests and produces local MSIX and source packages under `releases/v2.5.2/`. It uses or creates a code-signing key in the build user’s personal certificate store. The key cannot be exported. A rebuild on a different machine can have a different fingerprint. Check its own verification report.

```powershell
pwsh -NoProfile -File .\tools\Release.ps1 -Version 2.5.2
pwsh -NoProfile -File .\tools\Packaging\Test-Msix.ps1
```

The verification script reads the package and certificate without installing the app or changing trust. It checks the publisher, CMS signature, block map and payload hashes. Use `-Package` to point to a downloaded MSIX with its matching certificate alongside it.

---

## 中文安装说明

安装[双语体验版](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2.1)时，请使用同一预发布页的 **2.5.2.1** 安装包、证书和校验清单。下文以正式版 **2.5.2.0** 为例。两者共用包身份、数据目录和签名者。请先[备份数据](#备份数据)，再升级并核对版本号。

下载[签名 MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.msix) 和[发布页公钥证书 CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.cer)，按[校验清单](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/SHA256SUMS.txt)核对两个文件。也可使用[仓库中的同一证书](https://github.com/luxoep/JerryWorkstation/raw/refs/heads/main/packaging/JerryWorkstation-Professional.cer)，两份证书仅文件名不同，任选其一。v2.5.2 沿用 v2.5.1 和 v2.5.0 的包身份及签名证书。

**升级前**请先保存项目，退出 Jerry Workstation 并[备份数据](#备份数据)，无需卸载已安装的应用。

1. 请通过独立渠道核实签名证书指纹。首次信任自签名证书会影响本机所有用户及同一证书签署的其他包。若本机已信任同一证书，可直接进行第 3 步。
2. 双击已核验的 `.cer`，点击「安装证书」，选择「本地计算机」并通过管理员确认。在[证书导入向导](https://learn.microsoft.com/zh-cn/windows/win32/appxpkg/how-to-troubleshoot-app-package-signature-errors)中选择「将所有的证书都放入下列存储」，点击「浏览」，选择「受信任人」并完成导入。**切勿选择「受信任的根证书颁发机构」。**
3. 回到日常使用的 Windows 账户，双击 `.msix` 安装或升级。从开始菜单打开 **Jerry Workstation**，在「偏好设置」核对版本号 v2.5.2。正常首次启动会在可用的桌面位置创建快捷方式。

### 可选的 PowerShell 脚本

若系统允许脚本运行，可将 `Install-Msix.ps1` 与安装包、证书放在同一目录并核对脚本的 SHA-256。脚本默认查找与安装包同名的发布页证书。若使用仓库证书，请在命令后附加 `-Certificate .\JerryWorkstation-Professional.cer`。运行 `.\Install-Msix.ps1 -VerifyOnly` 仅检查包身份和签名者。运行 `.\Install-Msix.ps1` 会为当前账户安装。首次信任需管理员权限，仅在指纹核实后按提示输入 `YES`。如果系统阻止脚本运行或需要其他管理员账户授权，请使用上面的向导，无需更改执行策略。

卸载前请退出程序并备份数据。可通过「设置 → 应用 → 安装的应用」卸载，或运行 `.\Install-Msix.ps1 -Uninstall`。只有本机其他用户和安装均无需此证书时，才可用管理员权限追加 `-RemoveCert`。

### 恢复项目

开始编辑后，工作台约每两秒合并写入一次草稿。突然中断时，尚未写入的修改可能丢失。按 **Ctrl+S** 可正式保存。保存或明确放弃更改会清除本次会话的对应草稿。每个项目最多保留 10 份历史版本。

1. 点击工具栏的「恢复草稿或历史版本」，核对项目名、编号和时间。
2. 选择草稿或历史版本，点击「恢复为副本」。工作台核验内容后以新项目打开，原项目保持不变。核对后按 **Ctrl+S** 保存。
3. 如需清理上次会话的未保存草稿，选中记录并确认「删除草稿」。若保存时提示原项目已被修改或删除，选择「另存副本」可保留当前修改。

### 备份数据

升级或卸载前，保存项目并退出应用。将整个数据目录复制到应用目录之外的安全位置。默认路径为 `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState`。如果已设置 `JERRY_WORKSTATION_HOME`，请备份该变量指定的目录。

确认备份包含项目数据库 `projects.sqlite3`，以及已生成的恢复记录 `projects.sqlite3.recovery.sqlite3` 和偏好设置 `settings.json`。本机恢复记录与应用数据同目录，卸载前也要另行备份。联系人邮箱如已设置，会以明文保存在设置文件中。请妥善保管备份，分享 Markdown 报告前核对文末的联系信息。

### 本地发布目录

所有可分发安装包统一按版本号归档在根目录 [`releases/`](../../releases/) 下，下载清单见 [GitHub Releases](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.2)。

```text
releases/
├── LATEST.md                           # 最新版本速查与 SHA-256
├── CHANGELOG.md                        # 版本历史
├── v2.0.0/                             # 历史归档版本
├── v2.1.0/                             # 历史归档版本
├── v2.2.0/                             # 历史归档版本
├── v2.3.0/                             # 历史归档版本
├── v2.4.0/                             # 历史归档版本
├── v2.5.0/                             # 历史归档版本
├── v2.5.1/                             # 历史归档版本
└── v2.5.2/                             # 当前最新版
    ├── installer/
    │   ├── JerryWorkstation-2.5.2.0-x64.msix
    │   ├── JerryWorkstation-2.5.2.0-x64.cer          # 仅含公钥（不含私钥）
    │   ├── JerryWorkstation-2.5.2.0-x64.verification.json
    │   └── Install-Msix.ps1                          # 核对指纹、安装并创建桌面快捷方式
    ├── source/
    │   └── JerryWorkstation-2.5.2-source.zip
    └── SHA256SUMS.txt
```

### 证书与校验（v2.5.2）

- **发布者主题**　`CN=Jerry Workstation`
- **证书指纹（Thumbprint）**　`2F99CE7DAE947313F90EE940B1EC1C6DD0C3F4B7`
- **证书 SHA-256**　`3CA697EBDE723C3932852AA5134F97590198A9DD261B95C1718391CCBF69BD3F`
- **有效期至**　`2027-12-26 08:11:44 UTC`（包未加时间戳）
- **私钥存放**　仅存在于签名机当前用户的 `Cert:\CurrentUser\My`（不可导出 RSA-3072 CNG 密钥），**绝不导出 PFX，也不进入源码、压缩包或 `releases/`**。

独立核验任意版本 MSIX 的签名者、CMS 签名、发布者、块映射与所有 64 KiB 数据块 SHA-256（不修改信任存储、不安装应用）。

```powershell
pwsh -NoProfile -File .\tools\Packaging\Test-Msix.ps1
# 核验历史版本：
pwsh -NoProfile -File .\tools\Packaging\Test-Msix.ps1 -Package .\releases\v2.0.0\installer\JerryWorkstation-2.0.0.0-x64.msix
```

`SignatureMatches = True` 表示签名与全部载荷哈希完整无损。`OfflineChainStatus = UntrustedRoot` 表示离线证书链未找到系统内置受信任根（直接安装可能被 Windows 拦截，报错 `0x800B0109` / `0x80073CF0`）。

### 历史实机验证（v2.0.0 → v2.1.0）
- **签名与完整性核验**　`v2.0.0.0`（537 文件 / 3,732 块）与 `v2.1.0.0`（537 文件 / 3,733 块 / 26 项 WinRT 注册）均通过 `Test-Msix.ps1`。
- **系统拦截核实**　在未导入本机 `LocalMachine\TrustedPeople` 前，直接执行 `Add-AppxPackage -Path ...msix` 被 Windows 正常拦截（`HRESULT 0x80073CF0`）。
- **包身份运行与就地升级实测（开发者模式）**　在当前 Windows 11 x64（开发者模式）上解包已构建的 `v2.0.0.0` 与 `v2.1.0.0` MSIX 载荷，通过微软官方 `Add-AppxPackage -Register` 验证了以下流程。
  1. 注册 `v2.0.0.0`（`PackageFamilyName = JerryWorkstation_jvymgfzchnqr2`），以真实包身份启动并保存项目到隔离目录 `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState\projects.sqlite3`。
  2. 就地升级至 `v2.1.0.0`（保持同一 `PackageFamilyName`），启动后确认顶部显示 `v2.1.0`、原有 SQLite 项目数据完整保留且演示模式正常。
  3. 实测完成后已自动卸载临时开发注册，未修改本机 `LocalMachine\TrustedPeople` 信任存储。
