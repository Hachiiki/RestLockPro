using System;

namespace RestLock.Models;

public record DailySchedule
{
    public TimeOnly WorkEndsAt { get; set; }
    public TimeOnly RestEndsAt { get; set; }
    public bool IsOverride { get; set; }

    public DailySchedule()
    {
    }

    public DailySchedule(TimeOnly workEnds, TimeOnly restEnds, bool isOverride = false)
    {
        WorkEndsAt = workEnds;
        RestEndsAt = restEnds;
        IsOverride = isOverride;
    }
}
