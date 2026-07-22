# Changelog

All notable changes to RestLock are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [1.1.1] — 2026-07-22

### Fixed

- 🐕 **Service auto-restart on kill** — the Windows Service now automatically restarts if killed via Task Manager. Configured via `sc.exe failure` recovery actions: 1st failure restarts after 10s, 2nd after 30s, subsequent after 60s. The only way to permanently stop the service is `sc.exe delete` or `sc.exe config start= disabled` (both require admin rights).
- ⚡ **Faster service polling** — reduced the service's poll interval from 5 seconds to 1 second. The previous 5-second window gave users enough time to kill the UI AND the service before the service could restart the UI. With 1-second polling, the UI is restarted almost instantly after being killed.
- 🪟 **App icon on all exes** — `RestLock.Watchdog.exe` and `RestLock.WatchdogService.exe` now show the RestLock app icon in Task Manager and Process Explorer, instead of the generic Windows exe icon.
- 🚫 **Quit button disabled during 10-min warning** — once the 10-minute warning fires, the "Quit RestLock" button in Settings is disabled. This prevents users from quitting to bypass the lock at the last minute.
- 🚫 **Pause disabled during 5-min warning** — once the 5-minute warning fires, the "Pause for 2 Hours" tray menu item is disabled and shows "(locked)". It's too late to pause once you're within 5 minutes of lock.

### Changed

- **Service recovery configuration** — the installer now configures Windows Service recovery actions (`sc.exe failure` + `sc.exe failureflag on`) so the service auto-restarts on any stop event (crash, kill, manual stop).
- **Scheduler exposes `CurrentWarningLevel`** — the `IScheduler` interface now has a `CurrentWarningLevel` property so the UI can check the current warning state and disable buttons accordingly.

---

## [1.1.0] — 2026-07-21

### Added

- 💧 **Water Reminders** — gentle, non-blocking reminders to drink water during your productive hours. Configurable interval (15–180 minutes). Auto-closes after 30 seconds. Available in Onboarding and Settings.
- 🚪 **Quit button in Settings** — a proper "Quit RestLock" button (red, bottom of Settings window) so you don't need Task Manager to exit. Visible in all builds (Debug + Release).
- 🆙 **Auto-update banner in Settings** — when a newer version is available, a blue banner appears at the top of the Settings window with a "Download" button. The update popup is now suppressed during lock screen and shown after unlock instead.
- 🪟 **Title bar icons** — the RestLock app icon now appears in the title bar of every window (Settings, Onboarding, Warnings, Break Reminder, Water Reminder, etc.). Previously the title bar icon was blank.
- 🐕 **Windows Service watchdog (Layer 3)** — a new `RestLockWatchdog` Windows Service that runs as SYSTEM, starts at boot before user logon, and restarts `RestLock.UI.exe` if it's killed. Cannot be disabled from Task Manager's Startup tab — only via `services.msc` (requires admin).
- 🔍 **v1.0.0 auto-migration** — the v1.1.0 installer automatically detects v1.0.0 (installed in `%LOCALAPPDATA%\RestLock`), uninstalls it, then installs v1.1.0 to `C:\Program Files\RestLock`. Settings, schedule, and lock session history are preserved.
- 💧 **Water Reminder preview** in the Debug Preview Dashboard — developers can preview the water reminder window without waiting for the interval.
- ⏱️ **Flexible time pickers** — schedule times now support any minute (00–59), not just 15/30/45. Applies to Weekday, Weekend, and all Per-Day Overrides.
- 📋 **In-app changelog** — a "What's New" tab in Settings showing the current version's changes (this list!).
- 📄 **MIT License** — the project is now formally MIT-licensed (see `LICENSE`).
- 🔒 **Privacy Policy** — added `PRIVACY.md` disclosing Sentry crash reporting and GitHub update check.
- 🧪 **Unit tests** — added `RestLock.Tests` project with xUnit + Moq, covering `LockStateManager` and `AppSettings` defaults.

### Changed

- **Install location** — moved from `%LOCALAPPDATA%\RestLock` (per-user) to `C:\Program Files\RestLock` (machine-wide). Required because the Windows Service needs to be in a system-wide location.
- **Installer privileges** — changed from `lowest` (no admin) to `admin`. Installing a Windows Service requires admin rights. A UAC prompt will appear during install.
- **Clean-exit flag path** — moved from `%LOCALAPPDATA%\RestLock\clean-exit.flag` to `C:\ProgramData\RestLock\clean-exit.flag`. This allows the SYSTEM service to read the flag written by the user-mode UI.
- **Auto-update behavior** — the update popup is now suppressed during lock screen (it would be invisible behind the lock anyway). After the screen unlocks, the popup shows if it was suppressed. A banner in Settings also shows the update info at all times.
- **Tray menu "Quit" item** — now DEBUG-only. In Release builds, use Settings → Quit RestLock to exit.
- **Time picker minutes** — expanded from `{00, 15, 30, 45}` to all 60 minutes (`00` through `59`).
- **`Microsoft.Data.Sqlite`** — upgraded from 8.0.7 to 10.0.10.
- **`Microsoft.Extensions.*`** — upgraded from 8.0.0 to 10.0.10.
- **`CommunityToolkit.Mvvm`** — upgraded from 8.2.2 to 8.4.2.
- **`Serilog.Extensions.Hosting`** — upgraded from 8.0.0 to 10.0.0.
- **`Serilog.Sinks.File`** — upgraded from 6.0.0 to 7.0.0.
- **Target framework** — upgraded from .NET 8 to .NET 10 across all projects.

### Fixed

- **Title bar icon blank** — all windows now show the app icon in the title bar. Fixed by adding `<Resource Include="Assets\app.ico" />` to the csproj and `Source="/Assets/app.ico"` to each `<ui:ImageIcon>`.
- **Auto-update popup during lock** — the popup no longer appears behind the lock screen where it would be invisible. It's now suppressed during lock and shown after unlock.
- **No exit path in Release** — the tray menu "Quit" was the only way to exit, and it was DEBUG-only. Added a "Quit RestLock" button to Settings visible in all builds.
- **`app.manifest` UAC** — changed from `requireAdministrator` to `asInvoker` (no more UAC prompt on every launch).
- **Missing `tests/` folder** — the solution referenced `RestLock.Tests.csproj` but the folder didn't exist. Added the test project with proper project references.
- **`LockerPro` name** — replaced all instances of "LockerPro" with "RestLock" across README, OnboardingWindow, and other files.
- **Weekly pause reset** — the counter only reset on Mondays. Now resets on ISO-week boundary OR after 7 days (catches cases where the app wasn't running on Monday).
- **Snooze tooltip freeze** — the tray tooltip no longer freezes during snooze. Shows "Snoozed (mm:ss left)" counting down.
- **Crash log unbounded growth** — added size-based rotation (1 MB max, 1 archive). Max 2 MB on disk.
- **`GetModuleHandle` non-canonical** — changed to `GetModuleHandle(null)` (canonical form for current module).

### Security

- 🔒 **Sentry crash reporting** — added anonymous crash reporting via Sentry 6.7.0. Sends exception type, stack trace, app version, OS version. Does NOT send IP, machine name, or personal data. Opt-out: set `SENTRY_DSN=disabled` environment variable.
- 🛡️ **SQLitePCLRaw vulnerability fix** — upgraded from 2.1.11 (vulnerable to GHSA-2m69-gcr7-jv3q) to 3.0.3 (patched). See [advisory](https://github.com/advisories/GHSA-2m69-gcr7-jv3q).
- 🐕 **3-layer watchdog protection** — added Windows Service (Layer 3) for boot-time protection that can't be disabled from Task Manager.

### Removed

- **5× `Class1.cs` placeholder files** — deleted from Models, Core, Storage, Services, Infrastructure.
- **Old `AutoUpdateService` static class** — replaced by injectable `UpdateNotificationService`.

---

## [1.0.0] — 2026-07-17

### Added

- 🛌 **Scheduled screen locking** — set Work End and Rest End times for weekdays and weekends independently.
- ⏰ **Warning system** — 10-minute, 5-minute, and 10-second countdown alerts before lock.
- 😴 **Snooze** — postpone lock by a configurable number of minutes (limit per session).
- ☕ **Break reminders** — optional Pomodoro-style breaks during work periods.
- 🔒 **Multi-monitor lock** — full-screen lock windows on every monitor.
- ⌨️ **Keyboard hook** — blocks Win key, Alt+Tab, Alt+F4, Ctrl+Esc, Ctrl+Shift+Esc during lock.
- 🐕 **User-mode watchdog** (Layer 2) — `RestLock.Watchdog.exe` restarts the UI if killed.
- 📊 **Session statistics** — track successful vs. failed rest sessions.
- 🔧 **Per-day overrides** — customize the schedule for any specific day of the week.
- 🔇 **Pause** — temporarily disable the schedule (2-hour pause, limited to 2 per week).
- 🆙 **Auto-update check** — checks GitHub for new releases on startup.
- 🪟 **Windows 11 Fluent Design** — Mica backdrops, modern UI via WPF-UI.
- 📁 **Clean layered architecture** — Models, Core, Storage, Services, Infrastructure, UI, Watchdog.

---

[1.1.1]: https://github.com/Hachiiki/RestLockPro/releases/tag/v1.1.1
[1.1.0]: https://github.com/Hachiiki/RestLockPro/releases/tag/v1.1.0
[1.0.0]: https://github.com/Hachiiki/RestLockPro/releases/tag/v1.0.0
