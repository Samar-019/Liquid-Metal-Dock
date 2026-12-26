# Changelog

All notable changes to **Liquid Metal Dock** are documented in this file.

## [v2.3.0] — 2026-12-26

### Added
- **All 12 In-App Theme & Border Glow Modes (`Settings > Look`):** Expanded `GlowBorder` (`Liquid.cs`) to include all 12 website themes — **`Rainbow`**, **`Neon`**, **`RGB`**, **`Aurora`**, **`Liquid Metal`**, **`Sunset`**, **`Ocean`**, **`Emerald`**, **`Sakura`**, **`Gold`**, **`Ice`**, and **`Crimson`** (plus **`Off`**) — animating seamlessly across the dock, window previews, and glass panels.
- **Website Multi-Colour Overhaul (`docs/index.html`):** Added **7 new website themes** (12 total) with a navbar **Theme Picker dropdown**, `localStorage` persistence, a full-screen live multi-colour WebGL glow shader (`#sea`), animated viewport/card border rims, FAQ accordion, Open Graph / Twitter metadata, and mobile polish.
- **Repository Quality:** Added `Build & Self-Test CI` (`.github/workflows/ci.yml`), `CODE_OF_CONDUCT.md`, `docs/robots.txt`, `docs/sitemap.xml`, and enabled **GitHub Discussions**.
- Updated `--selftest` to validate all 13 `BorderFx` modes (`Off` + 12 themes).

## [v2.2.0] — 2026-12-26

### Added
- **All 12 Native Windows Cursor Effects (`Settings > Cursor`):** Added a 1-click **4×3** **`FxPresetList`** grid (`All Combo`, `Comet`, `Neon`, `Aurora`, `RGB`, `Liquid Metal`, `Ripple`, `Sparkle`, `Fireworks`, `Halo Ring`, `Glitch`, `Off`) applying matching native Windows pointer + trail + click effects system-wide (`Library.cs`, `Settings.xaml`).
- **Expanded Trail & Click Engines (`Sparks.cs`):** Added **`All Combo`**, **`Aurora`**, **`RGB`**, **`Liquid Metal`**, **`Ripple`**, **`Halo Ring`**, and **`Glitch`** trails plus **`All Combo`**, **`Neon Burst`**, **`Liquid Metal`**, and **`Glitch`** click effects — keeping all previous trails & clicks intact with safe palette indexing.
- Updated `--selftest` to verify all 12 presets and new trail/click effect registrations.

## [v2.1.0] — 2026-12-26

### Added
- **In-App Multi-Colour Border Glow Modes (`Settings > Look`):** Added selectable **`Off`**, **`Rainbow`**, **`Neon`**, **`RGB`**, and **`Aurora`** animated borders via a shared zero-overhead `GlowBorder` engine (`Liquid.cs`).
  - Live-rippling border glow on the main dock bar (`LiquidBar`), synced with mouse wave physics and compatible with both GPU shader and fallback rendering.
  - Smooth blooming border glow on window previews (`Preview.cs`) and Quick Settings / all glass pop-out panels (`Panels.cs`).
  - 5 mini live-preview glow cards inside **`Settings > Look` → `Border glow`** (`Settings.xaml`).
- **Website UI/UX Redesign (`docs/index.html`):** Unified Obsidian Glass & Molten Liquid Metal design system with floating navbar, dedicated **Interactive Cursor Studio** with **12 custom animated cursor pointers & FX**, live playground pad, Bento gallery with lightbox, and verified SHA-256 Download Hub.

### Fixed
- **In-App Auto-Updater (`Update.cs`):** Updated release asset lookup from the removed `LiquidMetalDock.exe` to **`LiquidMetalDock-Portable.exe`** (and updated `--selftest` accordingly) so automatic updates detect and verify future releases cleanly.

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
