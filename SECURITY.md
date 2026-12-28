# Security Policy

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Supported Versions

| Version | Supported |
| --- | --- |
| `v2.4.3` (latest) | Yes |
| Earlier builds | No — please upgrade to the latest release |

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Verifying Downloads

Always download **Liquid Metal Dock** directly from the [official GitHub Releases](https://github.com/Samar-019/Liquid-Metal-Dock/releases/latest) page and verify the SHA-256 checksum before running an executable:

```powershell
Get-FileHash .\LiquidMetalDock-Setup.exe -Algorithm SHA256
```

Compare the output against `SHA256SUMS.txt` in the release assets and [`README.md`](README.md#checksums-sha-256). You can also cryptographically verify build provenance via GitHub Artifact Attestations:

```powershell
gh attestation verify .\LiquidMetalDock-Setup.exe -R Samar-019/Liquid-Metal-Dock
```

### SmartScreen &amp; Antivirus False Positives

**Liquid Metal Dock** is an unsigned indie `.NET` app compiled directly from this public repository (with automated checks in [Build &amp; Self-Test CI](https://github.com/Samar-019/Liquid-Metal-Dock/actions/workflows/ci.yml)). Because it uses global mouse/keyboard hooks, Windows startup registration, and self-update/uninstall helpers, Windows SmartScreen or Defender heuristics can occasionally flag a fresh build as a false positive. Verify the SHA-256 checksum first, or build locally from source with `build.ps1`. If you hit a Defender false positive, you can report it directly to [Microsoft Security Intelligence](https://www.microsoft.com/en-us/wdsi/filesubmission).

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Reporting a Vulnerability

If you discover a security vulnerability, **please do not open a public issue**.

Instead, use GitHub's private reporting feature under the repository's **Security** tab (**Report a vulnerability**). Include:

- Affected version (`v2.4.3`, etc.) and Windows 11 build number
- Steps to reproduce or proof of concept
- Potential impact and suggested fix (if known)

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Transparency

Liquid Metal Dock installs per-user under `%LOCALAPPDATA%\Programs\Liquid Metal Dock` without administrator rights. Network requests are strictly limited to:

- GitHub Releases update checks (can be disabled under **Settings > General**)
- Optional Open-Meteo weather lookups (only when a city is configured)
- Optional `1.1.1.1` ping widget checks (only when enabled on the dock)

No telemetry, audio recordings, or keystroke/mouse histories are ever stored or transmitted.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>
