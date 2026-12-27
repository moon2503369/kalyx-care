# Security Guidelines for KalyxCare

## Support Scope & Reporting
- **Vulnerability Reporting**: Report security vulnerabilities privately via [GitHub Security Advisories](https://github.com/moon2503369/kalyx-care/security/advisories) or direct contact. We aim to acknowledge reports within 72 hours.
- **Privileged Execution**: KalyxCare executes core maintenance tasks (DISM, SFC, CHKDSK, DNS Flush) requiring Administrator rights (`requireAdministrator` UAC manifest).

## Security Best Practices
- **Unsigned Binaries & SmartScreen**: Community builds are currently unsigned and may trigger SmartScreen. Do not bypass the warning just to run the app; prefer building from verified source. A published SHA-256 checksum detects accidental corruption but does not authenticate the publisher.
- **Code Integrity**: Ensure binaries are built from official source commits using verified .NET 8.0 SDK toolchains.

## Release Checklist
- [ ] Verify all assets and companion binaries in `dist\portable\` are intact
- [ ] Confirm no debug symbols (`.pdb`), user configuration or credentials are packaged in releases
- [ ] Test administrator privilege escalation and UAC prompt behavior
- [ ] Validate installer script signature / file bundling integrity
