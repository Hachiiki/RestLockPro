using Microsoft.Extensions.Hosting;
using System.Diagnostics;
using System.IO;

namespace RestLock.WatchdogService;

/// <summary>
/// The background worker for the RestLock Watchdog Windows Service.
///
/// Polls every 5 seconds for the RestLock.UI.exe process in the active user
/// session. If the process is not found AND no clean-exit flag is present,
/// the service launches RestLock.UI.exe in the user's session via
/// <see cref="SessionUtilities.LaunchProcessInActiveSession"/>.
/// </summary>
public class Worker : BackgroundService
{
    /// <summary>
    /// Path of the clean-exit flag file. Written by WatchdogManager.Stop()
    /// (in RestLock.UI) when the user intentionally quits RestLock. The
    /// service checks this flag before restarting — if present, the exit
    /// was intentional and the service does NOT restart the UI.
    ///
    /// Uses CommonApplicationData (C:\ProgramData) so both SYSTEM (the service)
    /// and the user (RestLock.UI) can read/write the file. The installer
    /// creates this directory with Users-modify permissions.
    /// </summary>
    private static readonly string CleanExitFlagPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "RestLock", "clean-exit.flag");

    /// <summary>
    /// Path to RestLock.UI.exe — expected to be in the same directory as
    /// this service executable (the installer copies both to the same folder).
    /// </summary>
    private static readonly string UiExePath = Path.Combine(
        AppContext.BaseDirectory, "RestLock.UI.exe");

    /// <summary>
    /// Poll interval — how often the service checks if RestLock.UI.exe is running.
    ///
    /// v1.1.1: Reduced from 5 seconds to 1 second. The 5-second gap was too long —
    /// a user could kill the UI, then kill the watchdog, then kill the service within
    /// the 5-second window before the service noticed the UI was missing. With a
    /// 1-second poll, the service detects a missing UI and relaunches it within
    /// ~1 second, giving the user almost no time to also stop the service.
    ///
    /// Trade-off: higher CPU usage from Process.GetProcessesByName every second.
    /// This is negligible (sub-millisecond) — the call is fast and the service
    /// does nothing else.
    /// </summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Delete any stale clean-exit flag on service startup. This ensures
        // the service will start the UI after a reboot, even if the user
        // quit the app in the previous session. Without this, the flag would
        // persist across reboots and the service would never restart the UI.
        TryDeleteCleanExitFlag();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Check if there's an active console session (a user logged in
                // at the physical screen). Returns 0xFFFFFFFF if no session.
                var sessionId = SessionUtilities.GetActiveConsoleSessionId();
                if (sessionId != 0xFFFFFFFF)
                {
                    // Active session exists — check if RestLock.UI.exe is running.
                    var uiProcess = Process.GetProcessesByName("RestLock.UI").FirstOrDefault();

                    if (uiProcess == null)
                    {
                        // UI is not running. Check if the user intentionally quit.
                        if (!File.Exists(CleanExitFlagPath))
                        {
                            // No clean-exit flag — the UI was killed or crashed.
                            // Restart it in the user's session.
                            SessionUtilities.LaunchProcessInActiveSession(UiExePath);
                        }
                        // If the flag exists, the user quit intentionally — don't restart.
                    }
                    // If UI is running, nothing to do — wait for the next poll.
                }
                // If no active session (no user logged in), wait and try again.
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                // Never crash the service — swallow all exceptions and continue polling.
                // A service crash would leave the user unprotected until Windows
                // restarts the service (which may take minutes).
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private static void TryDeleteCleanExitFlag()
    {
        try
        {
            if (File.Exists(CleanExitFlagPath))
                File.Delete(CleanExitFlagPath);
        }
        catch
        {
            // Best effort — if we can't delete the flag, the service just won't
            // restart the UI this session. Not critical.
        }
    }
}
