using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestLock.Core.Interfaces;
using RestLock.Models;
using RestLock.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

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
    public string[] Minutes { get; } = { "00", "15", "30", "45" };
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

    [ObservableProperty] private bool _enableSoundAlerts;

    // Start with Windows — backed by the Windows Run registry key, not SQLite.
    [ObservableProperty] private bool _startWithWindows;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty] private int _totalSessions;
    [ObservableProperty] private int _successfulSessions;
    public ObservableCollection<LockSession> RecentSessions { get; } = new();

    public Action? RequestClose;

    public SettingsViewModel(ISettingsRepository settingsRepo, IScheduler scheduler, MainViewModel mainViewModel, ISessionRepository sessionRepo, IStartupRegistrar startupRegistrar)
    {
        _settingsRepo = settingsRepo;
        _scheduler = scheduler;
        _mainViewModel = mainViewModel;
        _sessionRepo = sessionRepo;
        _startupRegistrar = startupRegistrar;

        Reload();
        LoadStatistics();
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
}
