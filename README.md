<p align="center"><img src="docs/logo.svg" width="72" alt=""></p>
<h1 align="center">FixLAN 2.0 · Beta 7</h1>
<p align="center"><strong>Network diagnostics and guided adapter tuning for Windows</strong></p>
<p align="center">
  <a href="https://wikilasagna.github.io/FixLAN/">Website</a> ·
  <a href="https://github.com/wikilasagna/FixLAN/releases/tag/v2.0.0-beta.7">Download</a> ·
  <a href="README.it.md">Italiano</a> ·
  <a href="PRIVACY.md">Privacy</a> ·
  <a href="SECURITY.md">Security</a>
</p>

**Linux** · [Alpha 2 for x64 and ARM64](https://github.com/wikilasagna/FixLAN/releases/tag/linux-v2.0.0-alpha.2) · Experimental diagnostics, speed tests and optional temporary MTU changes. Restore before quitting. [Build and privacy notes](linux/README.md) (Italian).

Measure your connection before and after each change. Pick adapter settings yourself or review automatic suggestions. FixLAN starts offline and lets you choose which services to enable each session.

**Windows** · [x64](https://github.com/wikilasagna/FixLAN/releases/download/v2.0.0-beta.7/FixLAN-2.0.0-beta.7-win-x64.zip) · [Experimental ARM64](https://github.com/wikilasagna/FixLAN/releases/download/v2.0.0-beta.7/FixLAN-2.0.0-beta.7-win-arm64.zip) · [x86](https://github.com/wikilasagna/FixLAN/releases/download/v2.0.0-beta.7/FixLAN-2.0.0-beta.7-win-x86.zip) · [SHA-256](https://github.com/wikilasagna/FixLAN/releases/tag/v2.0.0-beta.7)

> Unsigned Windows beta. Verify checksums and keep backups. Adapter changes can disconnect you.

| Overview | Before and after | Lab |
| :---: | :---: | :---: |
| [![Traffic](docs/overview-en.png)](docs/overview-en.png) | [![Speed](docs/compare-en.png)](docs/compare-en.png) | [![Lab](docs/lab-en.png)](docs/lab-en.png) |

*Demo data. Select a screenshot to enlarge it. Performance gains are not guaranteed.*

## Reading a result

Overview shows a profile-weighted score and TCP stability. The speed page charts single-stream transfers. Upload samples reflect writes to the HTTP stream, not server acknowledgments. TCP delay compares idle and loaded connections to a separate endpoint. A rise of 50 ms or more suggests queueing. A dash means insufficient samples, which is common for short transfers. This is a screening test, not a diagnosis of a specific router.

Choose Gaming, Streaming or Work in Optimize to review adapter-specific suggestions. Automatic tuning pauses on failed stability probes, a link below the configured plan or suspected queueing during baseline. Manual changes and DNS are separate. Optional rollback under Profile repeats a poor result twice on the same endpoint. If median throughput falls by more than 15% in either direction, or latency exceeds 130% of baseline plus 10 ms, FixLAN requests administrator confirmation for reversal. This requires a matching backup and unchanged adapter values. DNS is excluded. The separate A/B experiment retains its own rule. Timeouts, refused elevation and missing results can require manual recovery.

## Languages

Italiano · English · Français · Deutsch · Español · Português · 简体中文 · 日本語 · 한국어

Choose your language in Profile independently of the country. Windows and driver messages may follow system settings. Chinese uses simplified characters.

## Privacy in Beta 7
Each launch starts offline. In Profile, approve only the services you need for this session. TCP load monitoring requires separate permission. Selecting Local only again revokes consent immediately. The first normal launch migrates recognized Beta 3 data in place to Windows DPAPI. Older builds cannot read the encrypted files. Avoid switching back to Beta 3. Restore any network changes you want to undo before deleting backups.

IP masking is on by default. No-history mode keeps new results in memory and requires history for tests that cross a reboot. Saved preferences and recovery backups remain encrypted. Existing history is not deleted. See PRIVACY.md for details.

## Updates

Enable GitHub checks in Profile for automatic checks when opting into online mode, or request a manual check. The client includes pre-releases. Choose a new ZIP filename and install manually after verification. See SECURITY.md for signing details.

## Get started
1. Download the Windows ZIP matching System > About > System type. Choose x64 for most Intel/AMD PCs, arm64 for Windows on ARM or x86 for 32-bit Windows. ARM64 is experimental.
2. Compare `Get-FileHash .\FixLAN-2.0.0-beta.7-win-x64.zip` with SHA256SUMS.txt for your download. Binaries are unsigned. Extract the archive and launch FixLAN.exe as a standard user. The .NET runtime is included.
3. Check the adapter and record your existing settings. Start with read-only inspection. Online tests use data. Review each proposed operation before approving elevation. Changes may disconnect you. Avoid remote sessions and managed PCs. Keep backups for restore.

## Build from the repository
Use Windows, the .NET 10 SDK and PowerShell 7. Adapter operations also depend on Windows PowerShell and supported drivers.

```powershell
dotnet restore src/FixLAN.csproj -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror
dotnet publish src/FixLAN.csproj --no-restore -c Release -r win-x64 -o artifacts/win-x64 -warnaserror
Push-Location src
./Test-Adapter.ps1
Pop-Location
./Package.ps1 -Arch x64
```

See docs/TESTS.md in the repository for coverage. FixLAN is distributed under GPL-3.0-only without warranty. See LICENSE and THIRD-PARTY.md.

## Code signing policy

[Roles and signing rules](CODE_SIGNING_POLICY.md) · [Uninstall](UNINSTALL.md)

Beta 7 includes an inventory in CycloneDX format. Windows executables remain unsigned.

## Feedback

Report issues with your Windows version, architecture and steps to reproduce. Redact IP addresses, network names and personal details. [GitHub Issues](https://github.com/wikilasagna/FixLAN/issues) · [GPL-3.0](LICENSE)
