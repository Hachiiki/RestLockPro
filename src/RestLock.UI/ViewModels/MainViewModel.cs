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
    private readonly IServiceProvider _serviceProvider;
    private readonly IAudioService _audioService;
    private readonly ISettingsRepository _settingsRepo;
    private System.Diagnostics.Process? _watchdogProcess;

    public MainViewModel(
        IScheduler scheduler,
        ILockStateManager lockStateManager,
        IServiceProvider serviceProvider,
        IAudioService audioService,
        ISettingsRepository settingsRepo)
    {
        _scheduler = scheduler;
        _lockStateManager = lockStateManager;
        _serviceProvider = serviceProvider;
        _audioService = audioService;
        _settingsRepo = settingsRepo;

        _scheduler.WarningTriggered += OnWarningTriggered;
        _scheduler.LockTriggered += OnLockTriggered;
        _scheduler.UnlockTriggered += OnUnlockTriggered;
        _scheduler.BreakTriggered += OnBreakTriggered;
        _scheduler.TimeRemainingUpdated += OnTimeRemainingUpdated;
    }

    private void OnTimeRemainingUpdated(TimeSpan? timeRemaining)
    {
        var trayIconManager = _serviceProvider.GetRequiredService<RestLock.UI.Services.TrayIconManager>();
        if (timeRemaining.HasValue)
        {
            trayIconManager.UpdateTooltip($"RestLock - Locking in {timeRemaining.Value:hh\\:mm\\:ss}");
        }
        else
        {
            trayIconManager.UpdateTooltip("RestLock - Paused");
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
            
            var settings = _settingsRepo.LoadSettings();

            if (level == WarningLevel.FirstWarning)
            {
                if (settings.EnableSoundAlerts) _audioService.PlayWarningGentle();
                ShowWarning("You have 10 minutes left.", "Please finish what you're doing.");
            }
            else if (level == WarningLevel.SecondWarning)
            {
                if (settings.EnableSoundAlerts) _audioService.PlayWarningInsistent();
                ShowWarning("5 minutes left.", "Start wrapping things up.");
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

            var settingsRepo = _serviceProvider.GetRequiredService<ISettingsRepository>();
            var settings = settingsRepo.LoadSettings();
            var timeProvider = _serviceProvider.GetRequiredService<ITimeProvider>();
            
            // Determine unlock date/time
            DateTime now = timeProvider.Now;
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

    private void ShowWarning(string message, string subMessage)
    {
        var settingsRepo = _serviceProvider.GetRequiredService<ISettingsRepository>();
        var settings = settingsRepo.LoadSettings();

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
        // Start the watchdog
        try
        {
            var curProcess = System.Diagnostics.Process.GetCurrentProcess();
            _watchdogProcess = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "RestLock.Watchdog.exe",
                Arguments = curProcess.Id.ToString(),
                UseShellExecute = true,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
                CreateNoWindow = true
            });
        }
        catch (Exception)
        {
            // Log or ignore if watchdog is missing
        }

        // One window per monitor
        var monitorDetector = _serviceProvider.GetRequiredService<IMonitorDetector>();
        var screens = monitorDetector.GetAllMonitors();
        
        var keyboardInterceptor = _serviceProvider.GetRequiredService<IKeyboardInterceptor>();
        keyboardInterceptor.StartBlocking();
        
        var taskbarService = _serviceProvider.GetRequiredService<ITaskbarService>();
        taskbarService.Hide();

        foreach (var screen in screens)
        {
            var vm = new LockScreenViewModel(
                _serviceProvider.GetRequiredService<ISystemShutdownService>(),
                _lockStateManager,
                messageType);
                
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
        // Kill the watchdog gracefully
        if (_watchdogProcess != null && !_watchdogProcess.HasExited)
        {
            try { _watchdogProcess.Kill(); } catch { }
            _watchdogProcess.Dispose();
            _watchdogProcess = null;
        }

        var keyboardInterceptor = _serviceProvider.GetRequiredService<IKeyboardInterceptor>();
        keyboardInterceptor.StopBlocking();
        
        var taskbarService = _serviceProvider.GetRequiredService<ITaskbarService>();
        taskbarService.Show();

        var vm = new UnlockViewModel();
        var window = new UnlockOverlay();
        window.DataContext = vm;
        window.Show();
        
        // Close after a few seconds
        Task.Delay(3000).ContinueWith(_ => 
        {
            Application.Current.Dispatcher.Invoke(() => window.Close());
        });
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
