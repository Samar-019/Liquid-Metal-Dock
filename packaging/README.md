# Package Manifests (WinGet & Scoop)

This folder ships ready-to-submit package manifests for **Liquid Metal Dock v2.4.3**:

- **Scoop:** `packaging/scoop/liquid-metal-dock.json` (uses `LiquidMetalDock-Portable.exe` with `autoupdate`)
- **WinGet:** `packaging/winget/Samar-019.LiquidMetalDock.yaml` (singleton manifest v1.6.0 using `LiquidMetalDock-Setup.exe` with silent `/S`)

<p align="center">
  <img src="../docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Local Scoop Install
```powershell
scoop install .\packaging\scoop\liquid-metal-dock.json
```

<p align="center">
  <img src="../docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## Submitting to Official WinGet (`microsoft/winget-pkgs`)
1. Fork https://github.com/microsoft/winget-pkgs
2. Copy `packaging/winget/Samar-019.LiquidMetalDock.yaml` to:
   `manifests/s/Samar-019/LiquidMetalDock/2.4.3/Samar-019.LiquidMetalDock.yaml`
3. Validate with `winget validate .\manifests\s\Samar-019\LiquidMetalDock\2.4.3`
4. Open a pull request.

<p align="center">
  <img src="../docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>
