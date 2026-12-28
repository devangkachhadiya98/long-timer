# Long Timer

A calm, offline-first Windows desktop workspace for long-horizon countdowns, recurring schedules, floating overlays, and personal progress tracking.

[![CI](https://img.shields.io/github/actions/workflow/status/devangkachhadiya98/long-timer/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/devangkachhadiya98/long-timer/actions/workflows/ci.yml)
[![Release](https://img.shields.io/badge/release-v1.1.0-2563eb?style=flat-square)](https://github.com/devangkachhadiya98/long-timer/releases/tag/v1.1.0)
[![Stack](https://img.shields.io/badge/.NET_8-WinForms_%C2%B7_Win32-1e293b?style=flat-square)](Directory.Build.props)
[![Platform](https://img.shields.io/badge/platform-Windows_10%2F11_x64-334155?style=flat-square)](https://github.com/devangkachhadiya98/long-timer/releases)

[The Story](#the-story--why-it-exists) · [Why Long Timer](#why-long-timer-over-typical-timers) · [Features](#what-it-can-do) · [Architecture](#architecture) · [Download](#download--install) · [Build](#build--verify)

![Long Timer Dashboard and Floating Overlay](docs/screenshots/hero-showcase.png)

## The Story & Why It Exists

Long Timer started as a personal utility I built for myself when the built-in Windows Clock app couldn't keep up with how I actually work. I needed countdowns that spanned months instead of just minutes, reminders that didn't break when my laptop slept or daylight saving shifted, and a small timer that could float over full-screen work without stealing focus or getting in the way of clicks.

Over time, what began as a single personal countdown tool evolved into a broader daily workspace: repeating work schedules, nested sub-activities, break prompts, a stopwatch with named laps, adaptive Light/Dark themes, and custom record trackers with trend charts. It is still an actively evolving personal project, and I keep refining it as new day-to-day workflows show up.

## Why Long Timer Over Typical Timers

- **Built for both 25 minutes and 250 days:** Track short focus sprints alongside multi-year milestones and fixed calendar deadlines, choosing per timer whether pausing freezes the remaining clock or keeps the target date anchored.
- **True click-through floating overlays:** Most desktop widgets sit in clunky opaque boxes. Long Timer uses Win32 layered alpha rendering so the card background dims (`30-100%`) while digits stay razor-sharp and mouse clicks pass straight through to the app underneath.
- **Sleep-resilient and DST-safe:** Local recurring schedules handle spring-forward gaps, fall-back repeats, and laptop hibernation cleanly without losing track or drifting over time.
- **Zero cloud accounts, zero noise:** Everything stays in a single atomic XML file on your machine with automatic `.bak` recovery. Update checks stay completely off unless you trigger them yourself.

## What It Can Do

| Workspace | How You Use It |
| :--- | :--- |
| **Timers** | Create duration or date-based countdowns (up to 1,000,000 days), switch display units (`Overview`, `Calendar`, `Total days`, `Total hours`), nest sub-activities, add break reminders, and customize finish sounds or wake check-ins |
| **Floating Overlays** | Pin single timers, combined groups, or the live stopwatch as borderless always-on-top cards (`Tiny`, `Medium`, `Large`) with per-monitor position restore and tray recovery for click-through cards |
| **Reminders & Activity** | Schedule one-time alarms or repeating reminders (`Daily`, `Weekdays`, `Weekly`, `Interval`), review notification history, snooze past alerts (`5-60 min`), and receive native Windows toasts |
| **Stopwatch & Clock** | Run a high-resolution stopwatch with named lap splits and text export, plus an analog/digital local + UTC clock showing ISO week and day-of-year |
| **Custom Trackers** | Build lightweight personal logs (reading lists, workouts, lab runs, applications) with custom typed fields (`Text`, `Number`, `Date`, `Checkbox`), workflow statuses, update history, and interactive weekly bar charts |
| **Themes & Backups** | Switch live between **Follow Windows**, **Light**, and **Dark** plus five contrast-checked accent palettes (**Teal**, **Blue**, **Violet**, **Rose**, **Slate**), toggle keep-awake locks, and export/import full XML backups |

![Long Timer Dark Mode with Violet Accent and Tracker Charts](docs/screenshots/dark-violet-theme.png)

<details>
<summary>Explore more screenshots (Overlays, Tracker Analytics, Timer Editor, Stopwatch, Reminders, Popup Picker)</summary>

<br/>

<table>
  <tr>
    <td colspan="2"><img src="docs/screenshots/overlays-showcase.png" alt="Floating Overlay Variants" /><p align="center"><sub>Floating Overlay Variants (Tiny, Medium, Large)</sub></p></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/trackers-analytics.png" alt="Trackers Analytics" /><p align="center"><sub>Custom Trackers & Rounded-Bar Weekly Analytics</sub></p></td>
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

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/architecture-dark.svg" />
  <source media="(prefers-color-scheme: light)" srcset="docs/assets/architecture-light.svg" />
  <img alt="Long Timer modular architecture diagram" src="docs/assets/architecture-light.svg" />
</picture>

- **Platform-neutral core:** Separating `LongTimer.Core` (`net8.0`) from the WinForms UI lets scheduling, persistence, and milestone logic run in Linux CI and Docker.
- **Resilient local storage:** `StateStore` prohibits XML DTDs, flushes writes to disk, and swaps atomically via `File.Replace` with automatic `.bak` failover if a file is corrupted.
- **Automated visual & contrast quality:** Every commit runs **39 xUnit tests** plus **307 headless UI checks** verifying DPI scaling, overlay rendering, and WCAG AA contrast across all 10 theme/accent combinations. See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Where It's Heading

- Richer tracker views (CSV export, custom status colors, and multi-period trend summaries).
- Keyboard-first quick command palette for jumping to timers, adding `+5 min`, or toggling overlays fast.
- Signed Microsoft Store (MSIX) packaging so Windows 11 installs cleanly without SmartScreen warnings.

## Download & Install

- **Installer (Recommended):** Download `LongTimer-Setup-1.1.0.exe` from [GitHub Releases](https://github.com/devangkachhadiya98/long-timer/releases) (self-contained .NET 8 runtime, upgrades in place while preserving `%LOCALAPPDATA%\LongTimer\Data\settings.xml`).
- **Portable ZIP:** Download `LongTimer-win-x64.zip`, extract anywhere, and run `LongTimer.exe` (zero prerequisite downloads).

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
