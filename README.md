# FixLAN 2.0 · Beta 4

[Italiano](README.it.md) · [Privacy](PRIVACY.md) · [Security](SECURITY.md)

Inspect your Windows network adapter, compare speed tests before and after a change, and explore latency in Lab. Country and language are independent. Measurements can fluctuate and gains are never guaranteed.

## Privacy in Beta 4
Each launch starts offline. In Profile, clear Local only, save and approve access for the current session to enable network tests. Selecting Local only again revokes consent immediately. The first normal launch migrates recognized Beta 3 data in place to Windows DPAPI. Older builds cannot read the encrypted files. Avoid switching back to Beta 3. Restore any network changes you want to undo before deleting backups.

## Get started
1. Download the Windows ZIP matching System > About > System type. Choose x64 for most Intel/AMD PCs, arm64 for Windows on ARM or x86 for 32-bit Windows. ARM64 is experimental.
2. Compare `Get-FileHash .\FixLAN-2.0.0-beta.4-win-x64.zip` with SHA256SUMS.txt for your download. Binaries are unsigned. Extract the archive and launch FixLAN.exe as a standard user. The .NET runtime is included.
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
