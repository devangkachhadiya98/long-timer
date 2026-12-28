# Long Timer

A calm, offline-first Windows desktop workspace for tracking long-term goals, recurring schedules, floating countdowns, and personal progress without clutter.

[![CI](https://img.shields.io/github/actions/workflow/status/devangkachhadiya98/long-timer/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/devangkachhadiya98/long-timer/actions/workflows/ci.yml)
[![Release](https://img.shields.io/badge/release-v1.1.0-2563eb?style=flat-square)](https://github.com/devangkachhadiya98/long-timer/releases/tag/v1.1.0)
[![Stack](https://img.shields.io/badge/.NET_8-WinForms_%C2%B7_Win32-1e293b?style=flat-square)](Directory.Build.props)
[![Platform](https://img.shields.io/badge/platform-Windows_10%2F11_x64-334155?style=flat-square)](https://github.com/devangkachhadiya98/long-timer/releases)

[What It Does](#what-it-does) · [Workspaces](#inside-the-app) · [Themes](#adaptive-light--dark-themes) · [Architecture](#architecture) · [Download](#download--install) · [Build](#build--verify)

![Long Timer Dashboard and Floating Overlay](docs/screenshots/hero-showcase.png)

## What It Does

Windows Clock handles quick kitchen timers well, but falls short when you are counting down weeks to a launch, running recurring daily schedules, or keeping a live clock visible over full-screen work. Long Timer fills that gap in one native, offline desktop app:

- **Plan across any horizon:** Track anything from a 25-minute focus sprint to a 1,000,000-day milestone or fixed calendar deadline, with visual progress milestones, nested sub-activities, and per-timer pause rules (freeze remaining time vs. keep the target date fixed).
- **Stay visible without getting in the way:** Pin translucent `Tiny`, `Medium`, or `Large` countdown cards above any window with adjustable opacity (`30-100%`), optional click-through mode so mouse clicks pass straight to the app underneath, and automatic multi-monitor position restore.
- **Automate routines reliably:** Schedule daily, weekday, weekend, or custom day-mask timers (including overnight runs that cross midnight) plus interval reminders, break alerts, and sleep-resilient check-ins that survive restarts and daylight saving changes.
- **Log progress alongside time:** Pair timers with custom record trackers (`Text`, `Number`, `Date`, `Checkbox`), workflow statuses, update history, and built-in weekly trend charts.

## Inside the App

| Workspace | What You Can Do |
| :--- | :--- |
| **Timers** | Create duration or date-based countdowns, switch views (`Overview`, `Calendar`, `Total days`, `Total hours`), track nested sub-activities, add break reminders, and configure per-timer alert sounds and wake/startup status reports |
| **Floating Overlays** | Pop out single timers, combined groups, or the live stopwatch as borderless always-on-top cards rendered with crisp text over a translucent background, with right-click quick controls and tray recovery for click-through cards |
| **Reminders & Activity** | Schedule one-time alarms or recurring reminders (`Daily`, `Weekdays`, `Weekly`, `Interval`), review recent notifications in a searchable log, snooze past alerts (`5-60 min`), and send native Windows toast notifications |
| **Stopwatch** | Run a high-resolution elapsed stopwatch (with its own floating mini-card), mark and rename lap splits, and export splits to plain text |
| **Clock** | Glance at a live analog dial alongside local date/time, UTC offset, UTC digital readout, ISO week number, and day-of-year counter |
| **Custom Trackers** | Build your own lightweight databases (reading lists, workouts, lab logs, applications) with custom typed fields, status stages, edit history, and automatic weekly bar charts |
| **Settings & Backups** | Switch themes and accents live, toggle launch-at-sign-in and keep-awake/display-awake power locks, preview synthesized PCM alert tones, and export/import full XML backups |

## Adaptive Light & Dark Themes

Choose **Follow Windows**, **Light**, or **Dark** alongside five contrast-checked accent palettes (**Teal**, **Blue**, **Violet**, **Rose**, **Slate**) in **Settings -> Appearance**. Changes apply live across the sidebar, hero cards, tables, dropdowns, dialogs, tracker charts, and open floating overlays. Every theme and accent combination is verified automatically against WCAG AA contrast ratios during CI.

![Long Timer Dark Mode with Violet Accent](docs/screenshots/dark-violet-theme.png)

<details>
<summary>Explore more screenshots (Overlays, Trackers, Timer Editor, Stopwatch, Reminders, Popup Picker)</summary>

<br/>

<table>
  <tr>
    <td colspan="2"><img src="docs/screenshots/overlays-showcase.png" alt="Floating Overlay Variants" /><p align="center"><sub>Floating Overlay Variants (Tiny, Medium, Large)</sub></p></td>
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
    App["LongTimer.App (WinForms)<br/>Theme Engine, Layered Overlays, Toasts, Trackers"]
    Tests["LongTimer.Core.Tests<br/>39 xUnit Tests + 307 Headless UI & Contrast Checks"]
    App --> Core
    Tests --> Core
```

- **DST-safe scheduling:** Unspecified local calendar rules step cleanly across spring-forward gaps and fire once on fall-back transitions without cumulative drift after sleep.
- **Crisp translucent overlays:** `TimerPopup` blits premultiplied `32bpp PArgb` bitmaps via Win32 `UpdateLayeredWindow`, dimming only the card background while keeping foreground text opaque.
- **Safe local persistence:** Atomic XML writes (`XmlReader` DTD-prohibited + `Flush(true)` + `File.Replace` `.bak` failover) keep saved timers, reminders, and settings resilient against crashes or power loss.
- **Dual-OS CI verification:** `LongTimer.Core` targets platform-neutral `net8.0` for Linux CI and Docker tests, while Windows CI runs the full build and 307 headless UI, layout, overlay, and theme-contrast assertions. See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Download & Install

- **Installer (Recommended):** Download `LongTimer-Setup-1.1.0.exe` from [GitHub Releases](https://github.com/devangkachhadiya98/long-timer/releases) (self-contained .NET 8 runtime, upgrades in place while preserving `%LOCALAPPDATA%\LongTimer\Data\settings.xml`).
- **Portable ZIP:** Download `LongTimer-win-x64.zip`, extract anywhere, and run `LongTimer.exe` (no separate .NET install required).

<details>
<summary>Checksum verification & Windows SmartScreen notes</summary>

- **SHA-256 & Provenance:** Verify against `SHA256SUMS.txt` (`Get-FileHash .\LongTimer-Setup-1.1.0.exe -Algorithm SHA256`) or GitHub attestations (`gh attestation verify LongTimer-Setup-1.1.0.exe --owner devangkachhadiya98`).
- **SmartScreen / Smart App Control:** Release binaries are currently unsigned. Click **More info -> Run anyway** after verifying checksums, or build from source on strict Windows 11 Smart App Control installs.
- **Offline by default:** Update checks only run when triggered manually (or enabled explicitly) in **Settings -> Updates**.

</details>

## Build & Verify

Requires [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (Windows 10/11 for `LongTimer.App`; Linux/macOS/Docker for `LongTimer.Core`).

```powershell
dotnet test LongTimer.sln -c Release
dotnet run --project src/LongTimer.App/LongTimer.App.csproj

# 307 headless UI, DPI, overlay, and WCAG theme-contrast assertions
dotnet build src/LongTimer.App/LongTimer.App.csproj -c Release
src/LongTimer.App/bin/Release/net8.0-windows10.0.19041.0/LongTimer.exe --render ./ui-check 1320

# Package Setup EXE + portable ZIP + SHA256SUMS.txt
powershell -ExecutionPolicy Bypass -File .\scripts\Publish-Release.ps1

# Core tests in Docker (Linux)
docker build -t longtimer-core-tests .
docker run --rm longtimer-core-tests
```

## Documentation

[Architecture](docs/ARCHITECTURE.md) · [Changelog](CHANGELOG.md) · [Security Policy](SECURITY.md) · [License](LICENSE) (All Rights Reserved)
