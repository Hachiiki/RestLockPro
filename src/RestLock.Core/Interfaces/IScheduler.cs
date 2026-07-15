using RestLock.Models;

namespace RestLock.Core.Interfaces;

public interface IScheduler
{
    event Action<WarningLevel> WarningTriggered;
    event Action LockTriggered;
    event Action UnlockTriggered;

    Task StartAsync(CancellationToken cancellationToken = default);
    void Stop();
    void SyncLockState(bool isLocked);
}
