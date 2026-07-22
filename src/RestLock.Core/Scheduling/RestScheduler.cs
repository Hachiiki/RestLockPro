using RestLock.Core.Interfaces;
using RestLock.Models;

namespace RestLock.Core.Scheduling;

public class RestScheduler : IScheduler
{
    private readonly ITimeProvider _timeProvider;
    private readonly ISettingsRepository _settingsRepository;
    private PeriodicTimer? _timer;
    private CancellationTokenSource? _cts;

    public event Action<WarningLevel>? WarningTriggered;
    public event Action? LockTriggered;
    public event Action? UnlockTriggered;
    public event Action<int>? BreakTriggered;
    public event Action? WaterTriggered;
    public event Action<TimeSpan?>? TimeRemainingUpdated;

    private WarningLevel _currentWarningLevel = WarningLevel.None;
    private bool _isCurrentlyLocked = false;

    private DateTime? _snoozeUntil;
    private DateTime? _nextBreakTime;
    private DateTime? _nextWaterTime;
    private int _usesRemaining = -1;

    public int SnoozeUsesRemaining => _usesRemaining;

    /// <summary>
    /// The current warning level. v1.1.1+: Exposed publicly so the UI can
    /// disable the Quit button (when ≥ FirstWarning) and the Pause menu item
    /// (when ≥ SecondWarning).
    /// </summary>
    public WarningLevel CurrentWarningLevel => _currentWarningLevel;

    public RestScheduler(ITimeProvider timeProvider, ISettingsRepository settingsRepository)
    {
        _timeProvider = timeProvider;
        _settingsRepository = settingsRepository;
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

        try
        {
            while (await _timer.WaitForNextTickAsync(_cts.Token))
            {
                CheckSchedule();
            }
        }
        catch (OperationCanceledException)
        {
            // Graceful shutdown
        }
    }

    public void Stop()
    {
        _cts?.Cancel();
    }

    public void SnoozeWarning()
    {
        var settings = _settingsRepository.LoadSettings();
        if (_usesRemaining > 0 && settings.EnableSnooze)
        {
            _usesRemaining--;
            _snoozeUntil = _timeProvider.Now.AddMinutes(settings.SnoozeDurationMinutes);
            _currentWarningLevel = WarningLevel.None;
        }
    }

    public void SyncLockState(bool isLocked)
    {
        _isCurrentlyLocked = isLocked;
    }

    private void CheckSchedule()
    {
        var settings = _settingsRepository.LoadSettings();

        // Handle weekly pause limit reset.
        // We reset if (a) it's never been reset, (b) we've crossed an ISO-week
        // boundary (Monday) since the last reset, or (c) it's been more than 7
        // days since the last reset (catches cases where the app wasn't running
        // on Monday to do the reset on schedule).
        if (ShouldResetWeeklyPauses(_timeProvider.Now, settings.LastPauseReset))
        {
            settings.WeeklyPausesUsed = 0;
            settings.LastPauseReset = _timeProvider.Now;
            _settingsRepository.SaveSettings(settings);
        }

        // Handle active pause
        if (settings.PausedUntil.HasValue)
        {
            if (_timeProvider.Now < settings.PausedUntil.Value)
            {
                TimeRemainingUpdated?.Invoke(null); // null indicates paused
                return;
            }
            else
            {
                // Pause expired
                settings.PausedUntil = null;
                _settingsRepository.SaveSettings(settings);
            }
        }

        var now = _timeProvider.TimeOfDay;
        var dayOfWeek = _timeProvider.Now.DayOfWeek;

        DailySchedule activeSchedule;
        if (settings.Schedule.Overrides.TryGetValue(dayOfWeek, out var overrideSchedule) && overrideSchedule.IsOverride)
        {
            activeSchedule = overrideSchedule;
        }
        else
        {
            bool isWeekend = dayOfWeek == DayOfWeek.Saturday || dayOfWeek == DayOfWeek.Sunday;
            activeSchedule = isWeekend ? settings.WeekendSchedule : settings.WeekdaySchedule;
        }

        bool isLockPeriod = IsInLockPeriod(now, activeSchedule);

        if (isLockPeriod)
        {
            if (!_isCurrentlyLocked)
            {
                _isCurrentlyLocked = true;
                _currentWarningLevel = WarningLevel.None;
                _nextBreakTime = null;
                _nextWaterTime = null;
                LockTriggered?.Invoke();
            }
        }
        else
        {
            if (_isCurrentlyLocked)
            {
                _isCurrentlyLocked = false;
                _snoozeUntil = null;
                _nextBreakTime = null;
                _nextWaterTime = null;
                _usesRemaining = settings.MaxSnoozePerSession;
                UnlockTriggered?.Invoke();
            }
            else
            {
                if (_usesRemaining == -1)
                {
                    _usesRemaining = settings.MaxSnoozePerSession;
                }
                CheckWarnings(now, activeSchedule);
                CheckBreaks(settings);
                CheckWater(settings);
            }
        }
    }

    private void CheckBreaks(AppSettings settings)
    {
        if (!settings.EnableBreaks)
        {
            _nextBreakTime = null;
            return;
        }

        if (!_nextBreakTime.HasValue)
        {
            _nextBreakTime = _timeProvider.Now.AddMinutes(settings.WorkIntervalMinutes);
        }
        else if (_timeProvider.Now >= _nextBreakTime.Value)
        {
            BreakTriggered?.Invoke(settings.BreakDurationMinutes);
            _nextBreakTime = _timeProvider.Now.AddMinutes(settings.WorkIntervalMinutes + settings.BreakDurationMinutes);
        }
    }

    /// <summary>
    /// Fires <see cref="WaterTriggered"/> every <see cref="AppSettings.WaterIntervalMinutes"/>
    /// minutes during the active work period (not during lock or pause). The UI
    /// shows a non-blocking reminder window; this method just triggers it.
    /// </summary>
    private void CheckWater(AppSettings settings)
    {
        if (!settings.EnableWaterReminders)
        {
            _nextWaterTime = null;
            return;
        }

        if (!_nextWaterTime.HasValue)
        {
            _nextWaterTime = _timeProvider.Now.AddMinutes(settings.WaterIntervalMinutes);
        }
        else if (_timeProvider.Now >= _nextWaterTime.Value)
        {
            WaterTriggered?.Invoke();
            _nextWaterTime = _timeProvider.Now.AddMinutes(settings.WaterIntervalMinutes);
        }
    }

    private bool IsInLockPeriod(TimeOnly now, DailySchedule schedule)
    {
        if (schedule.WorkEndsAt <= schedule.RestEndsAt)
        {
            // Lock period does not span midnight (e.g. 10:00 to 12:00)
            return now >= schedule.WorkEndsAt && now < schedule.RestEndsAt;
        }
        else
        {
            // Lock period spans midnight (e.g. 22:00 to 07:00)
            return now >= schedule.WorkEndsAt || now < schedule.RestEndsAt;
        }
    }

    private void CheckWarnings(TimeOnly now, DailySchedule schedule)
    {
        // Calculate time remaining until lock — needed for both the snoozed and
        // non-snoozed branches so we can update the tray tooltip in either case.
        TimeSpan timeUntilLock;
        if (now <= schedule.WorkEndsAt)
        {
            timeUntilLock = schedule.WorkEndsAt - now;
        }
        else
        {
            // WorkEndsAt is tomorrow
            timeUntilLock = new TimeOnly(23, 59, 59, 999) - now + (schedule.WorkEndsAt - TimeOnly.MinValue);
        }

        // While snoozed, keep firing TimeRemainingUpdated with the snooze-end
        // time so the tray tooltip updates instead of freezing at the value
        // from just before snooze started. We use a negative TimeSpan as a
        // sentinel so the UI can distinguish "X time until lock" from
        // "snoozed until Y" if it ever wants to. For now, the UI just displays
        // the value formatted as hh:mm:ss which works for both cases.
        if (_snoozeUntil.HasValue && _timeProvider.Now < _snoozeUntil.Value)
        {
            var snoozeRemaining = _snoozeUntil.Value - _timeProvider.Now;
            // Negative sentinel: distinguishes snooze countdown from lock countdown.
            // MainViewModel.OnTimeRemainingUpdated currently formats only the absolute
            // value implicitly (TimeSpan formatting ignores sign), but if the UI ever
            // wants to differentiate, it can check `timeRemaining < TimeSpan.Zero`.
            TimeRemainingUpdated?.Invoke(-snoozeRemaining);
            return;
        }

        TimeRemainingUpdated?.Invoke(timeUntilLock);

        double minutesLeft = timeUntilLock.TotalMinutes;

        WarningLevel newLevel = WarningLevel.None;
        if (minutesLeft <= 10.0 && minutesLeft > 5.0)
            newLevel = WarningLevel.FirstWarning;
        else if (minutesLeft <= 5.0 && timeUntilLock.TotalSeconds > 10.0)
            newLevel = WarningLevel.SecondWarning;
        else if (timeUntilLock.TotalSeconds <= 10.0 && timeUntilLock.TotalSeconds > 0)
            newLevel = WarningLevel.FinalCountdown;

        if (newLevel != _currentWarningLevel && newLevel != WarningLevel.None)
        {
            _currentWarningLevel = newLevel;
            WarningTriggered?.Invoke(newLevel);
        }
        else if (newLevel == WarningLevel.None)
        {
            _currentWarningLevel = WarningLevel.None;
        }
    }

    /// <summary>
    /// Determines whether the weekly pause counter should be reset based on the
    /// current time and the last reset timestamp. Handles three cases:
    ///   1. Never reset before (null) → reset.
    ///   2. More than 7 days since last reset → reset (catches cases where the
    ///      app wasn't running on Monday to do the reset on schedule).
    ///   3. Crossed an ISO-week boundary (Monday) since the last reset → reset.
    /// </summary>
    private static bool ShouldResetWeeklyPauses(DateTime now, DateTime? lastReset)
    {
        if (lastReset == null)
            return true;

        var last = lastReset.Value.Date;

        // Hard fallback: > 7 days since last reset → definitely reset.
        if (now.Date > last.AddDays(7))
            return true;

        // ISO week boundary: find the most recent Monday at or before today, and
        // the most recent Monday at or before the last reset. If they differ,
        // we've crossed a week boundary → reset.
        var thisWeeksMonday = GetMostRecentMonday(now.Date);
        var lastResetWeeksMonday = GetMostRecentMonday(last);

        return thisWeeksMonday > lastResetWeeksMonday;
    }

    /// <summary>
    /// Returns the most recent Monday at or before the given date (date-only, no time).
    /// </summary>
    private static DateTime GetMostRecentMonday(DateTime date)
    {
        // DayOfWeek.Sunday == 0, DayOfWeek.Monday == 1, ..., DayOfWeek.Saturday == 6.
        // We want to roll back to the most recent Monday.
        int daysSinceMonday = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return date.AddDays(-daysSinceMonday).Date;
    }
}
