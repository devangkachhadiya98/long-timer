# Changelog

All notable changes to **Long Timer** are documented in this file.

## [1.1.0] - 2026-12-28

### Fixed & Improved
- **Theme Engine Overhaul:** Introduced a centralized, contrast-checked theme system with **Follow Windows**, **Light**, and **Dark** modes (`AppThemeMode`, defaulting to `System` so existing `settings.xml` files match Windows automatically) alongside five accent palettes (**Teal**, **Blue**, **Violet**, **Rose**, **Slate**) with live swatch previews.
- **Live Propagation Across Every Surface:** Applying a theme or accent now updates all tabs, `DataGridView` tables, `ListView` headers, stopwatch lap highlights, `ComboBox` controls, `ThemedTabControl` headers, tracker charts, dialogs (`New timer`, `Edit timer`, `Popup picker`, `Trackers`), and open floating overlays immediately without restarting.
- **Fixed DataGridView Column Header Highlight Bug:** Explicitly matched `ColumnHeadersDefaultCellStyle.SelectionBackColor` and `SelectionForeColor` to the header style, eliminating the unreadable bright-blue OS highlight (`#0078D7`) behind muted header text.
- **Button, Scrollbar & Contrast Polish:** Added visible borders and clear disabled states to secondary buttons, tuned `BrightAccent` for distinct hero/sidebar identity per accent, enabled native dark scrollbars and dark combo arrows on Windows 10/11, and verified DWM title bar dark/accent attributes.
- **Expanded Verification & Documentation:** Added 10-combination (`Light`/`Dark` x 5 accents) WCAG AA contrast and live propagation assertions (307 total headless UI checks, 39 xUnit tests), refreshed all screenshots, and rewrote `README.md` for clearer product presentation.
- **Upgrade Hygiene:** Installer now removes legacy `.pdb` files (`LongTimer.pdb`, `LongTimer.Core.pdb`) when upgrading in place from `1.0.0`.

## [1.0.0] - 2026-11-30

### Highlights
- **Cross-Platform Core & Native Windows Client:** Modular `.NET 8` architecture separating `LongTimer.Core` (`net8.0`) from the Windows desktop UI (`LongTimer.App`, `net8.0-windows10.0.19041.0`) with strongly typed CsWinRT toast notifications.
- **Countdowns, Deadlines & Pause Modes:** Supports durations up to 1,000,000 days, fixed calendar deadlines, direct duration editing (`SetDuration`), and per-timer pause semantics (freeze remaining time vs. anchor finish clock).
- **DST-Safe Recurring Schedules:** Supports daily, weekday, weekend, and custom day-mask repeating timers (with fixed duration or fixed local finish clock + overnight rollover) alongside `Every N days`, `Weekly`, and `Monthly` status schedules.
- **Per-Pixel Alpha Floating Overlays:** Borderless always-on-top timer and stopwatch overlays (`Tiny`, `Medium`, `Large`) rendered via `UpdateLayeredWindow` with independent background opacity, click-through mode, and per-monitor layout restoration.
- **Stopwatch, Reminders & Custom Trackers:** High-precision stopwatch with named lap export, recurring reminders with snooze history, and schema-customizable record trackers with weekly and status bar charts.
- **Windows Installer & User-Controlled Updates:** Added a self-contained Inno Setup 6 Windows installer (`installer/LongTimer.iss` -> `LongTimer-Setup-1.0.0.exe`) with Desktop/Start Menu shortcuts, optional sign-in autostart, Apps & Features uninstaller, and an opt-in, read-only GitHub Releases update checker in **Settings -> Updates**.
- **Verification & Release Tooling:** 38 xUnit tests with Coverlet Cobertura coverage, DTD-prohibited XML loading, 141 automated headless UI checks (`--render`), dual-OS GitHub Actions CI/Release workflows, Linux Core test `Dockerfile`, and `Publish-Release.ps1`.
