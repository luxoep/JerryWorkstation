# Install Jerry Workstation on Windows

**Professional 2.5.0** · Windows 11 x64 · [Download files](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.0) · [中文安装说明](#中文安装说明)

Choose the portable build for everyday use. Use the self-signed MSIX on a test machine when you need Windows package identity. Both builds have the same Simplified Chinese interface.

## Portable build

1. Download the [portable ZIP](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0-win-x64-portable.zip) and [SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/SHA256SUMS.txt). Compare the hash with the line ending in the ZIP filename. The manifest uses build folder prefixes such as `portable/`.
2. Extract the complete ZIP into a folder you plan to keep. Open `JerryWorkstation.exe` there. Leave the runtime and assets beside it.
3. For a fixed installation with Start menu and desktop shortcuts, download [Install-Portable.ps1](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/Install-Portable.ps1) next to the original ZIP and verify the script hash too. Save your work and exit the app, then run the script from that directory in PowerShell without elevation.

```powershell
Get-FileHash .\JerryWorkstation-2.5.0-win-x64-portable.zip -Algorithm SHA256
Get-FileHash .\Install-Portable.ps1 -Algorithm SHA256
```

After verification, use the following command for the optional per-user installation.

```powershell
.\Install-Portable.ps1 -ZipPath .\JerryWorkstation-2.5.0-win-x64-portable.zip
```

The helper installs to `%LOCALAPPDATA%\Programs\JerryWorkstation`. To upgrade, save and close the existing installation, back up its data and run the new helper with the matching ZIP. To remove that installation and its shortcuts, run `.\Install-Portable.ps1 -Uninstall`. Your data folder is separate.

## MSIX for testing

The package version is **2.5.0.0**. Download the [MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0.0-x64.msix), its [public certificate](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0.0-x64.cer) and [Install-Msix.ps1](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/Install-Msix.ps1) into a new folder. Check each file against [SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/SHA256SUMS.txt). The [verification report](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.0/JerryWorkstation-2.5.0.0-x64.verification.json) records package hashes and signature checks.

> [!IMPORTANT]
> This desktop app runs with full trust. Trusting a self-signed certificate in `LocalMachine\TrustedPeople` affects all users of the computer and also applies to other packages signed with the same key. Confirm the certificate fingerprint with the publisher through an independent trusted channel. Use the ZIP if you cannot verify the signer or do not want to change certificate trust. See [Microsoft’s security guidance](https://learn.microsoft.com/en-us/windows/apps/dev-tools/winapp-cli/security) and [MSIX signing guide](https://learn.microsoft.com/en-us/windows/msix/package/sign-msix-package-guide).

| Certificate detail | Value |
| --- | --- |
| Publisher | `CN=Jerry Workstation` |
| Public certificate SHA-256 | `3CA697EBDE723C3932852AA5134F97590198A9DD261B95C1718391CCBF69BD3F` |
| Thumbprint | `2F99CE7DAE947313F90EE940B1EC1C6DD0C3F4B7` |
| Expiration | 26 December 2027, 08:11:44 UTC |

The release certificate contains only the public key. The package has no timestamp. A successful signature check confirms integrity against the selected certificate. Windows independently checks trust at installation.

```powershell
Get-FileHash .\JerryWorkstation-2.5.0.0-x64.cer -Algorithm SHA256
Get-FileHash .\JerryWorkstation-2.5.0.0-x64.msix -Algorithm SHA256
Get-FileHash .\Install-Msix.ps1 -Algorithm SHA256
```

On a trusted test machine, run `.\Install-Msix.ps1` from that folder. First-time machine trust requires an administrator PowerShell session. The helper displays the certificate details and requests `YES` before importing a new certificate. Once trusted, it installs the package for the current user. The packaged app uses `Jerry Workstation (MSIX).lnk` to keep the portable shortcut separate.

Check the installed version in Preferences or run `Get-AppxPackage -Name JerryWorkstation | Select-Object Name,Version,PackageFamilyName`. To upgrade, back up the project data and install the newer package with the same package identity. To uninstall, back up the data first, keep the installer files together and run `.\Install-Msix.ps1 -Uninstall`. Use `-RemoveCert` as well only when no other installation needs this test certificate. Removing the machine certificate requires administrator privileges.

## Back up or switch builds

Close both apps. Make a separate backup of the source and destination data folders before copying files. To start a fresh installation with existing projects, copy the saved database into its empty data folder. Replacing a populated database would discard projects from the destination. Copy preferences only if you intend to migrate the contact email and export path.

| Build | Data folder |
| --- | --- |
| ZIP or per-user setup | `%LOCALAPPDATA%\JerryWorkstation` |
| MSIX | `%LOCALAPPDATA%\Packages\<PackageFamilyName>\LocalState` |

The default database is `projects.sqlite3`. The optional contact email is stored in plain text in `settings.json`. Enabling the contact option includes it at the end of exported reports. If you set `JERRY_WORKSTATION_HOME`, that directory overrides both data locations. An exported Markdown report is a document for review. Keep the database to resume editing.

## Build a local release

From the project root, use PowerShell 7.2 or later with the [Windows build prerequisites](../../README.md#build-from-source). The release script synchronizes versions, runs the tests and produces local MSIX, portable and source packages under `releases/v2.5.0/`. It uses or creates a non-exportable code-signing key in the build user's personal certificate store. A rebuild on a different machine can have a different fingerprint. Check its own verification report.

```powershell
pwsh -NoProfile -File .\tools\Release.ps1 -Version 2.5.0
pwsh -NoProfile -File .\tools\Packaging\Test-Msix.ps1
```

The verification script reads the package and certificate without installing the app or changing trust. It checks the publisher, CMS signature, block map and payload hashes. Use `-Package` to point to a downloaded MSIX with its matching certificate alongside it.

---

## 中文安装说明

从 [GitHub Releases](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.0) 下载 v2.5.0。便携版完整解压即可运行。如需固定安装目录，将 `Install-Portable.ps1` 与原始 ZIP 放在同一目录，核对校验码，保存并退出应用后执行 `.\Install-Portable.ps1`。对应安装目录为 `%LOCALAPPDATA%\Programs\JerryWorkstation`。

便携版数据放在 `%LOCALAPPDATA%\JerryWorkstation`，MSIX 数据放在 `%LOCALAPPDATA%\Packages\<包系列名称>\LocalState`。换版本或卸载前请关闭程序并备份两个目录，勿覆盖已有项目。迁移项目时复制 `projects.sqlite3` 至空目录，按需迁移包含本机邮箱与导出目录的 `settings.json`。若设置了 `JERRY_WORKSTATION_HOME`，以该目录为准。

**当前对外交付的 MSIX 均采用本地专用不可导出代码签名证书（自签名测试包）签名。** 面向公众分发请改用受信任的正式代码签名服务或 Microsoft Store。

### 本地发布目录

所有可分发安装包统一按版本号归档在根目录 [`releases/`](../../releases/) 下，下载清单见 [GitHub Releases](https://github.com/luxoep/JerryWorkstation/releases/tag/v2.5.0)。

```text
releases/
├── LATEST.md                           # 最新版本速查与 SHA-256
├── CHANGELOG.md                        # 版本历史
├── v2.0.0/                             # 历史归档版本
├── v2.1.0/                             # 历史归档版本
├── v2.2.0/                             # 历史归档版本
├── v2.3.0/                             # 历史归档版本
├── v2.4.0/                             # 历史归档版本
└── v2.5.0/                             # 当前最新版
    ├── installer/
    │   ├── JerryWorkstation-2.5.0.0-x64.msix
    │   ├── JerryWorkstation-2.5.0.0-x64.cer          # 仅含公钥（不含私钥）
    │   ├── JerryWorkstation-2.5.0.0-x64.verification.json
    │   └── Install-Msix.ps1                          # 管理员核对指纹、信任安装并自动创建桌面快捷方式
    ├── portable/
    │   ├── JerryWorkstation-2.5.0-win-x64-portable.zip
    │   └── Install-Portable.ps1                      # 免管理员一键部署并自动创建开始菜单与桌面快捷方式
    ├── source/
    │   └── JerryWorkstation-2.5.0-source.zip
    └── SHA256SUMS.txt
```

### 证书与校验（v2.5.0）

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

### 实机测试与安装验证范围

#### 1. 历史实机验证（v2.0.0 → v2.1.0）
- **签名与完整性核验**　`v2.0.0.0`（537 文件 / 3,732 块）与 `v2.1.0.0`（537 文件 / 3,733 块 / 26 项 WinRT 注册）均通过 `Test-Msix.ps1`。
- **系统拦截核实**　在未导入本机 `LocalMachine\TrustedPeople` 前，直接执行 `Add-AppxPackage -Path ...msix` 被 Windows 正常拦截（`HRESULT 0x80073CF0`）。
- **包身份运行与就地升级实测（开发者模式）**　在当前 Windows 11 x64（开发者模式）上解包已构建的 `v2.0.0.0` 与 `v2.1.0.0` MSIX 载荷，通过微软官方 `Add-AppxPackage -Register` 验证了以下流程。
  1. 注册 `v2.0.0.0`（`PackageFamilyName = JerryWorkstation_jvymgfzchnqr2`），以真实包身份启动并保存项目到隔离目录 `%LOCALAPPDATA%\Packages\JerryWorkstation_jvymgfzchnqr2\LocalState\projects.sqlite3`。
  2. 就地升级至 `v2.1.0.0`（保持同一 `PackageFamilyName`），启动后确认顶部显示 `v2.1.0`、原有 SQLite 项目数据完整保留且演示模式正常。
  3. 实测完成后已自动卸载临时开发注册，未修改本机 `LocalMachine\TrustedPeople` 信任存储。

#### 2. 在测试机正式安装自签名 `.msix`
1. 确认设备为 Windows 11 x64 且你信任签名者。本应用以完整信任桌面进程（`runFullTrust`）运行，导入测试证书到本机信任存储会影响该机器所有用户对该证书所签包的信任（详见微软 [开发证书安全说明](https://learn.microsoft.com/windows/apps/dev-tools/winapp-cli/security) 与 [自签名 MSIX 安装说明](https://learn.microsoft.com/en-us/windows/msix/package/sign-msix-package-guide)）。
2. 在独立测试机上**以管理员身份运行 PowerShell**，进入下载目录或本机构建的 `releases\v2.5.0\installer\` 执行辅助脚本。
   ```powershell
   .\Install-Msix.ps1
   ```
   脚本会先展示证书主题、指纹与 SHA-256，如本机尚未信任该证书，输入 `YES` 明确确认后才会将 `.cer` 导入 `LocalMachine\TrustedPeople`（**绝不导入受信任的根证书颁发机构**）、执行 `Add-AppxPackage`、核验开始菜单注册并自动创建桌面快捷方式。
3. 卸载前请备份项目。确认没有其他安装需要此证书后，可同时卸载应用并清理测试证书及桌面快捷方式。
   ```powershell
   .\Install-Msix.ps1 -Uninstall -RemoveCert
   ```
4. **免证书一键安装（推荐个人本机）**　在 `releases\v2.5.0\portable\` 运行 `.\Install-Portable.ps1`（无需管理员权限），自动安装至 `%LOCALAPPDATA%\Programs\JerryWorkstation\` 并创建开始菜单与桌面快捷方式。

### 升级版本与一键重建

统一在项目根目录执行 [Release.ps1](../../tools/Release.ps1)（自动同步 `version.json`、`Directory.Build.props`、`packaging/AppxManifest.xml`，完成编译、四套测试、发布、MSIX 签名校验、便携包与源码包归档并刷新 `releases/LATEST.md`）。

```powershell
# 按当前 version.json 重新构建发布
pwsh -NoProfile -File .\tools\Release.ps1

# 升级到新语义化版本（例如 2.5.0）
pwsh -NoProfile -File .\tools\Release.ps1 -Version 2.5.0
```
