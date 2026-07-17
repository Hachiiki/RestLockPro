using RestLock.Models;

namespace RestLock.Core.Interfaces;

public interface ILockStateRepository
{
    LockState? LoadState();
    void SaveState(LockState state);
    void DeleteState();
}
