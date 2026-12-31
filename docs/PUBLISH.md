# Maintainer checklist

1. Review tracked files and redistribution rights. Enable private vulnerability reporting in repository settings.
2. Commit the reviewed tree to main, push to your chosen GitHub repository and check all three Actions jobs.
3. Complete the outstanding checks in TESTS.md. Record failures and refresh affected packages and hashes after changes.
4. Draft a pre-release for v2.0.0-beta.3 using RELEASE.md. Attach the three Windows ZIPs, matching source ZIP and SHA256SUMS.txt. Verify downloads and keep corresponding source available alongside binaries.
