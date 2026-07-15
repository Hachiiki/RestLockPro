using RestLock.Models;

namespace RestLock.Core.Interfaces;

public interface ILockStateManager
{
    LockState GetCurrentState();
    void ActivateLock(DateTime unlockTime);
    void DeactivateLock();
    void RecordShutdown();
    LockScreenMessageType DetermineStartupScenario();
    bool ShouldLockOnStartup();
}
