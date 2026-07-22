using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestLock.Core.Interfaces;
using RestLock.Models;
using RestLock.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace RestLock.UI.ViewModels;

public partial class DailyScheduleViewModel : ObservableObject
{
    [ObservableProperty] private string _workEndsHour = "10";
    [ObservableProperty] private string _workEndsMinute = "00";
    [ObservableProperty] private string _workEndsAmPm = "PM";

    [ObservableProperty] private string _restEndsHour = "07";
    [ObservableProperty] private string _restEndsMinute = "00";
    [ObservableProperty] private string _restEndsAmPm = "AM";
    
    [ObservableProperty] private bool _isOverride;

    public string Title { get; }
    public DayOfWeek? Day { get; }

    public string[] Hours { get; } = { "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11", "12" };

    /// <summary>
    /// All 60 minutes from "00" to "59". Previously this was just
    /// { "00", "15", "30", "45" }, which forced users to pick quarter-hour
    /// times. v1.1.0+ allows any minute for finer-grained scheduling.
    /// </summary>
    public string[] Minutes { get; } = Enumerable.Range(0, 60)
        .Select(i => i.ToString("00"))
        .ToArray();

    public string[] AmPm { get; } = { "AM", "PM" };

    public DailyScheduleViewModel(string title, DayOfWeek? day = null)
    {
        Title = title;
        Day = day;
    }

    public void Load(DailySchedule schedule)
    {
        WorkEndsHour = schedule.WorkEndsAt.ToString("hh");
        WorkEndsMinute = schedule.WorkEndsAt.ToString("mm");
        WorkEndsAmPm = schedule.WorkEndsAt.ToString("tt");

        RestEndsHour = schedule.RestEndsAt.ToString("hh");
        RestEndsMinute = schedule.RestEndsAt.ToString("mm");
        RestEndsAmPm = schedule.RestEndsAt.ToString("tt");

        IsOverride = schedule.IsOverride;
    }

    public bool TryGetModel(out DailySchedule schedule, out string error)
    {
        schedule = new DailySchedule();
        string workTimeString = $"{WorkEndsHour}:{WorkEndsMinute} {WorkEndsAmPm}";
        string restTimeString = $"{RestEndsHour}:{RestEndsMinute} {RestEndsAmPm}";

        if (!TimeOnly.TryParse(workTimeString, out TimeOnly workEnds))
        {
            error = $"Invalid Work Ends time for {Title}.";
            return false;
        }

        if (!TimeOnly.TryParse(restTimeString, out TimeOnly restEnds))
        {
            error = $"Invalid Rest Ends time for {Title}.";
            return false;
        }

        schedule.WorkEndsAt = workEnds;
        schedule.RestEndsAt = restEnds;
        schedule.IsOverride = IsOverride;
        error = string.Empty;
        return true;
    }
}

public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsRepository _settingsRepo;
    private readonly IScheduler _scheduler;
    private readonly MainViewModel _mainViewModel;
    private readonly ISessionRepository _sessionRepo;
    private readonly IStartupRegistrar _startupRegistrar;

    // v1.1.0+: Used to check if an update is available, so the Settings window
    // can show a banner prompting the user to download the latest version.
    private readonly RestLock.UI.Services.UpdateNotificationService _updateNotificationService;

    /// <summary>
    /// v1.1.1+: True if the Quit button should be enabled. Disabled once the
    /// 10-minute warning (FirstWarning) fires — once you're within 10 minutes
    /// of lock, you can't quit to bypass the lock.
    /// </summary>
    [ObservableProperty]
    private bool _canQuit = true;

    public DailyScheduleViewModel Weekday { get; } = new("Weekday");
    public DailyScheduleViewModel Weekend { get; } = new("Weekend");
    public ObservableCollection<DailyScheduleViewModel> Overrides { get; } = new();

    [ObservableProperty] private bool _enableSnooze;
    [ObservableProperty] private int _snoozeDurationMinutes;
    [ObservableProperty] private int _maxSnoozePerSession;
    public int[] MaxSnoozeOptions { get; } = { 0, 1, 2, 3, 4, 5 };

    [ObservableProperty] private bool _enableBreaks;
    [ObservableProperty] private int _workIntervalMinutes;
    [ObservableProperty] private int _breakDurationMinutes;

    // Water reminder settings (v1.1.0+)
    [ObservableProperty] private bool _enableWaterReminders;
    [ObservableProperty] private int _waterIntervalMinutes;

    [ObservableProperty] private bool _enableSoundAlerts;

    // Start with Windows — backed by the Windows Run registry key, not SQLite.
    [ObservableProperty] private bool _startWithWindows;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty] private int _totalSessions;
    [ObservableProperty] private int _successfulSessions;
    public ObservableCollection<LockSession> RecentSessions { get; } = new();

    /// <summary>
    /// The changelog text shown in the "What's New" tab of Settings.
    /// Embedded in the app so it works offline. Update this string when
    /// bumping the version — it should match CHANGELOG.md in the repo.
    /// </summary>
    public string ChangelogText { get; } =
        "v1.1.1 — 2026-07-22\n\n" +

        "FIXED\n" +
        "  • Service auto-restart on kill — if the user kills the Windows Service\n" +
        "    via Task Manager, it now auto-restarts within 10-60 seconds\n" +
        "  • Faster service polling — reduced from 5s to 1s, so the UI is\n" +
        "    restarted almost instantly after being killed\n" +
        "  • App icon now shows on all exes (Watchdog + Service) in Task Manager\n" +
        "  • Quit button disabled during 10-min warning — can't quit to bypass lock\n" +
        "  • Pause disabled during 5-min warning — too late to pause near lock\n\n" +

        "v1.1.0 — 2026-07-21\n\n" +

        "ADDED\n" +
        "  • Water Reminders — gentle, non-blocking reminders to drink water\n" +
        "  • Quit button in Settings — proper exit without Task Manager\n" +
        "  • Auto-update banner in Settings — shows when a new version is available\n" +
        "  • Title bar icons in all windows\n" +
        "  • Windows Service watchdog (Layer 3) — boot-time protection\n" +
        "  • v1.0.0 auto-migration — installer detects and upgrades v1.0.0\n" +
        "  • Flexible time pickers — any minute (00-59), not just 15/30/45\n" +
        "  • In-app changelog (this tab!)\n" +
        "  • MIT License + Privacy Policy\n" +
        "  • Unit tests (xUnit + Moq)\n\n" +

        "CHANGED\n" +
        "  • Install location → C:\\Program Files\\RestLock (was LocalAppData)\n" +
        "  • Installer now requires admin privileges (for Windows Service)\n" +
        "  • Auto-update popup suppressed during lock, shown after unlock\n" +
        "  • Tray menu 'Quit' is now DEBUG-only (use Settings → Quit)\n" +
        "  • Upgraded to .NET 10 + all NuGet packages to latest\n\n" +

        "FIXED\n" +
        "  • Title bar icon now displays in all windows (was blank)\n" +
        "  • Auto-update no longer shows popup during lock screen\n" +
        "  • app.manifest UAC: requireAdministrator → asInvoker\n" +
        "  • Weekly pause reset now works even if app wasn't running on Monday\n" +
        "  • Snooze tooltip no longer freezes (shows countdown)\n" +
        "  • Crash log now rotates (max 2 MB on disk)\n\n" +

        "SECURITY\n" +
        "  • Added Sentry crash reporting (anonymous, opt-out via SENTRY_DSN=disabled)\n" +
        "  • Fixed SQLitePCLRaw vulnerability (GHSA-2m69-gcr7-jv3q)\n" +
        "  • 3-layer watchdog: registry + user-mode + Windows Service\n";

    public Action? RequestClose;

    // ── Update notification properties (v1.1.0+) ─────────────────────────────
    // These delegate to UpdateNotificationService so the Settings banner stays
    // in sync with the service's state. The banner is visible when an update
    // is available, and the Download button opens the GitHub release page.
    public bool IsUpdateAvailable => _updateNotificationService.IsUpdateAvailable;
    public string? LatestVersion => _updateNotificationService.LatestVersion;
    public string InstalledVersion => _updateNotificationService.InstalledVersion;
    public string? DownloadUrl => _updateNotificationService.DownloadUrl;

    [RelayCommand]
    private void OpenDownloadPage()
    {
        try
        {
            var url = DownloadUrl ?? "https://github.com/Hachiiki/RestLockPro/releases";
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch { }
    }

    public SettingsViewModel(ISettingsRepository settingsRepo, IScheduler scheduler, MainViewModel mainViewModel, ISessionRepository sessionRepo, IStartupRegistrar startupRegistrar, RestLock.UI.Services.UpdateNotificationService updateNotificationService)
    {
        _settingsRepo = settingsRepo;
        _scheduler = scheduler;
        _mainViewModel = mainViewModel;
        _sessionRepo = sessionRepo;
        _startupRegistrar = startupRegistrar;
        _updateNotificationService = updateNotificationService;

        // v1.1.1+: Subscribe to warning events so we can disable the Quit
        // button when the 10-minute warning fires. The user can't quit once
        // they're within 10 minutes of lock — that would let them bypass
        // the lock by quitting just before it triggers.
        _scheduler.WarningTriggered += OnWarningTriggered;

        // Set initial state based on the current warning level (in case the
        // Settings window is opened while a warning is already active).
        UpdateCanQuit();

        Reload();
        LoadStatistics();
    }

    /// <summary>
    /// v1.1.1+: Called when the scheduler fires a warning event. Updates
    /// CanQuit so the Quit button disables when the 10-minute warning fires.
    /// </summary>
    private void OnWarningTriggered(WarningLevel level)
    {
        // Marshal to the UI thread — the scheduler runs on a background thread.
        System.Windows.Application.Current?.Dispatcher?.Invoke(() =>
        {
            UpdateCanQuit();
        });
    }

    /// <summary>
    /// v1.1.1+: Updates CanQuit based on the scheduler's current warning level.
    /// Quit is disabled when ≥ FirstWarning (10-minute warning).
    /// </summary>
    private void UpdateCanQuit()
    {
        CanQuit = _scheduler.CurrentWarningLevel < WarningLevel.FirstWarning;
    }

    private void Reload()
    {
        var current = _settingsRepo.LoadSettings();

        // Load weekday/weekend
        Weekday.Load(current.WeekdaySchedule);
        Weekend.Load(current.WeekendSchedule);

        Overrides.Clear();
        // Load overrides
        foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
        {
            var vm = new DailyScheduleViewModel(day.ToString(), day);
            if (current.Schedule.Overrides.TryGetValue(day, out var ov))
            {
                vm.Load(ov);
            }
            else
            {
                // default to Weekday/Weekend
                bool isWeekend = day == DayOfWeek.Saturday || day == DayOfWeek.Sunday;
                vm.Load(isWeekend ? current.WeekendSchedule : current.WeekdaySchedule);
                vm.IsOverride = false;
            }
            Overrides.Add(vm);
        }

        EnableSnooze = current.EnableSnooze;
        SnoozeDurationMinutes = current.SnoozeDurationMinutes;
        MaxSnoozePerSession = current.MaxSnoozePerSession;

        EnableBreaks = current.EnableBreaks;
        WorkIntervalMinutes = current.WorkIntervalMinutes;
        BreakDurationMinutes = current.BreakDurationMinutes;

        EnableWaterReminders = current.EnableWaterReminders;
        WaterIntervalMinutes = current.WaterIntervalMinutes;

        EnableSoundAlerts = current.EnableSoundAlerts;

        // Auto-start is stored in the registry, not in AppSettings.
        try { StartWithWindows = _startupRegistrar.IsStartupEnabled(); }
        catch { StartWithWindows = false; }
    }

    [RelayCommand]
    private void ExportSettings()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "JSON files (*.json)|*.json",
            DefaultExt = ".json",
            FileName = "RestLockConfig.json"
        };
        if (dialog.ShowDialog() == true)
        {
            var settings = _settingsRepo.LoadSettings();
            string json = System.Text.Json.JsonSerializer.Serialize(settings, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            System.IO.File.WriteAllText(dialog.FileName, json);
        }
    }

    [RelayCommand]
    private void ImportSettings()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "JSON files (*.json)|*.json"
        };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                string json = System.IO.File.ReadAllText(dialog.FileName);
                var settings = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json);
                if (settings != null)
                {
                    _settingsRepo.SaveSettings(settings);
                    Reload();
                    ErrorMessage = "Settings imported successfully!";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Import failed: " + ex.Message;
            }
        }
    }

    private void LoadStatistics()
    {
        var all = _sessionRepo.GetAllSessions();
        TotalSessions = all.Count;
        SuccessfulSessions = System.Linq.Enumerable.Count(all, s => s.CompletedSuccessfully);
        
        foreach (var s in System.Linq.Enumerable.Take(all, 7))
        {
            RecentSessions.Add(s);
        }
    }

    [RelayCommand]
    private void Save()
    {
        if (!Weekday.TryGetModel(out var weekdayModel, out var err)) { ErrorMessage = err; return; }
        if (!Weekend.TryGetModel(out var weekendModel, out err)) { ErrorMessage = err; return; }

        var overrides = new Dictionary<DayOfWeek, DailySchedule>();
        foreach (var ov in Overrides)
        {
            if (ov.IsOverride)
            {
                if (!ov.TryGetModel(out var model, out err)) { ErrorMessage = err; return; }
                overrides[ov.Day!.Value] = model;
            }
        }

        ErrorMessage = string.Empty;

        var settings = _settingsRepo.LoadSettings();
        settings.WeekdaySchedule = weekdayModel;
        settings.WeekendSchedule = weekendModel;
        settings.Schedule.Overrides = overrides;
        
        settings.EnableSnooze = EnableSnooze;
        settings.SnoozeDurationMinutes = SnoozeDurationMinutes;
        settings.MaxSnoozePerSession = MaxSnoozePerSession;

        settings.EnableBreaks = EnableBreaks;
        settings.WorkIntervalMinutes = WorkIntervalMinutes;
        settings.BreakDurationMinutes = BreakDurationMinutes;

        settings.EnableWaterReminders = EnableWaterReminders;
        settings.WaterIntervalMinutes = WaterIntervalMinutes;

        settings.EnableSoundAlerts = EnableSoundAlerts;
        
        bool wasConfigured = settings.IsConfigured;
        settings.IsConfigured = true;
        _settingsRepo.SaveSettings(settings);

        // Apply the auto-start choice from the toggle.
        try
        {
            if (StartWithWindows)
                _startupRegistrar.EnableStartup();
            else
                _startupRegistrar.DisableStartup();
        }
        catch
        {
            // Registry failures should not abort Save.
        }

        RequestClose?.Invoke();

        if (!wasConfigured)
        {
            _mainViewModel.HandleStartup();
            _ = _scheduler.StartAsync();
        }
    }

    /// <summary>
    /// Quits RestLock cleanly — writes the watchdog's clean-exit flag (via
    /// Application.Current.Shutdown() → App.OnExit → WatchdogManager.Stop),
    /// then shuts down the app. This is the official user-facing way to exit
    /// RestLock in Release builds (the tray menu Quit item is DEBUG-only).
    /// </summary>
    [RelayCommand]
    private void Quit()
    {
        // Close the Settings window first so the user sees immediate feedback.
        RequestClose?.Invoke();

        // Then shut down the entire app. App.OnExit will:
        //   1. Stop the watchdog (writes clean-exit.flag, kills watchdog process)
        //   2. Stop the scheduler
        //   3. Dispose the host
        //   4. Flush Sentry
        Application.Current.Shutdown();
    }
}
