using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RestLock.Core.Interfaces;
using RestLock.Infrastructure.DependencyInjection;
using RestLock.Infrastructure.Logging;
using RestLock.Storage;
using RestLock.UI.ViewModels;
using Sentry;
using System.IO;
using System.Windows;
using System.Threading;

namespace RestLock.UI;

public partial class App : Application
{
    private IHost? _host;
    private static Mutex? _mutex;

    protected override async void OnStartup(StartupEventArgs e)
    {
        // Initialize Sentry FIRST — before any other code can throw. This ensures
        // crashes during DI setup, DB migration, or watchdog startup are captured.
        // If Sentry isn't configured (no DSN), this is a safe no-op.
        RestLock.UI.Services.SentryInitializer.Initialize();

        // Global exception handlers — Sentry auto-captures these once initialized,
        // but we also write to the local crash.log as a fallback (in case Sentry
        // can't reach the network, or the user hasn't configured a DSN).
        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            AppendCrashLog("FATAL", ex?.Message, ex?.StackTrace);
            // SentrySdk.CaptureException is non-blocking — events are queued and sent
            // on a background thread. The process may exit before flushing, so we
            // call Flush to ensure delivery (blocks up to 2s).
            try { SentrySdk.Flush(TimeSpan.FromSeconds(2)); } catch { }
        };
        this.DispatcherUnhandledException += (s, args) =>
        {
            AppendCrashLog("UI ERROR", args.Exception.Message, args.Exception.StackTrace);
            try { SentrySdk.CaptureException(args.Exception); } catch { }
            args.Handled = true; // Prevent crash
        };

        const string appName = "RestLock_SingleInstance_Mutex";
        bool createdNew;
        _mutex = new Mutex(true, appName, out createdNew);

        if (!createdNew)
        {
            // Another instance is already running
            Application.Current.Shutdown();
            return;
        }

        string dbConnectionString = DatabaseInitializer.InitializeDatabase();

        _host = Host.CreateDefaultBuilder(e.Args)
            .UseRestLockLogging()
            .ConfigureServices((context, services) =>
            {
                services.AddRestLockServices(dbConnectionString);
                services.AddSingleton<MainViewModel>();
                services.AddTransient<SettingsViewModel>();
                services.AddTransient<OnboardingViewModel>();
                services.AddSingleton<RestLock.UI.Services.TrayIconManager>();
                services.AddSingleton<RestLock.UI.Services.WatchdogManager>();
                services.AddSingleton<RestLock.UI.Services.UpdateNotificationService>();
            })
            .Build();

        await _host.StartAsync();

        // Start the watchdog immediately — it should be running for the entire
        // lifetime of the main app, not just during lock screens. The watchdog
        // restarts the main app if it is forcefully killed (e.g. via Task Manager),
        // and the main app's WatchdogManager restarts the watchdog if it is killed.
        // This mutual protection makes it very hard for the user to bypass the rest
        // schedule by force-closing RestLock.
        var watchdogManager = _host.Services.GetRequiredService<RestLock.UI.Services.WatchdogManager>();
        watchdogManager.Start();

        // NOTE: Startup registration is now opt-in via the Onboarding screen,
        // and can be toggled later from Settings. Do NOT auto-enable here.

        var settingsRepo = _host.Services.GetRequiredService<ISettingsRepository>();
        var settings = settingsRepo.LoadSettings();

        // Initialize Tray Icon
        var trayIconManager = _host.Services.GetRequiredService<RestLock.UI.Services.TrayIconManager>();
        trayIconManager.Initialize();

        // Show the Windows-compatibility warning once if the user is running
        // on Windows 10 or below AND they haven't previously dismissed it.
        // RestLock is designed for Windows 11 (Mica backdrops, Fluent Design).
        // On Windows 10 the app still works but Mica may not render — we let
        // the user know with a non-blocking dialog they can dismiss forever.
        ShowCompatibilityWarningIfNeeded();

        if (!settings.IsConfigured)
        {
            var vm = _host.Services.GetRequiredService<OnboardingViewModel>();
            var window = new RestLock.UI.Views.OnboardingWindow(vm);
            vm.RequestClose = () => window.Close();
            window.Show();
        }
        else
        {
            var mainViewModel = _host.Services.GetRequiredService<MainViewModel>();
            mainViewModel.HandleStartup();

            var scheduler = _host.Services.GetRequiredService<IScheduler>();
            _ = scheduler.StartAsync();

            // Auto-update check (v1.1.0+): uses UpdateNotificationService instead of
            // the old static AutoUpdateService. The new service:
            //   1. Checks GitHub for the latest release (with retry on network failure)
            //   2. If newer, stores the version + URL (for the Settings banner)
            //   3. Shows the popup ONLY if the screen is not locked
            //   4. After unlock, MainViewModel calls ShowNotificationIfNotLocked()
            //      again so the user sees the popup they missed during lock.
            // 3s delay so we don't slow down startup or hammer GitHub during boot.
            // Uses CheckWithRetryAsync (not CheckAsync) so the check retries if
            // Wi-Fi hasn't connected yet at boot.
            var updateService = _host.Services.GetRequiredService<RestLock.UI.Services.UpdateNotificationService>();
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
                    await updateService.CheckWithRetryAsync().ConfigureAwait(false);
                }
                catch { }
            });
        }

        base.OnStartup(e);
    }

    /// <summary>
    /// Shows the Windows-compatibility warning dialog if the current OS is below
    /// Windows 11 AND the user hasn't previously dismissed it. Non-blocking —
    /// if anything goes wrong (e.g. OS detection fails), the warning is skipped
    /// so the user is never blocked from using the app.
    /// </summary>
    private static void ShowCompatibilityWarningIfNeeded()
    {
        try
        {
            var tier = RestLock.UI.Services.CompatibilityChecker.Detect();

            // Fully supported (Windows 11+) — no warning needed.
            if (tier == RestLock.UI.Services.CompatibilityChecker.CompatibilityTier.FullySupported)
                return;

            // User previously dismissed the warning — don't bother them again.
            if (RestLock.UI.Services.CompatibilityChecker.IsWarningDismissed())
                return;

            string osName = RestLock.UI.Services.CompatibilityChecker.GetOsFriendlyName();

            string title;
            string body;
            if (tier == RestLock.UI.Services.CompatibilityChecker.CompatibilityTier.PartiallySupported)
            {
                // Windows 10
                title = "Some visual features may be unavailable";
                body = "RestLock is designed for Windows 11 and uses the Mica backdrop and Fluent Design system. " +
                       "On Windows 10, the app will still work and your rest schedule will be enforced, but some " +
                       "visual effects (translucent window backgrounds, certain animations) may not render. " +
                       "You can continue using RestLock without any issues.";
            }
            else
            {
                // Below Windows 10 — unsupported
                title = "Unsupported Windows version";
                body = "RestLock requires Windows 10 or later. You appear to be running an older version of Windows. " +
                       "The app may still launch, but some features may not work correctly. " +
                       "We strongly recommend upgrading to Windows 11 for the best experience.";
            }

            var vm = new CompatibilityWarningViewModel(title, osName, body);
            var window = new RestLock.UI.Views.CompatibilityWarningWindow(vm)
            {
                // Non-modal — user can interact with the rest of the app while
                // the warning is visible. They can dismiss it with Continue or
                // the X button, and optionally check "Don't show again".
            };
            vm.RequestClose = () => window.Close();
            window.Show();
        }
        catch
        {
            // Never block the app from starting because of a compatibility-check failure.
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Crash log helpers
    //
    // Two-tier rotation policy to prevent the crash log from growing unbounded:
    //   • Each entry is appended to crash.log
    //   • If crash.log exceeds CrashLogMaxBytes (1 MB), it is renamed to
    //     crash.log.1 (deleting any previous crash.log.1 first), and a fresh
    //     crash.log is started. This keeps at most 2 MB of crash history on
    //     disk (1 MB live + 1 MB archive) — enough to diagnose most issues
    //     without filling the user's LocalAppData folder.
    // ─────────────────────────────────────────────────────────────────────────

    private const long CrashLogMaxBytes = 1 * 1024 * 1024; // 1 MB
    private static readonly string CrashLogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RestLock");
    private static readonly string CrashLogPath = Path.Combine(CrashLogDir, "crash.log");
    private static readonly string CrashLogArchivePath = Path.Combine(CrashLogDir, "crash.log.1");

    private static void AppendCrashLog(string level, string? message, string? stackTrace)
    {
        try
        {
            Directory.CreateDirectory(CrashLogDir);

            // Rotate before appending if the file is already over the size limit.
            // Best-effort: if rotation fails for any reason (file locked, disk
            // full), we still try to append to the existing file.
            try
            {
                if (File.Exists(CrashLogPath))
                {
                    var fi = new FileInfo(CrashLogPath);
                    if (fi.Length >= CrashLogMaxBytes)
                    {
                        // Delete the previous archive, then move the current log
                        // to the archive slot. Atomic on Windows via File.Move.
                        if (File.Exists(CrashLogArchivePath))
                            File.Delete(CrashLogArchivePath);
                        File.Move(CrashLogPath, CrashLogArchivePath);
                    }
                }
            }
            catch
            {
                // Rotation failure is non-fatal — continue to append below.
            }

            var entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {level}: {message}\n{stackTrace}\n\n";
            File.AppendAllText(CrashLogPath, entry);
        }
        catch
        {
            // Last-resort swallow: a crash inside the crash logger must NEVER
            // take the app down. The user will at worst see no log entry for
            // this particular crash.
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host != null)
        {
            // Stop the watchdog FIRST — it writes a clean-exit flag so the watchdog
            // doesn't restart us during shutdown, then kills the watchdog.
            var watchdogManager = _host.Services.GetRequiredService<RestLock.UI.Services.WatchdogManager>();
            watchdogManager.Stop();

            var scheduler = _host.Services.GetRequiredService<IScheduler>();
            scheduler.Stop();
            
            await _host.StopAsync();
            _host.Dispose();
        }

        _mutex?.ReleaseMutex();

        // Flush any pending Sentry events before the process exits.
        // Blocks up to 2 seconds — if Sentry can't deliver in that time,
        // events are lost (acceptable trade-off vs hanging on shutdown).
        try { SentrySdk.Flush(TimeSpan.FromSeconds(2)); } catch { }

        base.OnExit(e);
    }
}
