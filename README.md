# Long Timer

A calm, offline-first Windows desktop studio for long-horizon countdowns, DST-safe schedules, translucent floating overlays, and personal progress trackers.

[![CI](https://img.shields.io/github/actions/workflow/status/devangkachhadiya98/long-timer/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/devangkachhadiya98/long-timer/actions/workflows/ci.yml)
[![Release](https://img.shields.io/badge/release-v1.1.0-2563eb?style=flat-square)](https://github.com/devangkachhadiya98/long-timer/releases/tag/v1.1.0)
[![Stack](https://img.shields.io/badge/.NET_8-WinForms_%C2%B7_Win32-1e293b?style=flat-square)](Directory.Build.props)
[![Platform](https://img.shields.io/badge/platform-Windows_10%2F11_x64-334155?style=flat-square)](https://github.com/devangkachhadiya98/long-timer/releases)

[Visual Tour](#visual-tour) · [Architecture](#architecture) · [Download](#download--install) · [Build](#build--verify) · [Docs](#documentation)

![Long Timer Dashboard and Floating Overlay](docs/screenshots/hero-showcase.png)

## Why I Built It

Windows Clock handles quick kitchen timers well, but falls short when tracking multi-month launches, recurring work schedules, or floating countdowns that stay visible over full-screen apps. Long Timer started as a personal utility for my own daily work and steadily grew into a full desktop workspace as new needs came up.

- **Any horizon, exact pause rules:** Count from 1 second to 1,000,000 days or a fixed calendar date, choosing per timer whether pausing freezes remaining time or keeps the target deadline anchored.
- **Click-through layered overlays:** Renders premultiplied `32bpp PArgb` cards via Win32 `UpdateLayeredWindow`, dimming the background (`30-100%`) while digits stay sharp and mouse clicks pass straight through.
- **Resilient & DST-safe:** Local schedules handle spring-forward gaps, fall-back repeats, and laptop sleep without drift, persisted via DTD-prohibited atomic XML with `.bak` failover.
- **Adaptive, contrast-checked themes:** **Follow Windows**, **Light**, and **Dark** modes across five accents (**Teal**, **Blue**, **Violet**, **Rose**, **Slate**) verified automatically for WCAG AA contrast.

## Visual Tour

<table>
  <tr>
    <td colspan="2"><img src="docs/screenshots/overlays-showcase.png" alt="Floating Overlay Variants" /><p align="center"><sub>Floating Overlay Variants · Tiny, Medium & Large via UpdateLayeredWindow (30-100% opacity, click-through)</sub></p></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/trackers-analytics.png" alt="Custom Trackers Dark Violet" /><p align="center"><sub>Custom Trackers · Dark Violet with rounded weekly analytics & status pills</sub></p></td>
    <td width="50%"><img src="docs/screenshots/edit-timer.png" alt="Edit Timer" /><p align="center"><sub>Timer Editor · pause semantics, repeating windows, sounds & sub-activities</sub></p></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/stopwatch.png" alt="Stopwatch" /><p align="center"><sub>Stopwatch · high-resolution elapsed counter, named laps & text export</sub></p></td>
    <td width="50%"><img src="docs/screenshots/reminders.png" alt="Alarms and Reminders" /><p align="center"><sub>Alarms & Reminders · DST-safe recurrences, snoozing & native toasts</sub></p></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/clock.png" alt="Analog and UTC Clock" /><p align="center"><sub>Clock · analog dial, local offset, UTC readout & ISO week</sub></p></td>
    <td width="50%"><img src="docs/screenshots/home-light.png" alt="Light Mode" /><p align="center"><sub>Light Mode · live switching across 10 verified Light/Dark accent combinations</sub></p></td>
  </tr>
</table>

## Architecture

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/architecture-dark.svg" />
  <source media="(prefers-color-scheme: light)" srcset="docs/assets/architecture-light.svg" />
  <img alt="Long Timer modular architecture diagram" src="docs/assets/architecture-light.svg" />
</picture>

- `LongTimer.Core` (`net8.0`) has zero UI dependencies, keeping scheduling math and atomic persistence testable on Linux CI and Docker (**39 xUnit tests**).
- Windows CI builds the full client and runs **307 headless UI checks** covering DPI scaling, overlays, and WCAG AA contrast across every theme/accent pair.
- **Next up:** Tracker CSV export, a keyboard command palette, and signed Microsoft Store (MSIX) packaging.

## Download & Install

- **Installer (Recommended):** `LongTimer-Setup-1.1.0.exe` from [GitHub Releases](https://github.com/devangkachhadiya98/long-timer/releases) (self-contained .NET 8, upgrades in place preserving `%LOCALAPPDATA%\LongTimer\Data\settings.xml`).
- **Portable ZIP:** `LongTimer-win-x64.zip` (extract anywhere and run `LongTimer.exe`).

<details>
<summary>Verification, SmartScreen & privacy notes</summary>

- **Checksums & Provenance:** Verify with `SHA256SUMS.txt` (`Get-FileHash .\LongTimer-Setup-1.1.0.exe -Algorithm SHA256`) or `gh attestation verify LongTimer-Setup-1.1.0.exe --owner devangkachhadiya98`.
- **SmartScreen / Smart App Control:** Release binaries are currently unsigned. Click **More info -> Run anyway** after verifying checksums, or build from source below.
- **Offline by default:** Update checks run only when triggered manually (or enabled explicitly) in **Settings -> Updates**.

</details>

## Build & Verify

```powershell
dotnet test LongTimer.sln -c Release
dotnet run --project src/LongTimer.App/LongTimer.App.csproj

# 307 headless UI, DPI, overlay & WCAG contrast checks
dotnet build src/LongTimer.App/LongTimer.App.csproj -c Release
src/LongTimer.App/bin/Release/net8.0-windows10.0.19041.0/LongTimer.exe --render ./ui-check 1320

# Package Setup EXE + portable ZIP + SHA256SUMS.txt (or Docker Core tests)
powershell -ExecutionPolicy Bypass -File .\scripts\Publish-Release.ps1
docker build -t longtimer-core-tests . && docker run --rm longtimer-core-tests
```

## Documentation

[Architecture](docs/ARCHITECTURE.md) · [Changelog](CHANGELOG.md) · [Security](SECURITY.md) · [License](LICENSE) (All Rights Reserved)
