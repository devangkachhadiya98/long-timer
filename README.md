# Long Timer

Native .NET 8 Windows desktop studio for long-horizon countdowns, DST-safe recurring schedules, per-pixel alpha overlays, and custom trackers.

[![CI](https://img.shields.io/github/actions/workflow/status/devangkachhadiya98/long-timer/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/devangkachhadiya98/long-timer/actions/workflows/ci.yml)
[![Release](https://img.shields.io/badge/release-v1.0.0-2563eb?style=flat-square)](https://github.com/devangkachhadiya98/long-timer/releases/tag/v1.0.0)
[![Stack](https://img.shields.io/badge/.NET_8-WinForms_%C2%B7_Win32-1e293b?style=flat-square)](Directory.Build.props)
[![Platform](https://img.shields.io/badge/platform-Windows_10%2F11_x64-334155?style=flat-square)](https://github.com/devangkachhadiya98/long-timer/releases)

[Capabilities](#capabilities) · [Architecture](#architecture) · [Download](#download--install) · [Build](#build--verify) · [Docs](#documentation)

![Long Timer Dashboard and Floating Overlay](docs/screenshots/hero-showcase.png)

## Capabilities

| Component | Details |
| :--- | :--- |
| **Countdowns & Pause Modes** | 1-second to 1,000,000-day durations, fixed calendar deadlines, milestone bars, nested sub-activities, and per-timer pause behavior (freeze remaining vs. anchor deadline) |
| **DST-Safe Schedules** | Daily, weekday, weekend, and custom day-mask rules with overnight rollover evaluated safely against `TimeZoneInfo.IsInvalidTime` |
| **Per-Pixel Alpha Overlays** | Always-on-top `Tiny`/`Medium`/`Large` cards rendered via `UpdateLayeredWindow` (`32bpp PArgb` DIB), 30-100% opacity, click-through mode, per-monitor restore |
| **Stopwatch & Clock** | High-resolution elapsed timer, named lap splits, text export, floating mini-overlay, analog/digital local + UTC clock with ISO week |
| **Custom Trackers** | User-defined schemas (`Text`, `Number`, `Date`, `Checkbox`), workflow statuses, record history, linked timer summaries, and GDI+ analytics charts |
| **Persistence & Toasts** | Atomic XML store (`XmlReader` DTD-prohibited + `File.Replace` `.bak` failover), CsWinRT toast notifications, in-memory PCM alert tones, and opt-in update checks |

<details>
<summary>More screenshots (Floating overlays, Trackers, Editor, Stopwatch, Reminders, Picker)</summary>

<br/>

<table>
  <tr>
    <td colspan="2"><img src="docs/screenshots/overlays-showcase.png" alt="Floating Overlay Variants" /><p align="center"><sub>Floating Overlay Variants (UpdateLayeredWindow)</sub></p></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/trackers-analytics.png" alt="Trackers Analytics" /><p align="center"><sub>Custom Trackers & Weekly Analytics</sub></p></td>
    <td width="50%"><img src="docs/screenshots/edit-timer.png" alt="Edit Timer" /><p align="center"><sub>Timer Configuration & Timing Modes</sub></p></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/stopwatch.png" alt="Stopwatch" /><p align="center"><sub>Stopwatch & Named Lap Splits</sub></p></td>
    <td width="50%"><img src="docs/screenshots/reminders.png" alt="Reminders" /><p align="center"><sub>Alarms & Recurring Reminders</sub></p></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><img src="docs/screenshots/popup-picker.png" alt="Popup Picker" width="60%" /><p align="center"><sub>Floating Popup Picker</sub></p></td>
  </tr>
</table>

</details>

## Architecture

```mermaid
flowchart LR
    Core["LongTimer.Core (net8.0)<br/>Countdowns, DST Schedulers, Atomic XML Store"]
    App["LongTimer.App (WinForms)<br/>Layered Overlays, CsWinRT Toasts, Trackers"]
    Tests["LongTimer.Core.Tests<br/>38 xUnit Tests + 141 Headless UI Checks"]
    App --> Core
    Tests --> Core
```

- **DST-safe evaluation:** Unspecified local calendar rules step cleanly across spring-forward gaps and fire once on fall-back transitions without cumulative drift after sleep.
- **Crisp translucent cards:** `TimerPopup` blits premultiplied `32bpp PArgb` bitmaps via Win32 `UpdateLayeredWindow`, dimming only the card background while keeping text razor-sharp.
- **Dual-OS verification:** `LongTimer.Core` targets platform-neutral `net8.0` for Linux CI and Docker tests, while Windows CI executes the full build and 141 headless UI assertions. See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Download & Install

- **Installer (Recommended):** Download `LongTimer-Setup-1.0.0.exe` from [GitHub Releases](https://github.com/devangkachhadiya98/long-timer/releases) (self-contained .NET 8 runtime, upgrades in place preserving `%LOCALAPPDATA%\LongTimer\Data\settings.xml`).
- **Portable ZIP:** Download `LongTimer-win-x64.zip`, extract anywhere, and run `LongTimer.exe` (zero prerequisite downloads).

<details>
<summary>Checksum verification & Windows SmartScreen notes</summary>

- **SHA-256 & Provenance:** Verify against `SHA256SUMS.txt` (`Get-FileHash .\LongTimer-Setup-1.0.0.exe -Algorithm SHA256`) or GitHub attestations (`gh attestation verify LongTimer-Setup-1.0.0.exe --owner devangkachhadiya98`).
- **SmartScreen / Smart App Control:** Release binaries are currently unsigned. Click **More info -> Run anyway** after verifying checksums, or build from source on strict Windows 11 Smart App Control installs.
- **Offline by default:** Update checks only run when triggered manually (or enabled explicitly) in **Settings -> Updates**.

</details>

## Build & Verify

Requires [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (Windows 10/11 for `LongTimer.App`; Linux/macOS/Docker for `LongTimer.Core`).

```powershell
dotnet test LongTimer.sln -c Release
dotnet run --project src/LongTimer.App/LongTimer.App.csproj

# 141 headless UI, DPI, and overlay assertions
dotnet build src/LongTimer.App/LongTimer.App.csproj -c Release
src/LongTimer.App/bin/Release/net8.0-windows10.0.19041.0/LongTimer.exe --render ./ui-check 1320

# Package Setup EXE + portable ZIP + SHA256SUMS.txt
powershell -ExecutionPolicy Bypass -File .\scripts\Publish-Release.ps1

# Core tests in Docker (Linux)
docker build -t longtimer-core-tests .
docker run --rm longtimer-core-tests
```

## Documentation

[Architecture](docs/ARCHITECTURE.md) · [Security Policy](SECURITY.md) · [License](LICENSE) (All Rights Reserved)
