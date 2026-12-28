# Contributing to Liquid Metal Dock

Thank you for helping make **Liquid Metal Dock** better!

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Requirements

- 64-bit Windows 11
- Built-in .NET Framework 4.x C# compiler (`csc.exe`, already included with Windows)
- PowerShell 5.1+

No Node.js, npm, or Visual Studio installation is required.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Building Locally

1. Clone or download the repository.
2. Run PowerShell inside the project root:
   ```powershell
   .\build.ps1
   ```
3. To regenerate the raytraced app icon (`LiquidMetalDock.ico` and `docs/icon.png`):
   ```powershell
   .\icon.ps1
   ```

The build script compiles `LiquidMetalDock.exe`, executes `--selftest`, and packages the installer and portable executables into `dist\`.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Reporting Bugs & Requesting Features

- Use the [Bug Report](../../issues/new?template=bug_report.yml) template for crashes, UI glitches, or audio/media issues.
- Use the [Feature Request](../../issues/new?template=feature_request.yml) template for new widgets, wallpapers, effects, or customization ideas.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Pull Request Guidelines

- Keep changes focused and minimal.
- Avoid introducing external runtime dependencies — the project stays lightweight using native Windows APIs and WPF/HLSL shaders.
- Confirm `.\build.ps1` succeeds with zero warnings or errors before opening a PR.
- Include screenshots or a short GIF for visual or UI changes.
- Follow the [Code & Security guidelines](SECURITY.md) for any network or system-level changes.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>
