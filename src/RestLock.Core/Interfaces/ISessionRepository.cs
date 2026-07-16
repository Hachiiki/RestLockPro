using RestLock.Models;
using System.Collections.Generic;

namespace RestLock.Core.Interfaces;

public interface ISessionRepository
{
    void SaveSession(LockSession session);
    List<LockSession> GetAllSessions();
    LockSession? GetLastIncompleteSession();
    void UpdateSession(LockSession session);
}
