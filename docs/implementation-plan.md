# RestLock — Implementation Plan

## Overview

Five features to implement on the existing RestLock WPF application (.NET 8, WPF + CommunityToolkit.Mvvm, SQLite). Architecture follows Clean Architecture: `Core → Services → Infrastructure → Storage → Models`, orchestrated by `MainViewModel` in the UI layer.

---

## Feature 1: Multiple Schedule Support

### Current state
`RestSchedule` has a single `WorkEndsAt`/`RestEndsAt` pair. `RestScheduler.IsInLockPeriod()` uses one schedule. The settings UI shows one time picker.

### Design
- **Two-tier approach**: Simple view shows **Weekday** (Mon–Fri) and **Weekend** (Sat–Sun) schedules. An **Advanced** button expands to reveal all 7 days with individual overrides.
- When no per-day override is set, the day follows its group default (Weekday or Weekend).
- `RestScheduler.CheckSchedule()` determines `DateTime.Now.DayOfWeek`, looks up the override first, then falls back to the group schedule.

### Changes by layer

| Layer | Changes |
|-------|---------|
| **Models** | `RestSchedule` → rename to `ScheduleSet`. Add `Dictionary<DayOfWeek, DailySchedule> Overrides`. `DailySchedule` record: `WorkEndsAt`, `RestEndsAt`, `IsOverride`. `AppSettings` gains `WeekdaySchedule` and `WeekendSchedule` properties. |
| **Storage** | Replace single `WorkEndsAt`/`RestEndsAt` columns with: `WeekdayWorkEnds`, `WeekdayRestEnds`, `WeekendWorkEnds`, `WeekendRestEnds` in `AppSettings` table. New table `ScheduleOverrides`: `Id`, `DayOfWeek` (int), `WorkEndsAt` (TEXT), `RestEndsAt` (TEXT). |
| **Core** | `RestScheduler.CheckSchedule()` → gets today's `DayOfWeek`, checks overrides dict, falls back to Weekday/Weekend group schedule. `IsInLockPeriod()` signature unchanged. |
| **UI** | `SettingsWindow` shows two collapsible groups: **Weekday Schedule** and **Weekend Schedule**, each with hour/minute/AMPM pickers. An **"Advanced: Per-Day Overrides"** toggle/collapsible panel reveals all 7 days with individual time pickers. Override values auto-fill from the group defaults initially. |

---

## Feature 2: Grace Period / Snooze (Configurable)

### Current state
Warning appears → user dismisses → warning is gone permanently until next phase. No snooze concept.

### Design
- Snooze delays the warning for a configurable duration (default 5 min, range 1–15 min).
- **Configurable max uses per session** (default 1, range 0–5, where 0 disables snooze entirely).
- Resets each lock session (on `UnlockTriggered`).

### Changes by layer

| Layer | Changes |
|-------|---------|
| **Models** | Add to `AppSettings`: `SnoozeDurationMinutes` (int, default 5), `MaxSnoozePerSession` (int, default 1), `EnableSnooze` (bool, default true). New internal `SnoozeState`: `UsesRemaining` (int), `SnoozeExpiresAt` (DateTime?). |
| **Core** | `RestScheduler` gains `_snoozeUntil` field. `CheckWarnings()` checks `DateTime.Now < _snoozeUntil` → skip. New method `SnoozeWarning()`: decrements uses, sets `_snoozeUntil`. Reset `UsesRemaining = MaxSnoozePerSession` on `UnlockTriggered`. |
| **Storage** | Add `SnoozeDurationMinutes`, `MaxSnoozePerSession`, `EnableSnooze` columns to `AppSettings`. |
| **UI** | `WarningWindow` gets a "Snooze" button (text includes duration e.g., "Snooze 5 min") alongside "Dismiss". `WarningViewModel` gets `CanSnooze` (bound to `UsesRemaining > 0`), `SnoozeCommand`, and `SnoozeCountLabel` ("2 snoozes remaining"). `MainViewModel.OnWarningTriggered` creates the `WarningViewModel` with current snooze state from the scheduler. `SettingsWindow` adds snooze config: enable toggle, duration slider (1–15 min), max uses spinner (0–5). |

---

## Feature 3: Rest Statistics & History

### Current state
No stats tracking. Only one `LockState` row. No historical data.

### Design
- Track every lock session, marking compliance, bypass attempts, shutdowns, snoozes.
- Daily aggregation for streak/compliance calculations.
- **Single-window web-style navigation**: one window, content area swaps between pages (Today, This Week, All Time, Streaks) via navigation buttons or a sidebar.
- Accessible from tray icon context menu.

### Changes by layer

| Layer | Changes |
|-------|---------|
| **Models** | `RestSession`: `Id`, `Date`, `LockStartedAt`, `LockEndedAt`, `DidComply`, `DidRestart`, `DidShutdown`, `SnoozeUsed`, `DurationMinutes`. `DailyAggregate`: `Id`, `Date` (unique), `TotalSessions`, `TotalLockMinutes`, `ComplianceCount`, `BypassCount`, `ShutdownCount`, `SnoozeCount`, `StreakDay` (int — consecutive compliant day counter). |
| **Storage** | New tables: `RestSessions`, `DailyAggregates`. New interface `IStatsRepository`, implementation `SqliteStatsRepository`. `DatabaseInitializer` creates both tables. Methods: `InsertSession`, `FinalizeSession(id, didComply)`, `MarkShutdown(id)`, `MarkBypass(id)`, `MarkSnoozed(id)`, `GetSessions(DateRange)`, `GetDailyAggregates(DateRange)`, `GetStreakCount()`, `GetAllTimeTotals()`. |
| **Core** | New interface `IStatsTracker`. Implementation `StatsTracker`: subscribes to lifecycle events. On `ActivateLock` → insert session row. On `DeactivateLock` → finalize session + upsert daily aggregate. On `RecordShutdown` → mark session. On restart-detected → mark bypass. On snooze → mark snoozed. |
| **UI** | New `StatisticsWindow` + `StatisticsViewModel`. Navigation model (not tabs): a button panel on the left or top with **Today**, **This Week**, **All Time**, **Streaks**. Clicking one swaps the content panel (like a single-page app). Content panels: **Today** — session count, compliance, snooze usage cards. **This Week** — day-by-day summary (7 cards or bar-like layout). **All Time** — totals + compliance percentage. **Streaks** — consecutive days with star/badge at milestones (3/5/7/14/30/60/90). Tray icon menu adds "Statistics" item. |
| **Data capture** | `MainViewModel.OnLockTriggered()` → `StatsTracker.StartSession()`. `OnUnlockTriggered()` → `StatsTracker.EndSession(didComply: true)`. `LockStateManager.RecordShutdown()` → `StatsTracker.MarkShutdown()`. `LockStateManager.DetermineStartupScenario()` when `RestartDetected` → `StatsTracker.MarkBypass()`. Snooze usage → `StatsTracker.MarkSnoozed()`. |

---

## Feature 4: Break Reminders (Pomodoro-style)

### Current state
No break system. During work hours the app does nothing except check for lock time.

### Design
- Micro-break overlay appears after a configurable interval during work hours.
- Subtle and non-intrusive: small window, bottom-right corner, semi-transparent.
- User can dismiss early. Auto-closes after the configured break duration.
- Pauses during lock period, resumes on unlock.

### Changes by layer

| Layer | Changes |
|-------|---------|
| **Models** | Add to `AppSettings`: `EnableBreakReminders` (bool, default false), `BreakIntervalMinutes` (int, default 45, range 15–120), `BreakDurationSeconds` (int, default 30, range 10–120). |
| **Core** | New `IBreakReminderService` interface. Implementation `BreakReminderService`: runs a timer only during work periods (pauses on `LockTriggered`, resumes on `UnlockTriggered`). Tracks elapsed time since last break. Fires `BreakDue` event. Resets timer after break completes/dismissed. |
| **UI** | New `BreakReminderWindow` — small (380×180), bottom-right corner, no taskbar entry, allows transparency. Dark semi-transparent background. Message: "Time to rest your eyes — look away for 30s" with a countdown. Dismiss button. Auto-closes after duration. `BreakReminderViewModel` with countdown/dispose logic. Settings window section: enable toggle, interval slider (15–120 min), duration slider (10–120 sec). |
| **Integration** | `MainViewModel` subscribes to `BreakReminderService.BreakDue` → dispatches overlay. `IScheduler` events drive pause/resume. `IBreakReminderService` registered as singleton in DI. |

---

## Feature 5: Sound/Audio Alerts

### Current state
All-visual notifications. No audio playback capability.

### Design
- Three `.wav` files in a `Sounds/` folder alongside the executable.
- Uses built-in `System.Media.SoundPlayer` — no new NuGet dependencies.
- Different sounds for each warning level.
- Configurable on/off in settings.

### Changes by layer

| Layer | Changes |
|-------|---------|
| **Models** | Add to `AppSettings`: `EnableSoundAlerts` (bool, default true). |
| **Services** | New `IAudioService` interface. Implementation `AudioService`: resolves `Sounds/` folder path relative to `Assembly.Location`. `SoundPlayer` plays each `.wav` asynchronously with `PlaySync()` in a background thread or `Play()` (non-blocking). Methods: `PlayWarningGentle()`, `PlayWarningInsistent()`, `PlayCountdownUrgent()`. |
| **Assets** | Three `.wav` files in `src/RestLock.UI/Sounds/`: `warning-gentle.wav`, `warning-insistent.wav`, `countdown-urgent.wav`. Set `CopyToOutputDirectory = PreserveNewest` in `.csproj`. |
| **UI** | `SettingsWindow` adds "Enable sound alerts" checkbox. |
| **Integration** | `MainViewModel.OnWarningTriggered(FirstWarning)` → `_audioService.PlayWarningGentle()`. `OnWarningTriggered(SecondWarning)` → `_audioService.PlayWarningInsistent()`. `OnWarningTriggered(FinalCountdown)` → `_audioService.PlayCountdownUrgent()`. Optional: unlock sound. |

---

## Recommended Implementation Order

| Order | Feature | Rationale |
|-------|---------|-----------|
| 1 | **Multiple Schedule Support** | Changes core scheduling — everything else depends on knowing when work/rest are active |
| 2 | **Sound/Audio Alerts** | Simplest feature, independent, quick win |
| 3 | **Grace Period / Snooze** | Builds on warning flow, adds session state |
| 4 | **Break Reminders** | Independent timer service, new overlay UI, can be built separately |
| 5 | **Rest Statistics & History** | Most cross-cutting, depends on understanding all lifecycle hooks, heaviest lift |

---

## Cross-Cutting Changes

| Concern | Action |
|---------|--------|
| **DI Registration** | All new services, repositories, and trackers registered in `ServiceCollectionExtensions.cs` |
| **Settings Schema Migration** | `AppSettings` table needs new columns. Add migration logic in `DatabaseInitializer` using `PRAGMA table_info` to detect missing columns, then `ALTER TABLE ADD COLUMN`. |
| **AppSettings Model** | Expand with all new properties. Maintain backward-compatible defaults so existing users don't lose data. |
| **NuGet Packages** | No new packages required. `System.Media.SoundPlayer` is part of `System.Windows.Extensions` (included in Windows-targeting .NET). |
| **RestLock.UI.csproj** | Add `.wav` files as `<Content Include="Sounds\*.*" CopyToOutputDirectory="PreserveNewest" />` |
| **Tray Icon Menu** | Add "Statistics" item. In DEBUG builds, keep the "Preview" submenu. |
