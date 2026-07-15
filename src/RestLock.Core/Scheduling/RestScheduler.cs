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

    private WarningLevel _currentWarningLevel = WarningLevel.None;
    private bool _isCurrentlyLocked = false;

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

    public void SyncLockState(bool isLocked)
    {
        _isCurrentlyLocked = isLocked;
    }

    private void CheckSchedule()
    {
        var settings = _settingsRepository.LoadSettings();
        var schedule = settings.Schedule;
        var now = _timeProvider.TimeOfDay;

        bool isLockPeriod = IsInLockPeriod(now, schedule);

        if (isLockPeriod)
        {
            if (!_isCurrentlyLocked)
            {
                _isCurrentlyLocked = true;
                _currentWarningLevel = WarningLevel.None;
                LockTriggered?.Invoke();
            }
        }
        else
        {
            if (_isCurrentlyLocked)
            {
                _isCurrentlyLocked = false;
                UnlockTriggered?.Invoke();
            }
            else
            {
                CheckWarnings(now, schedule);
            }
        }
    }

    private bool IsInLockPeriod(TimeOnly now, RestSchedule schedule)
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

    private void CheckWarnings(TimeOnly now, RestSchedule schedule)
    {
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
