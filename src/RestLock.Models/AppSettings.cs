namespace RestLock.Models;

public class AppSettings
{
    public string ApplicationVersion { get; set; } = "1.0.0";
    public RestSchedule Schedule { get; set; } = new RestSchedule();
    public bool EnableTrayIcon { get; set; } = false;
    public bool IsConfigured { get; set; } = false;
}
