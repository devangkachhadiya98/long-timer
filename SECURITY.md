# Security Policy

## Supported Versions

| Version | Supported |
| :--- | :--- |
| 1.0.x | Yes |

## Offline-First Security Posture

**Long Timer** operates **100% offline by default**:
- Zero network sockets are opened, and zero telemetry, analytics, or tracking calls are ever made.
- Optional update checking (**Settings -> Updates**) is disabled by default (`CheckForUpdatesOnStartup = false`). When triggered manually or explicitly enabled by the user, `UpdateChecker` performs only a read-only HTTPS `GET` to the configured GitHub Releases API (`api.github.com`), validates that any returned release page stays on `https://github.com/<owner>/<repo>/releases`, and never downloads or executes binaries automatically.
- User state is stored locally in `%LOCALAPPDATA%\LongTimer\Data\settings.xml` using atomic temp-file writes and `.bak` recovery.
- XML deserialization explicitly disables DTD processing (`DtdProcessing.Prohibit`, `XmlResolver = null`) and validates all collections, bounds, and schedules before applying state or imported backups.
- Native Windows notifications XML-escape all user-supplied timer and reminder text before constructing toast payloads.

## Reporting a Vulnerability

If you discover a security issue (for example, in XML deserialization, Windows protocol activation, or local IPC handling):
1. Please **do not** disclose it in a public GitHub issue.
2. Report it privately using GitHub **Security Advisories** (*Security* -> *Report a vulnerability* in this repository) or contact the repository owner directly.
3. Include clear reproduction steps and affected version details; reports will be reviewed promptly.
