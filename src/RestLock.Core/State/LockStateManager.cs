using RestLock.Core.Interfaces;
using RestLock.Models;

namespace RestLock.Core.State;

public class LockStateManager : ILockStateManager
{
    private readonly ILockStateRepository _repository;
    private readonly ITimeProvider _timeProvider;
    private readonly ISessionRepository _sessionRepository;

    public LockStateManager(ILockStateRepository repository, ITimeProvider timeProvider, ISessionRepository sessionRepository)
    {
        _repository = repository;
        _timeProvider = timeProvider;
        _sessionRepository = sessionRepository;
    }

    public LockState GetCurrentState()
    {
        return _repository.LoadState() ?? new LockState { IsLocked = false };
    }

    public void ActivateLock(DateTime unlockTime)
    {
        var state = new LockState
        {
            IsLocked = true,
            LockStarted = _timeProvider.Now,
            UnlockTime = unlockTime,
            LastShutdown = null,
            RestartDetected = false
        };
        _repository.SaveState(state);

        _sessionRepository.SaveSession(new LockSession
        {
            StartTime = _timeProvider.Now,
            EndTime = unlockTime, // Expected end time initially
            CompletedSuccessfully = false
        });
    }

    public void DeactivateLock()
    {
        var state = GetCurrentState();
        var session = _sessionRepository.GetLastIncompleteSession();
        if (session != null)
        {
            session.EndTime = _timeProvider.Now;
            session.CompletedSuccessfully = !state.RestartDetected;
            _sessionRepository.UpdateSession(session);
        }

        _repository.DeleteState();
    }

    public void RecordShutdown()
    {
        var state = GetCurrentState();
        if (state.IsLocked)
        {
            state.LastShutdown = _timeProvider.Now;
            _repository.SaveState(state);
        }
    }

    public bool ShouldLockOnStartup()
    {
        var state = GetCurrentState();
        if (!state.IsLocked)
            return false;

        if (!state.UnlockTime.HasValue)
            return false;

        if (_timeProvider.Now >= state.UnlockTime.Value)
        {
            DeactivateLock();
            return false;
        }

        return true;
    }

    public LockScreenMessageType DetermineStartupScenario()
    {
        var state = GetCurrentState();
        if (!state.IsLocked)
            return LockScreenMessageType.Normal;

        if (state.LastShutdown.HasValue)
        {
            return LockScreenMessageType.ShutdownAndReturn;
        }

        // If it was locked, we didn't record a shutdown, and the lock hasn't expired yet,
        // it means the system restarted or crashed.
        state.RestartDetected = true;
        _repository.SaveState(state);
        return LockScreenMessageType.RestartDetected;
    }
}
