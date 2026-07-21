using System.Diagnostics;
using System.IO;

namespace RestLock.UI.Services;

/// <summary>
/// Manages the lifecycle of the <c>RestLock.Watchdog.exe</c> companion process.
/// </summary>
///
/// <remarks>
/// <para><b>Mutual watchdog pattern.</b> The main app and the watchdog protect each other:</para>
/// <list type="bullet">
///   <item>If the user kills the main app (e.g. via Task Manager), the watchdog detects the
///   exit and restarts the main app — unless a clean-exit flag is present, which means the
///   user explicitly quit via the tray menu.</item>
///   <item>If the user kills the watchdog, this manager's background monitor loop notices
///   within ~2 seconds and spawns a fresh watchdog.</item>
/// </list>
/// <para>
/// The watchdog is started at app startup (not just during lock screens) and runs for the
/// entire lifetime of the main app. It has no UI, no tray icon, and no console window —
/// the only way for a user to find it is via Task Manager. Combined with the low-level
/// keyboard hook during lock screens (which blocks Ctrl+Shift+Esc), this provides strong
/// protection against users trying to bypass the rest schedule by force-closing RestLock.
/// </para>
/// <para>
/// <b>Clean-exit signalling.</b> When the user explicitly quits RestLock from the tray
/// menu, <see cref="Stop"/> writes a <c>clean-exit.flag</c> file to
/// <c>%LOCALAPPDATA%\RestLock\</c> and kills the watchdog. If the watchdog ever detects
/// that the main app exited, it checks for this flag: if present, the exit was intentional
/// and the watchdog does <em>not</em> restart the main app. If absent, the main app was
/// forcefully killed and the watchdog restarts it.
/// </para>
/// </remarks>
public class WatchdogManager : IDisposable
{
    private const string WatchdogExeName = "RestLock.Watchdog.exe";

    /// <summary>
    /// Path of the flag file that signals to the watchdog that the main app exited
    /// intentionally. Must match the path used by <c>RestLock.Watchdog/Program.cs</c>
    /// AND <c>RestLock.WatchdogService/Worker.cs</c>.
    ///
    /// v1.1.0+: Changed from LocalApplicationData (per-user) to CommonApplicationData
    /// (machine-wide, C:\ProgramData\RestLock\) so the Windows Service (running as
    /// SYSTEM) can also read the flag. The installer creates this directory with
    /// Users-modify permissions so the UI (running as the user) can write to it.
    /// </summary>
    private static readonly string CleanExitFlagPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "RestLock", "clean-exit.flag");

    private Process? _watchdogProcess;
    private readonly CancellationTokenSource _cts = new();
    private Task? _monitorTask;

    private readonly string _mainExePath;
    private readonly string _watchdogExePath;
    private readonly object _spawnLock = new();

    public WatchdogManager()
    {
        // Resolve the main exe path. Environment.ProcessPath (.NET 6+) is preferred
        // because it does not throw on access denied — unlike Process.MainModule.
        _mainExePath = TryResolveMainExePath()
                       ?? Path.Combine(AppContext.BaseDirectory, "RestLock.UI.exe");

        var dir = Path.GetDirectoryName(_mainExePath) ?? AppContext.BaseDirectory;
        _watchdogExePath = Path.Combine(dir, WatchdogExeName);
    }

    private static string? TryResolveMainExePath()
    {
        try
        {
            // .NET 6+ — never throws, returns null only if path cannot be determined.
            return Environment.ProcessPath;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Clears any stale clean-exit flag, spawns the watchdog, and starts a background
    /// monitor loop that re-spawns the watchdog if a user kills it.
    /// </summary>
    public void Start()
    {
        TryDeleteCleanExitFlag();
        SpawnWatchdog();
        _monitorTask = Task.Run(MonitorLoop);
    }

    private void SpawnWatchdog()
    {
        lock (_spawnLock)
        {
            // Already running — nothing to do.
            if (_watchdogProcess != null && !_watchdogProcess.HasExited)
                return;

            try
            {
                if (!File.Exists(_watchdogExePath))
                {
                    // Watchdog exe is missing — nothing we can do. The monitor loop
                    // will keep retrying every 2s in case the file appears later.
                    return;
                }

                _watchdogProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = _watchdogExePath,
                    // Pass the main PID and the main exe path explicitly so the
                    // watchdog doesn't need to query MainModule (which throws on
                    // 32-bit/64-bit access mismatches).
                    Arguments = $"{Environment.ProcessId} \"{_mainExePath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
            catch
            {
                // Watchdog might be missing, access denied, etc. The monitor loop
                // will retry. Do not crash the main app over a missing watchdog.
            }
        }
    }

    private async Task MonitorLoop()
    {
        const int pollIntervalMs = 2000;

        while (!_cts.Token.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(pollIntervalMs, _cts.Token).ConfigureAwait(false);

                // If the watchdog has exited (user killed it, or it crashed), spawn
                // a fresh one. SpawnWatchdog is idempotent — it checks HasExited first.
                if (_watchdogProcess == null || _watchdogProcess.HasExited)
                {
                    SpawnWatchdog();
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                // Ignore transient errors and try again next iteration.
            }
        }
    }

    /// <summary>
    /// Signals a clean exit (so the watchdog does not restart us), kills the watchdog,
    /// and stops the monitor loop. Safe to call multiple times.
    /// </summary>
    public void Stop()
    {
        // 1. Write the clean-exit flag FIRST. The watchdog might be about to detect
        //    that we've exited; we need the flag on disk before that happens.
        TryWriteCleanExitFlag();

        // 2. Stop the monitor loop so it doesn't re-spawn the watchdog we're about to kill.
        _cts.Cancel();

        // 3. Kill the watchdog.
        try
        {
            lock (_spawnLock)
            {
                if (_watchdogProcess != null && !_watchdogProcess.HasExited)
                {
                    _watchdogProcess.Kill();
                }
                _watchdogProcess?.Dispose();
                _watchdogProcess = null;
            }
        }
        catch
        {
            // Best effort — the watchdog will see the clean-exit flag and exit on its own.
        }
    }

    public void Dispose()
    {
        Stop();
        _cts.Dispose();
    }

    private static void TryWriteCleanExitFlag()
    {
        try
        {
            var dir = Path.GetDirectoryName(CleanExitFlagPath);
            if (dir != null && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(CleanExitFlagPath, DateTime.Now.ToString("o"));
        }
        catch
        {
            // Best effort — if this fails, the watchdog will incorrectly restart the
            // main app. That's annoying but not catastrophic.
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
            // Best effort — a stale flag would suppress one restart, but Start() is
            // only called on a fresh launch, so the previous run already exited.
        }
    }
}
