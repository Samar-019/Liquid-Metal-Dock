# Security Policy

## Supported Versions

| Version | Supported |
| --- | --- |
| `v2.3.0` (latest) | Yes |
| Earlier builds | No — please upgrade to the latest release |

## Verifying Downloads

Always download **Liquid Metal Dock** directly from the [official GitHub Releases](https://github.com/Samar-019/Liquid-Metal-Dock/releases/latest) page and verify the SHA-256 checksum before running an executable:

```powershell
Get-FileHash .\LiquidMetalDock-Setup.exe -Algorithm SHA256
```

Compare the output against the checksum table listed in the release notes and [`README.md`](README.md#checksums-sha-256).

## Reporting a Vulnerability

If you discover a security vulnerability, **please do not open a public issue**.

Instead, use GitHub's private reporting feature under the repository's **Security** tab (**Report a vulnerability**). Include:

- Affected version (`v2.3.0`, etc.) and Windows 11 build number
- Steps to reproduce or proof of concept
- Potential impact and suggested fix (if known)

## Transparency

Liquid Metal Dock installs per-user under `%LOCALAPPDATA%\Programs\Liquid Metal Dock` without administrator rights. Network requests are strictly limited to:

- GitHub Releases update checks (can be disabled under **Settings > General**)
- Optional Open-Meteo weather lookups (only when a city is configured)
- Optional `1.1.1.1` ping widget checks (only when enabled on the dock)

No telemetry, audio recordings, or keystroke/mouse histories are ever stored or transmitted.
