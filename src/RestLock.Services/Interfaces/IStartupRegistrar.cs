namespace RestLock.Services.Interfaces;

public interface IStartupRegistrar
{
    void EnableStartup();
    void DisableStartup();
    bool IsStartupEnabled();
}
