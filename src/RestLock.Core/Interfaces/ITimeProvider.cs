namespace RestLock.Core.Interfaces;

public interface ITimeProvider
{
    DateTime Now { get; }
    TimeOnly TimeOfDay { get; }
}
