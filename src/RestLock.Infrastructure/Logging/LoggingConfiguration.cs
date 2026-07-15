using Microsoft.Extensions.Hosting;
using Serilog;
using System.IO;

namespace RestLock.Infrastructure.Logging;

public static class LoggingConfiguration
{
    public static IHostBuilder UseRestLockLogging(this IHostBuilder builder)
    {
        string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RestLock", "logs");
        if (!Directory.Exists(appDataPath))
        {
            Directory.CreateDirectory(appDataPath);
        }

        string logFilePath = Path.Combine(appDataPath, "restlock-.txt");

        return builder.UseSerilog((context, services, configuration) => configuration
            .MinimumLevel.Information()
            .WriteTo.File(logFilePath, rollingInterval: RollingInterval.Day)
        );
    }
}
