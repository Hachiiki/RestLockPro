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
    public event Action<TimeSpan?>? TimeRemainingUpdated;

    private WarningLevel _currentWarningLevel = WarningLevel.None;
    private bool _isCurrentlyLocked = false;

    private DateTime? _snoozeUntil;
    private DateTime? _nextBreakTime;
    private int _usesRemaining = -1;

    public int SnoozeUsesRemaining => _usesRemaining;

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

        // Handle weekly pause limit reset
        if (settings.LastPauseReset == null || _timeProvider.Now.DayOfWeek == DayOfWeek.Monday && _timeProvider.Now.Date > settings.LastPauseReset.Value.Date)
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
        if (_snoozeUntil.HasValue && _timeProvider.Now < _snoozeUntil.Value)
        {
            return; // Snoozed
        }

        // Calculate time remaining until lock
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
}
