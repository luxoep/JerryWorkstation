**Jerry Workstation Professional 2.5.2 · Windows 11 x64 · Simplified Chinese interface**

**[Download signed MSIX · 2.5.2.0](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.msix)** · **[Download public certificate · CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.cer)** · [CER from the repository](https://github.com/luxoep/JerryWorkstation/raw/refs/heads/main/packaging/JerryWorkstation-Professional.cer)

[SHA256SUMS.txt](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/SHA256SUMS.txt) · [Signature report](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.verification.json) · [Optional PowerShell helper](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/Install-Msix.ps1) · [Source code](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2-source.zip)

## What changed

- **Safer editing.** Moving a connected component shows how many links will be removed. Groups that already contain it are disabled as destinations. Use **撤销移动** before the next design change to reverse the move. At 12 groups, new groups and duplicates are disabled.
- **Recovery.** Reopening a workspace activates its existing editor. Save conflicts offer a separate copy. Open **恢复草稿或历史版本** for local drafts and up to ten previous versions per project. [How to recover a project](https://github.com/luxoep/JerryWorkstation/blob/main/docs/guides/MSIX.md#recover-a-project)
- **Presentation and export.** With multiple groups, **F5** and **Ctrl+E** default to the current comparison. You can also choose the active group, a custom selection or all groups. Presentations use a read-only snapshot. Check the shared project notes and any optional report contact address before sharing.
- **Accurate reports.** Unassigned endpoints stay pending in deployment counts. Reviewers can see unconfirmed requirements and literal connection labels in the Markdown summary.

## Install or update

Verify the downloads using the checksums above. Confirm the certificate fingerprint independently before trusting it. The [installation guide](https://github.com/luxoep/JerryWorkstation/blob/main/docs/guides/MSIX.md) lists the expected publisher and certificate details.

- **First install.** If needed, import the verified self-signed CER into **Local Machine → Trusted People**. This requires administrator approval and affects everyone on the PC. Double-click the MSIX in your usual Windows account and choose **Install**.
- **Update from 2.5.1 or 2.5.0.** Save your work, exit the app and [back up your data](https://github.com/luxoep/JerryWorkstation/blob/main/docs/guides/MSIX.md#back-up-your-data). Double-click the MSIX and choose **Update**. The package identity and signing certificate are unchanged.

## 中文说明

[下载签名 MSIX](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.msix) · [下载公钥证书 CER](https://github.com/luxoep/JerryWorkstation/releases/download/v2.5.2/JerryWorkstation-2.5.2.0-x64.cer) · [中文安装指南](https://github.com/luxoep/JerryWorkstation/blob/main/docs/guides/MSIX.md#中文安装说明) · [使用说明](https://github.com/luxoep/JerryWorkstation/blob/main/README.zh-CN.md)

v2.5.2 增加跨组移动保护、冲突另存、草稿和历史恢复。按 **F5** 或 **Ctrl+E** 时，多组默认只交付当前对比双方，可改选其他范围。请核对项目业务说明及报告末尾的可选署名。

首次安装请核验文件和证书指纹。首次信任证书需要管理员批准，影响本机所有用户。仅导入「本地计算机 → 受信任人」，再用日常 Windows 账户双击 MSIX。升级前请保存项目、退出并[备份数据](https://github.com/luxoep/JerryWorkstation/blob/main/docs/guides/MSIX.md#备份数据)，双击新包选择「更新」，无需卸载原应用。
