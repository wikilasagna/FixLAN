# Code signing policy

FixLAN 2.0 Beta 7 ships without Windows Authenticode signatures. The SignPath Foundation application has been submitted. No approval or signature is claimed. The detached signature on SHA256SUMS.txt authenticates the project update key only. See [Security](SECURITY.md).

## Team and responsibilities

The sole maintainer [@wikilasagna](https://github.com/wikilasagna) is the author, reviewer of external contributions and designated release approver. There is currently no independent second reviewer. All external changes require maintainer review before merge. Require MFA for repository and signing access. Never share credentials.

## Scope

Only FixLAN.exe built from reviewed public source in this repository is eligible. No externally supplied executables or unrelated projects. Before enabling signing, protect release tags, verify GitHub Actions provenance and configure mandatory manual approval for every signing request. The approver must check the commit, build logs, dependencies, target architecture and artifact before authorizing a signature. Reject unexpected requests. Verify the resulting Windows signature and regenerate the inventory and release checksums after signing.

See [Privacy](PRIVACY.md) for all online services and [Removal](UNINSTALL.md) for persistent system changes.
