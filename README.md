# Long Timer

A native **.NET 8** Windows desktop application for long-horizon countdowns, recurring schedules, stopwatch splits, reminders, and custom record tracking, backed by a cross-platform domain engine.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-WinForms%20%2B%20WinRT-239120?logo=csharp&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20%7C%20Core%20Linux-0078D6?logo=windows&logoColor=white)
![Tests](https://img.shields.io/badge/Tests-xUnit-2ea44f)
![License](https://img.shields.io/badge/License-All%20Rights%20Reserved-red)
<!-- After pushing to GitHub, uncomment and replace <your-github-username>/<repo-name>:
[![CI](https://github.com/<your-github-username>/<repo-name>/actions/workflows/ci.yml/badge.svg)](https://github.com/<your-github-username>/<repo-name>/actions/workflows/ci.yml)
-->

![Long Timer Dashboard and Floating Overlay](docs/screenshots/hero-showcase.png)

---

## Capabilities & Technical Specifications

| Component | Capabilities | Implementation |
| :--- | :--- | :--- |
| **Countdowns** | 1-second to 1,000,000-day durations, fixed calendar deadlines, milestone progress bar, nested sub-activities, elapsed break offsets | `Countdown`, `CountdownMilestones`, `TimerActivity`, `BreakReminder` |
| **Pause Semantics** | Per-timer toggle between freezing remaining time (duration default) and anchoring the target finish instant (deadline default) | `Countdown.FreezeWhenPaused`, `ChangePauseBehavior` |
| **Recurring Schedules** | Daily, weekday, weekend, and custom day-mask schedules with fixed durations or fixed local finish clocks (including overnight rollover) | `TimerRepeat`, `StatusSchedule`, `Reminder` |
| **Floating Overlays** | Always-on-top `Tiny`, `Medium`, and `Large` cards, single or multi-timer grouping, 30-100% opacity, click-through mode, per-monitor bounds restore | `UpdateLayeredWindow` (`32bpp PArgb` DIB), `WS_EX_LAYERED` / `WS_EX_TRANSPARENT` |
| **Stopwatch & Clock** | High-resolution elapsed timer, named lap splits, text export, floating mini-overlay, analog/digital local + UTC clock, ISO week readout | `System.Diagnostics.Stopwatch`, GDI+ custom `ClockFace` |
| **Custom Trackers** | User-defined schemas (`Text`, `Number`, `Date`, `Checkbox`), workflow statuses, record change history, linked timer summaries, weekly/status charts | `TrackerDefinition`, `TrackerWindow`, GDI+ `TrackerChart` |
| **System Integration** | Native Windows toast notifications with protocol activation, synthesized in-memory PCM alert tones, tray background mode, wake/startup alerts, keep-awake | CsWinRT `ToastNotificationManager`, `SetThreadExecutionState`, `PowerModeChanged` |
| **Persistence & Updates** | Local XML state store with DTD-prohibited loading, atomic `.bak` failover, backup export/import, opt-in user-controlled GitHub Releases version check | `StateStore` (`XmlReader` + `File.Replace`), `UpdateChecker` |

---

## Floating Overlays

Floating widgets render directly through Win32 `UpdateLayeredWindow` using premultiplied alpha DIB sections. Background opacity adjusts independently of foreground typography, and optional click-through (`WS_EX_TRANSPARENT`) keeps timers visible over full-screen tools without capturing mouse input.

![Floating Overlay Variants](docs/screenshots/overlays-showcase.png)

---

## Application Views

| Custom Trackers & Weekly Analytics | Timer Configuration & Timing Modes |
| :---: | :---: |
| ![Trackers Analytics](docs/screenshots/trackers-analytics.png) | ![Edit Timer](docs/screenshots/edit-timer.png) |

| Stopwatch & Named Lap Splits | Alarms & Recurring Reminders |
| :---: | :---: |
| ![Stopwatch](docs/screenshots/stopwatch.png) | ![Reminders](docs/screenshots/reminders.png) |

| Floating Popup Picker |
| :---: |
| ![Popup Picker](docs/screenshots/popup-picker.png) |

---

## Architecture

The codebase separates platform-independent scheduling, validation, and persistence (`LongTimer.Core`) from the native Windows desktop presentation layer (`LongTimer.App`).

```mermaid
flowchart LR
    Core["LongTimer.Core (net8.0)<br/>Countdowns, DST Schedulers, Atomic XML Store"]
    App["LongTimer.App (net8.0-windows10.0.19041.0)<br/>WinForms UI, Layered Overlays, CsWinRT Toasts"]
    Tests["LongTimer.Core.Tests (xUnit + Coverlet)<br/>38 Unit Tests across 9 Suites"]

    App --> Core
    Tests --> Core
```

### Key Implementation Details

- **DST-Safe Scheduling:** Local calendar rules (`TimerRepeat`, `StatusSchedule`, `Reminder`) evaluate `DateTimeKind.Unspecified` timestamps against `TimeZoneInfo.IsInvalidTime` so spring-forward gaps step cleanly to the first valid local minute and fall-back transitions fire once. Late scheduler ticks after sleep anchor runs to their scheduled slot without cumulative drift.
- **Per-Pixel Alpha Overlays:** WinForms form-level `Opacity` dims text alongside the window background. `TimerPopup` bypasses this by painting into an off-screen `PixelFormat.Format32bppPArgb` bitmap and blitting via `UpdateLayeredWindow`, preserving crisp text over translucent rounded cards.
- **Atomic Crash-Safe Storage:** `StateStore.Save` validates object invariants, writes to a staging `.tmp` file, flushes OS buffers (`Flush(true)`), and swaps atomically via `File.Replace` while maintaining a `.bak` snapshot for transparent recovery on startup.
- **Dual-OS Testability:** Keeping `LongTimer.Core` strictly on `net8.0` allows running the full unit test suite and Cobertura coverage reports natively on Linux CI (`ubuntu-latest`) and inside the repository's `Dockerfile`, while Windows CI validates the full desktop build and executes 141 headless UI assertions.

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for state machines, sequence diagrams, and module details.

---

## Download & Install (Windows)

End users do not need the .NET SDK or Visual Studio.

1. **Windows Installer (Recommended):** Download **`LongTimer-Setup-1.0.0.exe`** from [GitHub Releases](https://github.com/<your-github-username>/long-timer/releases) and run it:
   - Includes the self-contained .NET 8 Windows Desktop runtime (works **100% offline**, zero prerequisite downloads).
   - Standard Setup Wizard: choose the install folder, toggle **Desktop shortcut**, **Start Menu shortcut**, and **Launch at Windows sign-in**, and uninstall cleanly via Windows **Apps & Features**.
   - Installing a newer version upgrades in place while preserving your saved timers, reminders, and settings in `%LOCALAPPDATA%\LongTimer\Data\settings.xml`.
2. **Portable ZIP:** Download **`LongTimer-win-x64.zip`**, extract anywhere, and launch `LongTimer.exe` (self-contained `win-x64`, zero external `.NET` runtime prerequisite).
3. **User-Controlled Updates:** Long Timer stays **100% offline by default**. In **Settings -> Updates**, you can click **Check for updates** manually or optionally enable **Check for updates at startup**; the app never downloads or installs updates automatically.

### Windows SmartScreen & Verification

Pre-built GitHub Release binaries are currently **unsigned** (no commercial Authenticode certificate). On another PC:

- **Checksum & Provenance:** Verify downloads against `SHA256SUMS.txt` (`Get-FileHash .\LongTimer-Setup-1.0.0.exe -Algorithm SHA256`) or check the GitHub build provenance (`gh attestation verify LongTimer-Setup-1.0.0.exe --owner <your-github-username>`).
- **Windows Defender SmartScreen:** If Windows shows *"Windows protected your PC"*, click **More info -> Run anyway** after verifying the checksum/attestation.
- **Windows 11 Smart App Control:** On clean Windows 11 installations with Smart App Control in **Evaluation** or **On** mode, unsigned executables may be blocked outright. In that case, build and run directly from source with `dotnet run --project src/LongTimer.App/LongTimer.App.csproj -c Release`.

---

## Build, Test & Packaging

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0.x`)
- Windows 10 or 11 to build and run `LongTimer.App` (Linux/macOS or Docker can build and test `LongTimer.Core`)

### Build and Run (Windows)
```powershell
git clone https://github.com/<your-github-username>/long-timer.git
cd long-timer

# Build and run the unit test suite
dotnet test LongTimer.sln -c Release

# Launch the desktop application
dotnet run --project src/LongTimer.App/LongTimer.App.csproj
```

### Headless UI Verification
Renders every window and executes 141 layout, DPI-scaling, overlay, and interaction assertions into a temporary folder without touching user settings:
```powershell
dotnet build src/LongTimer.App/LongTimer.App.csproj -c Release
src/LongTimer.App/bin/Release/net8.0-windows10.0.19041.0/LongTimer.exe --render ./ui-check 1320
```

### Core Tests in Docker (Linux)
```bash
docker build -t longtimer-core-tests .
docker run --rm longtimer-core-tests
```

### Package Installer & Portable Release
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Publish-Release.ps1
```
Builds in Release, runs all xUnit tests and headless UI checks, and outputs both the self-contained Windows Setup installer (`artifacts/LongTimer-Setup-1.0.0.exe`) and the portable package (`artifacts/LongTimer-win-x64.zip`) alongside `artifacts/SHA256SUMS.txt`.

---

## Project Structure

```text
├── .github/
│   ├── workflows/ci.yml       # Ubuntu Core coverage tests + Windows full build & UI check
│   ├── workflows/release.yml  # Tag-triggered Windows Setup, portable ZIP & SHA256SUMS publisher
│   └── dependabot.yml         # Weekly NuGet & GitHub Actions dependency updates
├── docs/
│   ├── ARCHITECTURE.md        # Module topology, lifecycle state machine & tick sequence
│   └── screenshots/           # Rendered application & overlay showcase images
├── installer/
│   └── LongTimer.iss          # Inno Setup 6 Windows installer script (shortcuts, tray, uninstall)
├── scripts/
│   └── Publish-Release.ps1    # Automated test, UI verification, ZIP & Setup.exe release script
├── src/
│   ├── LongTimer.Core/        # Cross-platform domain models, schedulers & atomic XML store
│   └── LongTimer.App/         # WinForms UI, layered overlays, CsWinRT toasts & trackers
├── tests/
│   └── LongTimer.Core.Tests/  # xUnit + Coverlet test suite
├── Directory.Build.props      # Centralized .NET analyzers, determinism & copyright metadata
├── Dockerfile                 # Reproducible Linux .NET 8 container for Core tests
├── SECURITY.md                # Offline security posture & vulnerability reporting policy
└── LongTimer.sln
```

---

## License

**All Rights Reserved: Source-Available Portfolio License.**  
Copyright (c) 2026 Devang Kachhadiya. See [LICENSE](LICENSE) for evaluation permissions and restrictions.
