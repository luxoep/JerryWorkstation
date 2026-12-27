# Install Jerry Workstation on Windows

**Professional 2.5.1** · Windows 11 x64 · [Download files](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.1) · [中文安装说明](#中文安装说明)

The signed MSIX is the only Windows installation. If you already use the 2.5.0 MSIX, save your work, close the app and back up `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState`. Install the update in place. The signing certificate and package identity are unchanged.

## Verify the downloads

The package version is **2.5.1.0**. Download the [MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.msix) and its [public certificate](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.cer) into a new folder. Check each file against [SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/SHA256SUMS.txt). The [verification report](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/JerryWorkstation-2.5.1.0-x64.verification.json) records package hashes and signature checks.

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
Get-FileHash .\JerryWorkstation-2.5.1.0-x64.cer -Algorithm SHA256
Get-FileHash .\JerryWorkstation-2.5.1.0-x64.msix -Algorithm SHA256
```

## Install or upgrade with Windows

1. **Moving projects from an older portable copy?** Back up your projects now. Leave **Launch when ready** unchecked during installation. [Move the files](#move-projects-from-a-legacy-installation) before opening the app for the first time.
2. If this exact certificate is already trusted, go to step 3. Otherwise, double-click the verified `.cer` and select **Install Certificate**. Choose **Local Machine** and approve the administrator prompt. Select **Place all certificates in the following store**, browse to **Trusted People**, then finish the wizard. Never select **Trusted Root Certification Authorities**. See [Microsoft’s certificate import instructions](https://learn.microsoft.com/en-us/windows/win32/appxpkg/how-to-troubleshoot-app-package-signature-errors).
3. In the Windows account you use every day, double-click the `.msix`. Choose **Install** or **Update**. If someone else approved the certificate import, make sure you are back in your own account.
4. After any migration, open **Jerry Workstation** from Start. A normal first launch creates `Jerry Workstation.lnk` on the desktop when the location is available. Check Preferences (偏好设置) for **v2.5.1**. The following optional check should return version **2.5.1.0** and package family **JerryWorkstation_jvymgfzchnqr2**.

```powershell
Get-AppxPackage -Name JerryWorkstation | Select-Object Name, Version, PackageFamilyName
```

### Optional PowerShell helper

Windows installation works without a script. If your policy permits the [PowerShell helper](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.1/Install-Msix.ps1), save it next to the package and certificate. Check its SHA-256 against the release list before running it. If Windows blocks the downloaded script, use the wizard above and leave the execution policy unchanged.

- Run `.\Install-Msix.ps1 -VerifyOnly` to inspect the package identity and signer without installing the app or changing certificate trust.
- Run `.\Install-Msix.ps1` under the account that should receive the app. First-time trust requires an administrator session and a `YES` confirmation after verification. If a different administrator account is required, use the wizard above.
- To uninstall, close the app and back up its data. Use **Settings → Apps → Installed apps** or run `.\Install-Msix.ps1 -Uninstall` with the installer files together. Add `-RemoveCert` only if no other installation or user needs this certificate. Removing machine trust requires administrator privileges.

## Move projects from a legacy installation

1. Save your work and close both copies. Back up the two folders below separately. If you set `JERRY_WORKSTATION_HOME`, use that location instead. Skip copying if both installations already point to the same data.
2. Install the MSIX without launching it. First launch initializes a new database. If the destination folder is missing, create the empty `LocalState` folder in the package directory shown below. With both apps closed, copy the backed-up `projects.sqlite3` and any matching SQLite sidecar files to an **empty** destination. If a database already exists, keep both backups and stop. There is no automatic merge. Copy `settings.json` only if you want to transfer the export path and optional contact address.
3. Open the packaged app and verify the saved projects, comparisons and export settings. Only then retire the old program and its shortcuts. Keep your backups. Markdown exports are review documents and cannot replace the editable database.

| Location | Default data folder |
| --- | --- |
| Legacy portable copy | `%LOCALAPPDATA%\JerryWorkstation` |
| Signed MSIX | `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState` |

The optional email address is stored in plain text. Check the contact section before sharing exported reports.

## Build a local release

From the project root, use PowerShell 7.2 or later with the [Windows build prerequisites](../../README.md#build-from-source). The release script synchronizes versions, runs the tests and produces local MSIX and source packages under `releases/v2.5.1/`. It uses or creates a non-exportable code-signing key in the build user's personal certificate store. A rebuild on a different machine can have a different fingerprint. Check its own verification report.

```powershell
pwsh -NoProfile -File .\tools\Release.ps1 -Version 2.5.1
pwsh -NoProfile -File .\tools\Packaging\Test-Msix.ps1
```

The verification script reads the package and certificate without installing the app or changing trust. It checks the publisher, CMS signature, block map and payload hashes. Use `-Package` to point to a downloaded MSIX with its matching certificate alongside it.

---

## 中文安装说明

从 [GitHub Releases](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.1) 下载签名 MSIX 与公钥证书，按 `SHA256SUMS.txt` 核对两个文件。升级前保存项目、退出程序并备份数据，已有 MSIX 可直接升级。

1. **如需迁移旧普通版项目**，请先备份。安装时取消「准备就绪时启动」，在首次打开应用前[迁移项目](#迁移旧普通版项目)。
2. 请通过独立渠道核实签名证书指纹。首次信任自签名证书会影响本机所有用户及同一证书签署的其他包。若本机已信任同一证书，可直接进行第 4 步。
3. 双击已核验的 `.cer`，点击「安装证书」，选择「本地计算机」并通过管理员确认。在[证书导入向导](https://learn.microsoft.com/zh-cn/windows/win32/appxpkg/how-to-troubleshoot-app-package-signature-errors)中选择「将所有的证书都放入下列存储」，点击「浏览」，选择「受信任人」并完成导入。**切勿选择「受信任的根证书颁发机构」。**
4. 回到日常使用的 Windows 账户，双击 `.msix` 安装或升级。完成必要的数据迁移后，从开始菜单打开 **Jerry Workstation**，在「偏好设置」核对版本号 v2.5.1。正常首次启动会在可用的桌面位置创建快捷方式。

### 可选的 PowerShell 脚本

若系统允许脚本运行，可将 `Install-Msix.ps1` 与安装包、证书放在同一目录并核对脚本的 SHA-256。运行 `.\Install-Msix.ps1 -VerifyOnly` 仅检查包身份和签名者。运行 `.\Install-Msix.ps1` 会为当前账户安装。首次信任需管理员权限，仅在指纹核实后按提示输入 `YES`。如果系统阻止脚本运行或需要其他管理员账户授权，请使用上面的向导，无需更改执行策略。

卸载前请退出程序并备份数据。可通过「设置 → 应用 → 安装的应用」卸载，或运行 `.\Install-Msix.ps1 -Uninstall`。只有本机其他用户和安装均无需此证书时，才可用管理员权限追加 `-RemoveCert`。

### 迁移旧普通版项目

关闭两个版本，分别备份旧版 `%LOCALAPPDATA%\JerryWorkstation` 和 MSIX 的 `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState`。如已设置 `JERRY_WORKSTATION_HOME`，以该路径为准。同一目录无需复制。

首次启动会初始化数据库。安装后请先保持应用关闭，若尚无 `LocalState`，请按上方路径创建这个空目录。仅在目标目录为空时，将备份中的 `projects.sqlite3` 连同配套的 SQLite 日志文件一起复制过去。若目标已有数据库，请保留两份备份并停止复制，应用不会自动合并。按需迁移包含导出路径和明文联系人邮箱的 `settings.json`。从开始菜单打开应用，确认项目、对比方案与导出设置无误后再清理旧程序及其快捷方式。请保留原始备份。

### 本地发布目录

所有可分发安装包统一按版本号归档在根目录 [`releases/`](../../releases/) 下，下载清单见 [GitHub Releases](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.1)。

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
└── v2.5.1/                             # 当前最新版
    ├── installer/
    │   ├── JerryWorkstation-2.5.1.0-x64.msix
    │   ├── JerryWorkstation-2.5.1.0-x64.cer          # 仅含公钥（不含私钥）
    │   ├── JerryWorkstation-2.5.1.0-x64.verification.json
    │   └── Install-Msix.ps1                          # 核对指纹、安装并创建桌面快捷方式
    ├── source/
    │   └── JerryWorkstation-2.5.1-source.zip
    └── SHA256SUMS.txt
```

### 证书与校验（v2.5.1）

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
