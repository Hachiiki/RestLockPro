namespace RestLock.Services.Interfaces;

public interface IKeyboardInterceptor
{
    void StartBlocking();
    void StopBlocking();
}
