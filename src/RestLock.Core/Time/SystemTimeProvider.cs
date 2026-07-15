using RestLock.Core.Interfaces;

namespace RestLock.Core.Time;

public class SystemTimeProvider : ITimeProvider
{
    public DateTime Now => DateTime.Now;
    public TimeOnly TimeOfDay => TimeOnly.FromDateTime(DateTime.Now);
}
