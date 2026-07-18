using RestLock.Core.Interfaces;
using RestLock.Models;
using RestLock.Services.Interfaces;
using RestLock.UI.Views;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;

namespace RestLock.UI.ViewModels;

public class MainViewModel
{
    private readonly IScheduler _scheduler;
    private readonly ILockStateManager _lockStateManager;
    private readonly IAudioService _audioService;
    private readonly ISettingsRepository _settingsRepo;

    // Constructor-injected singletons — replaces the previous service-locator
    // pattern (_serviceProvider.GetRequiredService<>() inside method bodies).
    // Constructor injection is the idiomatic DI pattern: faster, testable, and
    // surfaces dependencies explicitly instead of hiding them inside methods.
    private readonly ITimeProvider _timeProvider;
    private readonly IMonitorDetector _monitorDetector;
    private readonly IKeyboardInterceptor _keyboardInterceptor;
    private readonly ITaskbarService _taskbarService;
    private readonly ISystemShutdownService _shutdownService;

    // Cached at construction time. OnTimeRemainingUpdated fires every second,
    // so resolving this from DI on each call was wasteful.
    private readonly RestLock.UI.Services.TrayIconManager _trayIconManager;

    public MainViewModel(
        IScheduler scheduler,
        ILockStateManager lockStateManager,
        IAudioService audioService,
        ISettingsRepository settingsRepo,
        RestLock.UI.Services.TrayIconManager trayIconManager,
        ITimeProvider timeProvider,
        IMonitorDetector monitorDetector,
        IKeyboardInterceptor keyboardInterceptor,
        ITaskbarService taskbarService,
        ISystemShutdownService shutdownService)
    {
        _scheduler = scheduler;
        _lockStateManager = lockStateManager;
        _audioService = audioService;
        _settingsRepo = settingsRepo;
        _trayIconManager = trayIconManager;
        _timeProvider = timeProvider;
        _monitorDetector = monitorDetector;
        _keyboardInterceptor = keyboardInterceptor;
        _taskbarService = taskbarService;
        _shutdownService = shutdownService;

        _scheduler.WarningTriggered += OnWarningTriggered;
        _scheduler.LockTriggered += OnLockTriggered;
        _scheduler.UnlockTriggered += OnUnlockTriggered;
        _scheduler.BreakTriggered += OnBreakTriggered;
        _scheduler.TimeRemainingUpdated += OnTimeRemainingUpdated;
    }

    private void OnTimeRemainingUpdated(TimeSpan? timeRemaining)
    {
        if (timeRemaining == null)
        {
            // Scheduler is in an active pause (the "Pause for 2 Hours" tray option).
            _trayIconManager.UpdateTooltip("RestLock - Paused");
        }
        else if (timeRemaining.Value < TimeSpan.Zero)
        {
            // Negative sentinel from RestScheduler.CheckWarnings: the scheduler is
            // snoozed, and the absolute value is the time until snooze ends.
            var snoozeRemaining = -timeRemaining.Value;
            _trayIconManager.UpdateTooltip($"RestLock - Snoozed ({snoozeRemaining:mm\\:ss} left)");
        }
        else
        {
            _trayIconManager.UpdateTooltip($"RestLock - Locking in {timeRemaining.Value:hh\\:mm\\:ss}");
        }
    }

    private void OnBreakTriggered(int breakDurationMinutes)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            CloseWindowsOfType<BreakReminderWindow>();

            var vm = new BreakReminderViewModel(breakDurationMinutes);
            var window = new BreakReminderWindow();
            window.DataContext = vm;
            vm.RequestClose = () => window.Close();
            window.Show();
            vm.Start();
        });
    }

    private void OnWarningTriggered(WarningLevel level)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            // Close any existing warning windows first
            CloseWindowsOfType<WarningWindow>();

            // Load settings ONCE per warning event — previously this was loaded
            // again inside ShowWarning, causing a redundant SQLite round-trip per
            // warning level transition.
            var settings = _settingsRepo.LoadSettings();

            if (level == WarningLevel.FirstWarning)
            {
                if (settings.EnableSoundAlerts) _audioService.PlayWarningGentle();
                ShowWarning("You have 10 minutes left.", "Please finish what you're doing.", settings);
            }
            else if (level == WarningLevel.SecondWarning)
            {
                if (settings.EnableSoundAlerts) _audioService.PlayWarningInsistent();
                ShowWarning("5 minutes left.", "Start wrapping things up.", settings);
            }
            else if (level == WarningLevel.FinalCountdown)
            {
                if (settings.EnableSoundAlerts) _audioService.PlayCountdownUrgent();
                ShowCountdown();
            }
        });
    }

    private void OnLockTriggered()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            CloseWindowsOfType<WarningWindow>();
            CloseWindowsOfType<CountdownWindow>();

            var settings = _settingsRepo.LoadSettings();

            // Determine unlock date/time
            DateTime now = _timeProvider.Now;
            var dayOfWeek = now.DayOfWeek;
            DailySchedule activeSchedule;
            if (settings.Schedule.Overrides.TryGetValue(dayOfWeek, out var overrideSchedule) && overrideSchedule.IsOverride)
            {
                activeSchedule = overrideSchedule;
            }
            else
            {
                bool isWeekend = dayOfWeek == DayOfWeek.Saturday || dayOfWeek == DayOfWeek.Sunday;
                activeSchedule = isWeekend ? settings.WeekendSchedule : settings.WeekdaySchedule;
            }

            DateTime unlockTime = now.Date.Add(activeSchedule.RestEndsAt.ToTimeSpan());
            if (unlockTime <= now) unlockTime = unlockTime.AddDays(1);

            _lockStateManager.ActivateLock(unlockTime);
            ShowLockScreens(LockScreenMessageType.Normal);
        });
    }

    private void OnUnlockTriggered()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            _lockStateManager.DeactivateLock();
            CloseWindowsOfType<LockScreenWindow>();
            ShowUnlockMessage();
        });
    }

    public void HandleStartup()
    {
        if (_lockStateManager.ShouldLockOnStartup())
        {
            var scenario = _lockStateManager.DetermineStartupScenario();
            ShowLockScreens(scenario);
            _scheduler.SyncLockState(true);
        }
    }

    private void ShowWarning(string message, string subMessage, AppSettings settings)
    {
        var vm = new WarningViewModel(
            message,
            subMessage,
            settings.EnableSnooze ? _scheduler.SnoozeUsesRemaining : 0,
            settings.SnoozeDurationMinutes,
            () => _scheduler.SnoozeWarning());

        var window = new WarningWindow();
        window.DataContext = vm;
        vm.RequestClose = () => window.Close();
        window.Show();
    }

    private void ShowCountdown()
    {
        var vm = new CountdownViewModel();
        var window = new CountdownWindow();
        window.DataContext = vm;
        vm.CountdownFinished = () =>
        {
            window.Close();
            // The scheduler will trigger the actual lock when time runs out
        };
        window.Show();
        vm.Start();
    }

    private void ShowLockScreens(LockScreenMessageType messageType)
    {
        // NOTE: The watchdog is now started at app startup by WatchdogManager and runs
        // for the entire lifetime of the main app — not just during lock screens.
        // See App.xaml.cs OnStartup and RestLock.UI.Services.WatchdogManager.

        // One window per monitor
        var screens = _monitorDetector.GetAllMonitors();

        _keyboardInterceptor.StartBlocking();
        _taskbarService.Hide();

        foreach (var screen in screens)
        {
            var vm = new LockScreenViewModel(_shutdownService, _lockStateManager, messageType);

            var window = new LockScreenWindow();
            window.DataContext = vm;

            // Position window over the specific monitor
            window.Left = screen.Left;
            window.Top = screen.Top;
            window.Width = screen.Width;
            window.Height = screen.Height;

            window.Show();
        }
    }

    private void ShowUnlockMessage()
    {
        // NOTE: The watchdog is no longer killed here — it now runs for the entire
        // lifetime of the main app and is only stopped by WatchdogManager.Stop()
        // (called from App.OnExit).

        _keyboardInterceptor.StopBlocking();
        _taskbarService.Show();

        var vm = new UnlockViewModel();
        var window = new UnlockOverlay();
        window.DataContext = vm;
        window.Show();

        // Close after a few seconds — async with proper error handling so an
        // unobserved task exception can never fire from here.
        _ = CloseWindowAfterDelayAsync(window, TimeSpan.FromSeconds(3));
    }

    private static async Task CloseWindowAfterDelayAsync(Window window, TimeSpan delay)
    {
        try
        {
            await Task.Delay(delay).ConfigureAwait(false);
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                try { window.Close(); }
                catch { /* window might already be closed */ }
            });
        }
        catch
        {
            // Best effort — if the delay is cancelled or the app is shutting down,
            // do nothing. Never propagate an exception from a fire-and-forget task.
        }
    }

    private void CloseWindowsOfType<T>() where T : Window
    {
        var windows = Application.Current.Windows.Cast<Window>().ToList();
        foreach (var w in windows)
        {
            if (w is T)
            {
                w.Close();
            }
        }
    }
}
