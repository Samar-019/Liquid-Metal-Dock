# Changelog

All notable changes to **Liquid Metal Dock** are documented in this file.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## [v2.4.3] — 2026-12-27

### Added &amp; Changed
- **Shared Windows 11 Fluent 2 / MSIX UI Helper (`FluentShell.cs`):** Unified Mica backdrop, rounded corners, auto Dark/Light theme (`AppsUseLightTheme`) + manual Sun/Moon toggle, high-DPI hero icon loading, SHA-256 helper, step progress indicators, and work-area height clamping across `Setup.exe`, `Portable.exe`, and the main application.
- **Modern Uninstaller Mode in `Setup.exe` (`SetupWizard.xaml`, `SetupWizard.cs`):** Added an in-window **Uninstall** mode (accessible from the Update view and via `--uninstall` / `/U`, plus silent `/U /S` &amp; `--keep-settings`) featuring a dynamic Uninstaller title bar, `"Keep my settings, notes, calendar events &amp; app groups"` option, 4-step live red progress bar, taskbar/cursor restoration, and completion card with `Reinstall` / `Close`.
- **Modern MSIX-style First-Run Installer &amp; Uninstaller in `Portable.exe` &amp; Main App (`Welcome.xaml`, `Uninstall.xaml`, `Setup.cs`, `LiquidMetalDock.cs`, `Settings.xaml`, `build.ps1`):**
  - Upgraded `Welcome.xaml` with live wallpaper + glass dock preview bar (with Fluent fallback tiles on fresh profiles), auto-collapsing **Customize** &amp; **Capabilities** drawers (with SHA-256 copy), and Fluent controls.
  - Upgraded `Uninstall.xaml`, `Setup.Confirm`, and `Setup.Remove` to replace `MessageBox` dialogs with a full in-window confirm → 4-step live progress → completion flow (with optional `--keep` settings preservation).
  - Added `Uninstall Liquid Metal Dock…` to the dock right-click menu and updated `Settings > General > Uninstall` description.
  - Embedded `LiquidMetalDock.ico` into `LiquidMetalDock.exe` (`build.ps1`) for crisp high-DPI icons in `Portable.exe` and the main app.
- **Removed Legacy Secondary Installer Assets:** Removed the legacy secondary installer build and related workflow/doc references in favor of the unified modern `LiquidMetalDock-Setup.exe` installer &amp; uninstaller.
- **Repo Maintenance:** Updated `.github/workflows/release.yml` default `workflow_dispatch` tag, `README.md` install step instructions, and `docs/sitemap.xml` `<lastmod>`.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## [v2.4.2] — 2026-12-27

### Added &amp; Changed
- **Modern Windows 11 MSIX App Installer-style `Setup.exe` (`SetupWizard.xaml`, `SetupWizard.cs`):**
  - Redesigned the standalone installer with Fluent 2 styling, borderless custom title bar (`WindowStyle="None"` + `WindowChrome`), native Windows 11 Mica backdrop, and rounded corners.
  - Automatic Windows **Dark / Light theme** detection (`AppsUseLightTheme`) plus a manual Sun/Moon toggle button.
  - Clean hero header with Publisher (`Samar-019`), Version, `x64 · Windows 11` / `MIT Open Source` / dynamic payload size badges, and crisp high-DPI app icon.
  - Smart **Update detection** (`Installed: <ver>` badge + preserves existing look/behavior settings unless the user opts to overwrite).
  - Compact auto-collapsing **Customize** drawer (Dock style, Appearance, Surface tone, Border glow theme, Weather city, startup &amp; shortcut toggles) and **Capabilities &amp; package details** drawer with embedded payload **SHA-256** and one-click Copy.
  - Replaced `MessageBox` dialogs with in-window 4-step live progress tracking, inline error banner with Retry, and a clean completion card (`Open folder` / `Launch` / `Close`).
  - Dynamic `ScrollViewer` height clamping keeps the action footer visible above the taskbar on all screen heights.
  - Preserved silent `/S` / `--silent` installation support.
- **Updated Setup Screenshot (`docs/screenshots/setup-wizard.png`):** Refreshed README preview to showcase the new MSIX App Installer-style setup wizard.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## [v2.4.1] — 2026-12-27

### Security &amp; Installer Hardening
- **Complete PE Assembly Metadata (`LiquidMetalDock.cs`, `SetupWizard.cs`):** Added `AssemblyDescription`, `AssemblyCompany`, `AssemblyCopyright`, `AssemblyFileVersion`, and `AssemblyInformationalVersion` to reduce heuristic false positives on Windows.
- **Removed `cmd.exe` Self-Delete Ping Loop (`Setup.cs`):** Replaced the hidden `cmd.exe /c for /l ... ping ... & del` uninstall cleanup with native Windows `MoveFileEx(..., MOVEFILE_DELAY_UNTIL_REBOOT)`.
- **Reproducible CI Releases &amp; SLSA Provenance (`.github/workflows/release.yml`, `.github/workflows/ci.yml`):** Release assets are now compiled directly from public source on GitHub Actions `windows-latest` with `SHA256SUMS.txt` and cryptographic **GitHub Artifact Attestations** (`gh attestation verify`).

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## [v2.4.0] — 2026-12-27

### Added
- **In-App `Auto` / `Dark` / `Light` Mode & 6 Surface Tones (`Settings > Look`):** Added `Appearance` (`Auto`, `Dark`, `Light` — `Auto` reads Windows `AppsUseLightTheme` for Glass) and `Surface tone` (`Vivid`, `Deep`, `Soft`, `Frost`, `Warm`, `Cool`) across the dock, previews, Quick Settings, and `GlowBorder` engine (`Liquid.cs`, `LiquidMetalDock.cs`, `Settings.xaml`).
- **New Live Wallpaper #18 — `Prism` (`Wall.hlsl`, `Wall.cs`):** Added an iridescent liquid-prism caustic crystal shader that reacts to your mouse and ripples.
- **New Dock Widget — `Theme switcher` (`Extra.cs`, `Widgets.cs`, `Carry.cs`):** Added a dock widget showing the live glowing theme orb — left-click cycles all 12 Border Glow themes, right-click switches `Auto` / `Dark` / `Light` and all 6 Tones.
- **New Cursor FX Preset #13 — `Prism` (`Sparks.cs`, `Library.cs`):** Added orbiting diamond-star **`Prism`** trail and chromatic shockwave **`Prism Burst`** click effect (13 one-click presets total).
- **Package Manifests & Funding:** Added Scoop manifest (`packaging/scoop/liquid-metal-dock.json`), WinGet singleton manifest (`packaging/winget/Samar-019.LiquidMetalDock.yaml`), `.github/FUNDING.yml`, and `scripts/optimize-media.ps1` (optional `ffmpeg` GIF → MP4/WebM script).
- **Website Performance (`docs/index.html`):** Added `loading="lazy" decoding="async"` on below-the-fold showcase GIFs and added the **`Prism`** cursor effect live on the website (`13` total)!

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## [v2.3.0] — 2026-12-26

### Added
- **All 12 In-App Theme & Border Glow Modes (`Settings > Look`):** Expanded `GlowBorder` (`Liquid.cs`) to include all 12 website themes — **`Rainbow`**, **`Neon`**, **`RGB`**, **`Aurora`**, **`Liquid Metal`**, **`Sunset`**, **`Ocean`**, **`Emerald`**, **`Sakura`**, **`Gold`**, **`Ice`**, and **`Crimson`** (plus **`Off`**) — animating seamlessly across the dock, window previews, and glass panels.
- **Website Multi-Colour Overhaul (`docs/index.html`):** Added **7 new website themes** (12 total) with a navbar **Theme Picker dropdown**, `localStorage` persistence, a full-screen live multi-colour WebGL glow shader (`#sea`), animated viewport/card border rims, FAQ accordion, Open Graph / Twitter metadata, and mobile polish.
- **Repository Quality:** Added `Build & Self-Test CI` (`.github/workflows/ci.yml`), `CODE_OF_CONDUCT.md`, `docs/robots.txt`, `docs/sitemap.xml`, and enabled **GitHub Discussions**.
- Updated `--selftest` to validate all 13 `BorderFx` modes (`Off` + 12 themes).

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## [v2.2.0] — 2026-12-26

### Added
- **All 12 Native Windows Cursor Effects (`Settings > Cursor`):** Added a 1-click **4×3** **`FxPresetList`** grid (`All Combo`, `Comet`, `Neon`, `Aurora`, `RGB`, `Liquid Metal`, `Ripple`, `Sparkle`, `Fireworks`, `Halo Ring`, `Glitch`, `Off`) applying matching native Windows pointer + trail + click effects system-wide (`Library.cs`, `Settings.xaml`).
- **Expanded Trail & Click Engines (`Sparks.cs`):** Added **`All Combo`**, **`Aurora`**, **`RGB`**, **`Liquid Metal`**, **`Ripple`**, **`Halo Ring`**, and **`Glitch`** trails plus **`All Combo`**, **`Neon Burst`**, **`Liquid Metal`**, and **`Glitch`** click effects — keeping all previous trails & clicks intact with safe palette indexing.
- Updated `--selftest` to verify all 12 presets and new trail/click effect registrations.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## [v2.1.0] — 2026-12-26

### Added
- **In-App Multi-Colour Border Glow Modes (`Settings > Look`):** Added selectable **`Off`**, **`Rainbow`**, **`Neon`**, **`RGB`**, and **`Aurora`** animated borders via a shared zero-overhead `GlowBorder` engine (`Liquid.cs`).
  - Live-rippling border glow on the main dock bar (`LiquidBar`), synced with mouse wave physics and compatible with both GPU shader and fallback rendering.
  - Smooth blooming border glow on window previews (`Preview.cs`) and Quick Settings / all glass pop-out panels (`Panels.cs`).
  - 5 mini live-preview glow cards inside **`Settings > Look` → `Border glow`** (`Settings.xaml`).
- **Website UI/UX Redesign (`docs/index.html`):** Unified Obsidian Glass & Molten Liquid Metal design system with floating navbar, dedicated **Interactive Cursor Studio** with **12 custom animated cursor pointers & FX**, live playground pad, Bento gallery with lightbox, and verified SHA-256 Download Hub.

### Fixed
- **In-App Auto-Updater (`Update.cs`):** Updated release asset lookup from the removed `LiquidMetalDock.exe` to **`LiquidMetalDock-Portable.exe`** (and updated `--selftest` accordingly) so automatic updates detect and verify future releases cleanly.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>

## [v2.0.0] — 2026-12-26

### Added
- Complete visual showcase on GitHub: animated `hero-banner.gif`, `effects-live.gif` (Rainbow, Neon Glow, RGB Spectrum, Aurora Lights), `dock-live-preview.gif`, `wallpapers-live.gif`, `quick-settings-live.gif`, `rainbow-divider.gif`, `dock-preview.png`, and `volume-mixer.png`.
- Interactive GitHub Pages landing page (`docs/index.html`) featuring rounded Liquid Metal hero icon, animated Rainbow/Neon/RGB/Aurora borders, and live preview gallery.
- Standalone dark Windows 11 installer wizard (`LiquidMetalDock-Setup.exe`) with `/S` silent install support and per-user installation.
- Automated GitHub Actions release workflow (`.github/workflows/release.yml`) uploading `LiquidMetalDock-Setup.exe`, `LiquidMetalDock-Portable.exe`, `LiquidMetalDock-Installer.zip`, and `LiquidMetalDock-Source.zip`.
- Repository documentation and templates: `CONTRIBUTING.md`, `SECURITY.md`, `CHANGELOG.md`, issue templates, PR template, and SHA-256 verification table.

### Changed
- Standardized project version to **`2.0.0`** across assembly metadata, installer UI, Add/Remove Programs, `README.md`, and `docs/index.html`.
- Complete rebrand to **Liquid Metal Dock** with a new raytraced molten liquid-chrome icon (`16×16` to `256×256`).
- Unified installer naming to `LiquidMetalDock-Setup.exe` and removed duplicate standalone executable artifacts from the repo and release assets.

### Fixed
- **Volume & Audio Controls:** Resolved grayed-out app/music volume slider (`-`), improved active audio session detection across Store/UWP/browser/hashed AUMIDs, preserved volume on mute/unmute, added auto-unmute on drag/scroll, mouse-wheel scrolling (±2%), and proper COM resource cleanup.
- **Quick Settings & Media:** Hardened WinRT radio access with timeouts, added clickable fallback to Windows Settings, inline right-click **Sound output** switcher, safe Dark mode registry toggle, SMTC media commands with retry cooldown, and high-DPI sizing/text-trimming fixes.
- **Volume Mixer, Brightness & System:** Added WMI brightness fallback for built-in laptop displays, hardened Volume Mixer background thread handling, and replaced hardcoded drive labels with dynamic system drive names.

<p align="center">
  <img src="docs/screenshots/rainbow-divider.gif" width="860" alt="">
</p>
