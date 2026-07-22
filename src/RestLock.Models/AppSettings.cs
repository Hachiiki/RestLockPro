namespace RestLock.Models;

public enum UsageMode
{
    Unspecified = 0,
    Work,
    Gaming
}

public class AppSettings
{
    public string ApplicationVersion { get; set; } = "1.1.1";
    public ScheduleSet Schedule { get; set; } = new ScheduleSet();
    public DailySchedule WeekdaySchedule { get; set; } = new DailySchedule(new TimeOnly(22, 0), new TimeOnly(7, 0));
    public DailySchedule WeekendSchedule { get; set; } = new DailySchedule(new TimeOnly(22, 0), new TimeOnly(7, 0));
    public bool EnableTrayIcon { get; set; } = false;
    public bool IsConfigured { get; set; } = false;
    public UsageMode UsageMode { get; set; } = UsageMode.Unspecified;

    // Snooze settings
    public bool EnableSnooze { get; set; } = true;
    public int SnoozeDurationMinutes { get; set; } = 5;
    public int MaxSnoozePerSession { get; set; } = 1;

    // Break settings
    public bool EnableBreaks { get; set; } = false;
    public int WorkIntervalMinutes { get; set; } = 50;
    public int BreakDurationMinutes { get; set; } = 10;

    // Water reminder settings (v1.1.0+)
    public bool EnableWaterReminders { get; set; } = false;
    public int WaterIntervalMinutes { get; set; } = 60;

    // Sound settings
    public bool EnableSoundAlerts { get; set; } = true;

    // Pause functionality
    public DateTime? PausedUntil { get; set; } = null;
    public int WeeklyPausesUsed { get; set; } = 0;
    public DateTime? LastPauseReset { get; set; } = null;
}
