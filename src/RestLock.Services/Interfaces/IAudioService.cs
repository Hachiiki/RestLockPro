namespace RestLock.Services.Interfaces;

public interface IAudioService
{
    void PlayWarningGentle();
    void PlayWarningInsistent();
    void PlayCountdownUrgent();
}
