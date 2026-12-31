# Maintainer checklist

1. Review tracked files and redistribution rights. Enable private vulnerability reporting in repository settings.
2. Commit the reviewed tree to main, push to your chosen GitHub repository and check all three Actions jobs.
3. Complete the outstanding checks in TESTS.md. Record failures and refresh affected packages and hashes after changes.
4. Draft a pre-release for v2.0.0-beta.6 using RELEASE.md. Attach the three Windows ZIPs, matching source ZIP, SHA256SUMS.txt and SHA256SUMS.txt.sig. Sign the exact ASCII checksum bytes with the local project key using ECDSA P-256, SHA-256 and IEEE P1363 format. Verify with Verify.ps1 before upload. Verify downloads and keep corresponding source available alongside binaries.

## SignPath onboarding

Before applying, confirm [current terms](https://signpath.org/terms.html), public downloads, licensing, project reputation and actual team roles. Submit applicant identity and contact information privately via the [application](https://signpath.org/apply.html). Never commit personal details. Require MFA on both services.

After acceptance, follow the [GitHub guide](https://docs.signpath.io/trusted-build-systems/github). Restrict the integration to this repository. Protect main and release tags, require reviewed changes and successful builds. Configure trusted origin checks for this workflow and only FixLAN.exe, with mandatory human approval. Set the secret SIGNPATH_API_TOKEN and variables SIGNPATH_ORGANIZATION_ID, SIGNPATH_PROJECT, SIGNPATH_POLICY and SIGNPATH_ARTIFACT_CONFIG. Confirm the certificate name and artifact layout with the provider before setting SIGNPATH_ENABLED to true. Dispatch manually on a protected release tag with request_signature. Check the approval and signed output for every architecture. Never substitute unsigned output on failure.

For signed releases update the policy, README, security guide and release page with current roles and the required attribution “Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/)”. Retest final packages and sign fresh checksums.
