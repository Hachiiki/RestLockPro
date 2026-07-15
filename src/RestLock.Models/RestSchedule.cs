namespace RestLock.Models;

public class RestSchedule
{
    // The time of day when work should end (e.g. 22:00 / 10:00 PM)
    public TimeOnly WorkEndsAt { get; set; }

    // The time of day when rest ends (e.g. 07:00 / 7:00 AM)
    public TimeOnly RestEndsAt { get; set; }

    public RestSchedule()
    {
        // Default schedule as requested
        WorkEndsAt = new TimeOnly(22, 0); // 10 PM
        RestEndsAt = new TimeOnly(7, 0);  // 7 AM
    }
}
