# LockerPro

A WPF desktop application for managing screen locking with scheduled rest reminders.

## Tech Stack

- **Framework:** .NET 8 (WPF)
- **Language:** C# with nullable reference types
- **Database:** SQLite
- **Logging:** Serilog
- **MVVM:** CommunityToolkit.Mvvm
- **Testing:** xUnit + Moq

## Project Structure

```
src/
  RestLock.Models/           - Domain models
  RestLock.Core/             - Core logic and interfaces
  RestLock.Storage/          - SQLite data access
  RestLock.Services/         - Business services
  RestLock.Infrastructure/   - DI, hosting, logging
  RestLock.UI/               - WPF application
tests/
  RestLock.Tests/            - Unit tests
```

## Build

```
dotnet build RestLock.sln
```

## Test

```
dotnet test RestLock.sln
```

---

## TODO: Upgrade to .NET 10

### Step 1 — Install .NET 10 SDK
- [ ] Download and install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0
- [ ] Verify installation with `dotnet --list-sdks`

### Step 2 — Add global.json
- [ ] Create a `global.json` at the repo root to pin the .NET 10 SDK version:
  ```json
  {
    "sdk": {
      "version": "10.0.100",
      "rollForward": "latestFeature"
    }
  }
  ```

### Step 3 — Update Target Frameworks
- [ ] `src/RestLock.Models/RestLock.Models.csproj` — change `net8.0` to `net10.0`
- [ ] `src/RestLock.Core/RestLock.Core.csproj` — change `net8.0` to `net10.0`
- [ ] `src/RestLock.Storage/RestLock.Storage.csproj` — change `net8.0` to `net10.0`
- [ ] `src/RestLock.Services/RestLock.Services.csproj` — change `net8.0-windows` to `net10.0-windows`
- [ ] `src/RestLock.Infrastructure/RestLock.Infrastructure.csproj` — change `net8.0-windows` to `net10.0-windows`
- [ ] `src/RestLock.UI/RestLock.UI.csproj` — change `net8.0-windows` to `net10.0-windows`
- [ ] `tests/RestLock.Tests/RestLock.Tests.csproj` — change `net8.0` to `net10.0`

### Step 4 — Update NuGet Packages
- [ ] `Microsoft.Data.Sqlite` 8.0.7 → latest 10.x
- [ ] `Microsoft.Extensions.DependencyInjection` 8.0.0 → latest 10.x
- [ ] `Microsoft.Extensions.Hosting` 8.0.0 → latest 10.x
- [ ] `Serilog.Extensions.Hosting` 8.0.0 → latest compatible
- [ ] `Serilog.Sinks.File` 6.0.0 → latest compatible
- [ ] `CommunityToolkit.Mvvm` 8.2.2 → latest compatible
- [ ] `xunit` 2.5.3 → latest
- [ ] `Moq` 4.20.70 → latest
- [ ] `coverlet.collector` 6.0.0 → latest

### Step 5 — Build and Fix
- [ ] Run `dotnet build RestLock.sln` and resolve any breaking changes
- [ ] Run `dotnet test RestLock.sln` and ensure all tests pass
- [ ] Review .NET 10 breaking changes: https://learn.microsoft.com/en-us/dotnet/core/compatibility/10.0

### Step 6 — Verify
- [ ] Confirm the app launches and locks the screen correctly
- [ ] Confirm SQLite data persistence still works
- [ ] Confirm logging (Serilog) writes to file as expected
