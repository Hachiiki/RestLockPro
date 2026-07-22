using RestLock.Models;

namespace RestLock.Core.Interfaces;

public interface IScheduler
{
    event Action<WarningLevel> WarningTriggered;
    event Action LockTriggered;
    event Action UnlockTriggered;
    event Action<int> BreakTriggered;
    event Action WaterTriggered;
    event Action<TimeSpan?> TimeRemainingUpdated;

    Task StartAsync(CancellationToken cancellationToken = default);
    void Stop();
    void SyncLockState(bool isLocked);

    int SnoozeUsesRemaining { get; }
    void SnoozeWarning();

    /// <summary>
    /// The current warning level (None, FirstWarning, SecondWarning, FinalCountdown).
    /// v1.1.1+: Used by the UI to disable the Quit button (when ≥ FirstWarning)
    /// and the Pause menu item (when ≥ SecondWarning).
    /// </summary>
    WarningLevel CurrentWarningLevel { get; }
}
