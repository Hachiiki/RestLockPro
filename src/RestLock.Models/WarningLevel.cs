namespace RestLock.Models;

public enum WarningLevel
{
    None,
    FirstWarning,  // 10 minutes before
    SecondWarning, // 5 minutes before
    FinalCountdown // 10 seconds before
}
