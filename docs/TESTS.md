# Beta 3 validation

Two local passes on one Windows host covered x64 and x86 demo startup, read-only adapter inspection and mocked PowerShell apply, stale-state rejection and restore. Inspection returned nine parameters and zero suggestions on this host. Additional x64 demo checks covered Lab, atlas, tuning, dark mode and six languages. Animation checks exited successfully on x86 and x64. Invalid tuning and DNS commands returned failure. The .NET 10.0.405 SDK produced all three builds with warnings treated as errors and runtime 10.0.16. NuGet audit reported no findings.

## Remaining checks before broader deployment

- Run GitHub Actions on the release commit. Repeat startup and shutdown on clean Windows installations including native ARM64 and native 32-bit Windows. Check high DPI and reduced motion.
- On a disposable test PC with local access, record initial settings, decline elevation and verify no changes. Approve one supported change, verify the result independently, restore and compare with baseline. Repeat with disconnected adapter and interrupted operation.
- Verify live speed tests on the same endpoint, timeouts, offline mode and data usage. Confirm failed measurements never count as improvements.

Automated checks do not establish real-world performance or replace a security audit.
