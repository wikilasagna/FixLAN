# Beta 7 validation

Two Windows passes on one PC. The first used the x64 and x86 published executables. The second used the files extracted from each release ZIP. Both exercised the demo UI, animations, adapter inspection (read only), local storage, update signature and hash checks, network permission isolation, and simulated apply, stale-state rejection and restore. The second also covered history, tuning, the server map and dark mode. No live network settings were changed.

Both processes rendered all app pages, privacy notices and Lab tabs in nine languages during demo self-tests. Checked language indices and translation counts. Generated 27 localized screenshots with synthetic data. Checked site selections and corresponding image paths for each language. Release checks include PE architecture, version, inventory hashes and NuGet audit.

Not covered: native ARM64 hardware, a 32-bit Windows installation, all Windows versions or drivers, live speed and elevated changes, packet capture, independent linguistic review and Windows code signing. Service providers can still see public IPs. The checks are not a guarantee of security, anonymity or performance.

# Beta 6 validation

Two local passes on one Windows PC. The first used published binaries and the second used extracted ZIPs. Windows x64 and x86 processes passed demo, Profile, Lab, comparison, animation and read-only adapter inspection. The second pass also exercised history, tuning, atlas and dark mode. Adapter apply, stale state and restore were simulated. Reviewed service authorization logic and exercised permission combinations with synthetic data. Checked PE architecture, version and inventory hashes for all three packages. Restore included NuGet audit with warnings as errors.

Still untested on physical ARM64 and 32-bit Windows, other drivers, privileged changes, live speed measurements, packet capture and SignPath signing. No guarantee of anonymity or performance improvement.

# Beta 5 validation

Release checks use a single Windows host and synthetic demo measurements. Run the tests on both native output and extracted ZIPs. On x64 and x86 start FixLAN.exe with --check --demo --profile, --check --demo --lab, --check --demo --compare, --check --inspect and --animation-test. Wait for exit code 0. The inspection is read-only. Run Test-Adapter.ps1 from src for mocked adapter tests.

The suite covers six-language rendering, DPAPI storage, no-history comparison storage, masking, local-mode network entry points, latency thresholds, profile selection, performance regression decisions, version ordering, invalid signatures, changed manifests, an untrusted redirect, mismatched downloads, successful simulated transfer and prevention of overwrite. The test HTTP handler uses synthetic bytes. Verify.ps1 validates release signatures and matching ZIP files separately.

Limitations include no external network capture, no live GitHub upgrade to a later version, no real administrator changes, no live speed comparison and no native ARM64 or 32-bit Windows host. Recheck these before a stable release.

## Beta 4 validation

Two local passes ran on a single Windows host. The second used extracted release archives. Both x64 and x86 passed synthetic DPAPI migration and round-trip tests, session default checks, rejection of corrupt data, interrupted write recovery, selective deletion with an unrelated file preserved, checks of HTTP, TCP and UDP entry points while offline, animation checks and read-only inspection. The adapter script passed mocked apply, stale-state and restore scenarios. The demo renders five pages and Lab in six languages. Test data lives in temporary directories.

Release builds for x64, x86 and ARM64 used .NET 10 with warnings treated as errors and NuGet audit enabled. ARM64 execution, packet capture, real administrator changes, interactive prompt handling and live speed comparisons remain untested. The historical notes below refer only to Beta 3.

## Beta 3 validation

Two local passes on one Windows host covered x64 and x86 demo startup, read-only adapter inspection and mocked PowerShell apply, stale-state rejection and restore. Inspection returned nine parameters and zero suggestions on this host. Additional x64 demo checks covered Lab, atlas, tuning, dark mode and six languages. Animation checks exited successfully on x86 and x64. Invalid tuning and DNS commands returned failure. The .NET 10.0.405 SDK produced all three builds with warnings treated as errors and runtime 10.0.16. NuGet audit reported no findings.

## Remaining checks before broader deployment

- Run GitHub Actions on the release commit. Repeat startup and shutdown on clean Windows installations including native ARM64 and native 32-bit Windows. Check high DPI and reduced motion.
- On a disposable test PC with local access, record initial settings, decline elevation and verify no changes. Approve one supported change, verify the result independently, restore and compare with baseline. Repeat with disconnected adapter and interrupted operation.
- Verify live speed tests on the same endpoint, timeouts, offline mode and data usage. Confirm failed measurements never count as improvements.

Automated checks do not establish real-world performance or replace a security audit.
