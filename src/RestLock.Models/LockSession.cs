namespace RestLock.Models;

public class LockSession
{
    public int Id { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool CompletedSuccessfully { get; set; }
}
