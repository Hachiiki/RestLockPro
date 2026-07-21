using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.WindowsServices;

namespace RestLock.WatchdogService;

// ─────────────────────────────────────────────────────────────────────────────
// RestLock Watchdog Service
//
// A Windows Service (runs as SYSTEM, starts at boot) that monitors RestLock.UI.exe
// and restarts it if the process is killed or crashes. This provides boot-time
// protection that the user-mode RestLock.Watchdog.exe cannot:
//
//   • The service starts BEFORE any user logs on, so it's already running when
//     the user reaches the desktop.
//   • The service CANNOT be disabled from Task Manager's Startup tab (only
//     from services.msc, which requires admin rights).
//   • If the user kills RestLock.UI.exe via Task Manager, the service detects
//     the exit within ~5 seconds and relaunches it in the user's session.
//
// MUTUAL PROTECTION ARCHITECTURE (v1.1.0+):
//   Layer 1: HKCU\...\Run registry key — starts RestLock.UI.exe at logon
//            (can be disabled by user via Task Manager → Startup tab)
//   Layer 2: RestLock.Watchdog.exe (user-mode) — instant restart via
//            Process.WaitForExit() (can be killed within 2s)
//   Layer 3: RestLock.WatchdogService (this service, SYSTEM) — boot-time
//            protection, 5-second poll, requires admin to stop
//
// CLEAN-EXIT SIGNALLING:
//   When the user intentionally quits RestLock (via Settings → Quit RestLock),
//   the UI writes a clean-exit.flag file to %PROGRAMDATA%\RestLock\. The service
//   checks this flag before restarting — if present, the exit was intentional
//   and the service does NOT restart the UI.
//
//   The service deletes the flag on startup so it doesn't persist across
//   reboots (otherwise the service would never restart the UI after the user
//   quits once).
//
// INSTALLATION:
//   The service is installed by the Inno Setup installer via:
//     sc.exe create RestLockWatchdog binPath= "..." start= auto
//     sc.exe start RestLockWatchdog
//
//   On uninstall:
//     sc.exe stop RestLockWatchdog
//     sc.exe delete RestLockWatchdog
// ─────────────────────────────────────────────────────────────────────────────

internal static class Program
{
    private static void Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // Configure the host to run as a Windows Service. This replaces the default
        // ConsoleLifetime with WindowsServiceLifetime, which hooks into the Service
        // Control Manager (SCM) so the service responds to net start/stop.
        builder.Services.AddWindowsService(options =>
        {
            options.ServiceName = "RestLockWatchdog";
        });

        // Register the Worker as a hosted service (BackgroundService).
        builder.Services.AddHostedService<Worker>();

        var host = builder.Build();
        host.Run();
    }
}
