# FixLAN 2.0 Beta 4 · Privacy

This Windows pre-release starts in local mode every time. To enable online testing, open Profile, uncheck Local only, save and confirm. Permission ends when you close FixLAN or re-enable local mode.

**Before upgrading** close Beta 3. On normal startup, Beta 4 encrypts existing settings, measurements and backups in place using Windows DPAPI for your Windows account. Avoid downgrading. Older builds cannot read the encrypted files. Deleting data in Profile also removes recovery backups and leaves current network settings in place.

Choose win-x64 for most Intel/AMD PCs, win-x86 for 32-bit Windows or win-arm64 for Windows on ARM. Verify your ZIP against SHA256SUMS.txt. Extract the archive and launch FixLAN.exe without elevation.

Binaries are unsigned. ARM64 has build coverage only. Live privileged changes, native 32-bit Windows and end-to-end online comparisons remain unverified. See PRIVACY.md and docs/TESTS.md in the GPL-3.0-only source ZIP.
