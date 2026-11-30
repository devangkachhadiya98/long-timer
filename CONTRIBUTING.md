# Inspection & Feedback Guidelines

This repository is published as an **All Rights Reserved (Source-Available Portfolio)** project. Please see [LICENSE](LICENSE) for permitted evaluation uses and restrictions.

## Building & Verifying Locally

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0.x`)
- Windows 10/11 (to build and run `LongTimer.App`, which targets `net8.0-windows10.0.19041.0`)
- Optional: Docker or Linux/macOS to run `LongTimer.Core` and `LongTimer.Core.Tests` cross-platform

### Running Locally
```powershell
# Restore, build, and run tests
dotnet test LongTimer.sln -c Release

# Launch the desktop app
dotnet run --project src/LongTimer.App/LongTimer.App.csproj
```

### Headless UI Verification
To run the full automated UI layout and interaction check without affecting your live user data:
```powershell
dotnet build src/LongTimer.App/LongTimer.App.csproj -c Release
src/LongTimer.App/bin/Release/net8.0-windows10.0.19041.0/LongTimer.exe --render ./artifacts/ui-check 1220
```

## Reporting Issues or Suggestions
Bug reports and feature suggestions are welcome via GitHub Issues using the repository templates.
