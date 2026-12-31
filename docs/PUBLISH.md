# Maintainer checklist

1. Review tracked files and redistribution rights. Enable private vulnerability reporting in repository settings.
2. Commit the reviewed tree to main, push to your chosen GitHub repository and check all three Actions jobs.
3. Complete the outstanding checks in TESTS.md. Record failures and refresh affected packages and hashes after changes.
4. Draft a pre-release for v2.0.0-beta.5 using RELEASE.md. Attach the three Windows ZIPs, matching source ZIP, SHA256SUMS.txt and SHA256SUMS.txt.sig. Sign the exact ASCII checksum bytes with the local project key using ECDSA P-256, SHA-256 and IEEE P1363 format. Verify with Verify.ps1 before upload. Verify downloads and keep corresponding source available alongside binaries.
