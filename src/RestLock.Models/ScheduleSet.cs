using System;
using System.Collections.Generic;

namespace RestLock.Models;

public class ScheduleSet
{
    public Dictionary<DayOfWeek, DailySchedule> Overrides { get; set; } = new();
}
