using RestLock.Services.Interfaces;
using System.Diagnostics;

namespace RestLock.Services.Platform;

public class WindowsShutdownService : ISystemShutdownService
{
    public void Shutdown()
    {
        Process.Start(new ProcessStartInfo("shutdown", "/s /t 0")
        {
            CreateNoWindow = true,
            UseShellExecute = false
        });
    }
}
