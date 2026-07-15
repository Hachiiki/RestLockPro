namespace RestLock.Models;

public class LockState
{
    public bool IsLocked { get; set; }
    public DateTime? LockStarted { get; set; }
    public DateTime? UnlockTime { get; set; }
    public DateTime? LastShutdown { get; set; }
    public bool RestartDetected { get; set; }
}
