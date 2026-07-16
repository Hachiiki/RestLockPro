using Microsoft.Extensions.DependencyInjection;
using RestLock.Core.Interfaces;
using RestLock.Core.Scheduling;
using RestLock.Core.State;
using RestLock.Core.Time;
using RestLock.Services.Interfaces;
using RestLock.Services.Platform;
using RestLock.Storage;

namespace RestLock.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRestLockServices(this IServiceCollection services, string dbConnectionString)
    {
        // Core
        services.AddSingleton<ITimeProvider, SystemTimeProvider>();
        services.AddSingleton<ILockStateManager, LockStateManager>();
        services.AddSingleton<IScheduler, RestScheduler>();

        // Storage
        services.AddSingleton<ILockStateRepository>(new SqliteLockStateRepository(dbConnectionString));
        services.AddSingleton<ISettingsRepository>(new SqliteSettingsRepository(dbConnectionString));
        services.AddSingleton<ISessionRepository>(new SqliteSessionRepository(dbConnectionString));

        // Platform Services
        services.AddSingleton<IStartupRegistrar, RegistryStartupRegistrar>();
        services.AddSingleton<ISystemShutdownService, WindowsShutdownService>();
        services.AddSingleton<IMonitorDetector, Win32MonitorDetector>();
        services.AddSingleton<ITaskbarService, TaskbarService>();
        services.AddSingleton<IKeyboardInterceptor, LowLevelKeyboardHook>();
        services.AddSingleton<IAudioService, AudioService>();

        return services;
    }
}
