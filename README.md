# RestLock

A WPF desktop application for managing screen locking with scheduled rest reminders.

## Download

Latest release: **RestLock v1.0.0** → [Download](https://github.com/Hachiiki/RestLockPro/releases)

## Tech Stack

- **Framework:** .NET 10 (WPF)
- **Language:** C# 14 with nullable reference types
- **Database:** SQLite (via Microsoft.Data.Sqlite 10.x)
- **Logging:** Serilog
- **MVVM:** CommunityToolkit.Mvvm 8.4.2
- **UI:** WPF-UI 4.3.0 (Windows 11 Fluent Design)
- **Crash Reporting:** Sentry 6.7.0

## Legal

- **License:** MIT — see [LICENSE](LICENSE)
- **Privacy Policy:** see [PRIVACY.md](PRIVACY.md)

## Project Structure

```
src/
  RestLock.Models/           - Domain models
  RestLock.Core/             - Core logic and interfaces
  RestLock.Storage/          - SQLite data access
  RestLock.Services/         - Business services
  RestLock.Infrastructure/   - DI, hosting, logging
  RestLock.UI/               - WPF application
  RestLock.Watchdog/         - Anti-kill watchdog process
```

## Prerequisites

- **.NET 10 SDK** (version 10.0.100 or later)
  - Download from https://dotnet.microsoft.com/download/dotnet/10.0
  - Verify with `dotnet --list-sdks`
- **Windows 10** (build 10240+) or **Windows 11** (recommended for Mica backdrop support)
- The repo includes a `global.json` that pins the SDK to `10.0.x` with
  `rollForward: latestFeature`, so any 10.0.1xx or 10.0.2xx SDK will be accepted.

## Build

```
dotnet build RestLock.sln
```

## Publish (single-file, self-contained)

Debug:
```
dotnet publish src/RestLock.UI/RestLock.UI.csproj -c Debug -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\out\Debug
```

Release:
```
dotnet publish src/RestLock.UI/RestLock.UI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\out\RestLock
```

The publish step automatically builds and copies `RestLock.Watchdog.exe` to the
same output directory (see the `PublishWatchdogAlongsideMain` MSBuild target in
`RestLock.UI.csproj`). Both `RestLock.UI.exe` and `RestLock.Watchdog.exe` are
required for the mutual-watchdog protection to work.
