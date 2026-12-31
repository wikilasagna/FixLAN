# Security

Use GitHub Security → Report a vulnerability when enabled. If unavailable, request a private contact channel without posting sensitive details. Include version, Windows architecture, expected behavior and redacted observations.

Run as a standard user. Decline unexpected administrator requests. Only use trusted endpoints. Do not disable system protections. Checksums can detect corruption but do not authenticate the publisher. The EXE files are not Authenticode signed. From Beta 5, releases include a detached ECDSA P-256/SHA-256 signature over SHA256SUMS.txt. The app verifies the pinned public key, version-specific filename and downloaded bytes before saving a new ZIP. The trust anchor comes from your installed copy. A first download requires a trusted public key or verifier obtained independently. A matching signature authenticates the project key, not a Windows publisher. Updates never run automatically. Test changes only with local access and a recovery plan.
