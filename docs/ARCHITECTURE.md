# Architecture Overview

Long Timer is structured as a two-layer **.NET 8** solution separating pure, platform-agnostic domain logic from native Windows desktop presentation.

## 1. Module Topology

```mermaid
flowchart LR
    subgraph Core["LongTimer.Core (net8.0)"]
        Models["Domain Models<br/>Countdown, Reminder, TimerRepeat<br/>StatusSchedule, BreakReminder, TimerActivity<br/>TrackerDefinition"]
        Scheduling["Milestone & Recurrence Engine<br/>CountdownMilestones, DST-Safe Schedulers"]
        Store["Atomic Persistence<br/>StateStore (Temp + File.Replace + .bak)"]
        Updates["Update Verification<br/>UpdateChecker (Opt-in GitHub Releases API)"]
    end

    subgraph App["LongTimer.App (net8.0-windows10.0.19041.0)"]
        Main["MainForm Workspace<br/>Timers, Stopwatch, Reminders, Clock, Activity, Settings"]
        Dialogs["Configuration Dialogs<br/>TimerOptions, Repeat, Status, Breaks, Activities"]
        Overlays["Layered Floating Overlays<br/>TimerPopup, UpdateLayeredWindow (32bpp PArgb)"]
        Platform["Windows Integrations<br/>CsWinRT Toasts, PCM Synth Audio, Tray, DWM Title Bar"]
        Trackers["Tracker Studio<br/>TrackerWindow, GDI+ Weekly & Status Charts"]
    end

    Tests["LongTimer.Core.Tests (xUnit)"] --> Core
    App --> Core
```

## 2. Countdown Lifecycle State Machine

Each `Countdown` maintains explicit state transitions governed by `FreezeWhenPaused` (freeze remaining ticks vs. keep target UTC deadline fixed) and optional `TimerRepeat` rules.

```mermaid
stateDiagram-v2
    [*] --> Ready: Countdown.Create(duration)
    [*] --> Scheduled: SetRepeat(rule)
    Ready --> Running: Start(now)
    Scheduled --> Running: AdvanceSchedule(now) / Start(now)
    Running --> Paused: Pause(now)
    Paused --> Running: Start(now)
    Running --> Finished: CheckDue(now >= DueUtc)
    Paused --> Finished: Start(now) when fixed deadline passed
    Finished --> Running: Start(now) / Extend(amount)
    Finished --> Ready: Reset()
    Paused --> Ready: Reset()
```

## 3. Scheduler Tick & Atomic Persistence Flow

On each 1-second UI tick (and immediately on `PowerModes.Resume` wake events), `MainForm.Tick` evaluates due timers, sub-activities, break offsets, reminders, snoozes, and scheduled status updates before persisting changes atomically.

```mermaid
sequenceDiagram
    participant T as 1s Timer / Wake Event
    participant M as MainForm.Tick
    participant C as LongTimer.Core Models
    participant S as StateStore (XML)
    participant W as WinRT Toast & Audio

    T->>M: Tick(waking)
    M->>C: CollectActivityNotices / CheckDue / AdvanceSchedule / TakeDueBreak
    M->>C: Evaluate Reminders, Deadline Notices & StatusSchedules
    alt State changed or notices due
        M->>S: Save(path, AppState) via .tmp + Flush(true) + File.Replace(.bak)
        M->>W: Play PCM/Windows sound & ToastNotificationManager.Show()
    end
    M->>M: Refresh dashboard grid, analog clock & layered overlays
```

## 4. Key Design Decisions

### Daylight Saving Time (DST) & Drift Prevention
- All internal timestamps are stored and compared in **UTC**.
- Local recurring rules (`TimerRepeat`, `StatusSchedule`, `Reminder`) construct `DateTimeKind.Unspecified` local targets and probe `TimeZoneInfo.IsInvalidTime` to step past spring-forward gaps without throwing `ArgumentException`.
- When a machine wakes after sleep, `AdvanceSchedule` anchors a still-open slot to its original scheduled start time, while fully elapsed slots are skipped without drift. Overdue status updates and break reminders coalesce to a single notification.

### Atomic Persistence with Backup Failover (`StateStore`)
- `StateStore.Save` validates all counts, IDs, schedules, and durations before serialization.
- Data is written to `<path>.tmp`, flushed to physical disk (`FileStream.Flush(true)`), and swapped into `<path>` via `File.Replace(temp, path, path + ".bak")`.
- On startup, if `settings.xml` is unreadable or missing, `StateStore.Load` transparently recovers `settings.xml.bak` and notifies the user while preserving the unreadable file for inspection.

### Per-Pixel Alpha Floating Overlays (`TimerPopup`)
- Uses `WS_EX_LAYERED` (`0x80000`) with Win32 `UpdateLayeredWindow` and 32-bit premultiplied ARGB DIB sections (`PixelFormat.Format32bppPArgb`) so rounded cards support adjustable background opacity (`30%-100%`) while keeping foreground text crisp and opaque.
- Supports `WS_EX_TRANSPARENT | WS_EX_NOACTIVATE` (`0x20 | 0x08000000`) click-through mode and per-display coordinate clamping across multi-monitor DPI setups.

### Native Windows Integrations
- **Toast Notifications (`WindowsNotice`):** Uses strongly typed CsWinRT `Windows.UI.Notifications.ToastNotificationManager` with custom protocol activation (`longtimer-desktop:activity`) and XML-escaped payloads. `ToastRegistration.EnsureRegistered` registers the `AppUserModelId` and protocol handler in `HKCU` on startup.
- **Synthesized Audio (`NotificationAudio`):** Generates 16 kHz PCM WAV streams in memory (`SoftChime`, `DoubleBeep`, `Alarm`) with smooth attack/decay envelopes, requiring zero external audio files.
- **Power & Single-Instance IPC:** Manages `SetThreadExecutionState` keep-awake / display-awake flags, `SystemEvents.PowerModeChanged` wake detection, and single-instance `Mutex` + `RegisterWindowMessage` window activation.
- **Opt-In Release Verification (`UpdateChecker` & `installer/LongTimer.iss`):** Update checks stay completely off until triggered manually or opted in (`CheckForUpdatesOnStartup`), validate repository metadata and `https://github.com/.../releases` URLs, and leave installation to the user via the self-contained Inno Setup 6 installer (`LongTimer-Setup-1.1.0.exe`).
- **Contrast-Checked Theme Engine (`UI\Theme.cs`):** Centralizes `Follow Windows` / `Light` / `Dark` modes and five accent palettes (`Teal`, `Blue`, `Violet`, `Rose`, `Slate`), applying live DWM title bar styling, native dark scrollbars/dropdowns, custom-painted tabs, and WCAG AA contrast-verified colors across every form, grid, chart, and floating overlay.
