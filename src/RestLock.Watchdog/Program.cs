using System.Diagnostics;
using System.IO;

namespace RestLock.Watchdog;

// ─────────────────────────────────────────────────────────────────────────────
// RestLock Watchdog
//
// A tiny companion process that protects the main RestLock.UI.exe from being
// forcefully closed by the user (e.g. via Task Manager).
//
// MUTUAL WATCHDOG PATTERN
//   The main app and this watchdog protect each other:
//     • If the user kills the main app, this watchdog detects the exit and
//       restarts it — unless a clean-exit flag is present.
//     • If the user kills this watchdog, the main app's WatchdogManager notices
//       within ~2 seconds and spawns a fresh watchdog.
//
// CLEAN-EXIT SIGNALLING
//   When the user explicitly quits RestLock from the tray menu, the main app
//   writes a `clean-exit.flag` file to %LOCALAPPDATA%\RestLock\ and then kills
//   this watchdog. If this watchdog ever detects that the main app exited, it
//   checks for that flag:
//     • If present  → the exit was intentional → do NOT restart, just exit.
//     • If absent   → the exit was a force-close → restart the main app.
//
// ARGUMENTS
//   args[0] (required): PID of the main RestLock.UI.exe process to watch.
//   args[1] (optional): Absolute path to the main RestLock.UI.exe. Preferred
//                       over querying Process.MainModule, which throws
//                       Win32Exception on 32-bit/64-bit access mismatches.
// ─────────────────────────────────────────────────────────────────────────────

internal static class Program
{
    private const string MainExeName = "RestLock.UI.exe";

    /// <summary>
    /// Path of the flag file that signals an intentional exit. Must match the path
    /// used by <c>RestLock.UI/Services/WatchdogManager.cs</c> AND
    /// <c>RestLock.WatchdogService/Worker.cs</c>.
    ///
    /// v1.1.0+: Changed from LocalApplicationData to CommonApplicationData
    /// (C:\ProgramData\RestLock\) so the Windows Service can also read it.
    /// </summary>
    private static readonly string CleanExitFlagPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "RestLock", "clean-exit.flag");

    private static int Main(string[] args)
    {
        if (args.Length < 1)
            return 0;

        if (!int.TryParse(args[0], out int mainPid))
            return 1;

        // Optional second argument: explicit absolute path to the main exe.
        // Far more reliable than querying Process.MainModule.
        string? mainPath = args.Length >= 2 ? args[1] : null;

        try
        {
            // Try to attach to the main process. This throws ArgumentException
            // if the process is already gone — we handle that below.
            using var mainProcess = Process.GetProcessById(mainPid);

            // Resolve the main exe path. Prefer the explicit argument, fall back
            // to MainModule (with try/catch — it throws on access denied), and
            // finally to a path guess based on the watchdog's own directory.
            mainPath ??= TryGetMainModuleFileName(mainProcess);
            mainPath ??= GuessMainExePath();

            // Wait for the main UI process to exit. This blocks indefinitely
            // until the main app is closed (cleanly or forcefully).
            mainProcess.WaitForExit();

            // If the main app exited cleanly (user chose Quit from tray), it will
            // have written the clean-exit flag. Don't restart in that case.
            if (WasCleanExit())
            {
                ClearCleanExitFlag();
                return 0;
            }

            // Main process was forcefully closed (e.g. via Task Manager).
            // Restart it immediately.
            if (!string.IsNullOrEmpty(mainPath))
            {
                TryStartProcess(mainPath);
            }
        }
        catch (ArgumentException)
        {
            // Process.GetProcessById throws ArgumentException if the process
            // is already gone. Try to restart it from the provided path,
            // unless the clean-exit flag is present.
            if (!WasCleanExit() && !string.IsNullOrEmpty(mainPath))
            {
                TryStartProcess(mainPath);
            }
            else if (WasCleanExit())
            {
                ClearCleanExitFlag();
            }
        }
        catch (Exception)
        {
            // Never crash the watchdog — fail silently.
        }

        return 0;
    }

    /// <summary>
    /// Wraps <see cref="Process.MainModule"/> access in a try/catch.
    /// <see cref="Process.MainModule"/> throws <see cref="System.ComponentModel.Win32Exception"/>
    /// on 32-bit/64-bit access mismatches, and <see cref="InvalidOperationException"/>
    /// if the process has already exited. Both are recoverable — fall back to
    /// other strategies.
    /// </summary>
    private static string? TryGetMainModuleFileName(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Last-resort fallback: assume the main exe lives in the same directory
    /// as the watchdog exe (which is true for the standard install layout).
    /// </summary>
    private static string? GuessMainExePath()
    {
        var dir = AppContext.BaseDirectory;
        var path = Path.Combine(dir, MainExeName);
        return File.Exists(path) ? path : null;
    }

    private static void TryStartProcess(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch
        {
            // Best effort — if the path is invalid or the exe is missing,
            // there's nothing more we can do.
        }
    }

    private static bool WasCleanExit()
    {
        try
        {
            return File.Exists(CleanExitFlagPath);
        }
        catch
        {
            return false;
        }
    }

    private static void ClearCleanExitFlag()
    {
        try
        {
            if (File.Exists(CleanExitFlagPath))
                File.Delete(CleanExitFlagPath);
        }
        catch
        {
            // Best effort — a stale flag would cause the next watchdog to think
            // a clean exit happened, but the next launch clears it on startup.
        }
    }
}
