using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestLock.Core.Interfaces;
using RestLock.Models;
using RestLock.Services.Interfaces;
using System;

namespace RestLock.UI.ViewModels;

public partial class OnboardingViewModel : ObservableObject
{
    private readonly ISettingsRepository _settingsRepo;
    private readonly IScheduler _scheduler;
    private readonly MainViewModel _mainViewModel;
    private readonly IStartupRegistrar _startupRegistrar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWelcomeVisible))]
    [NotifyPropertyChangedFor(nameof(IsUsageVisible))]
    [NotifyPropertyChangedFor(nameof(IsScheduleExplanationVisible))]
    [NotifyPropertyChangedFor(nameof(IsScheduleSetupVisible))]
    [NotifyPropertyChangedFor(nameof(IsPreferencesVisible))]
    [NotifyPropertyChangedFor(nameof(IsCompletionVisible))]
    private int _currentStep = 0;

    public bool IsWelcomeVisible => CurrentStep == 0;
    public bool IsUsageVisible => CurrentStep == 1;
    public bool IsScheduleExplanationVisible => CurrentStep == 2;
    public bool IsScheduleSetupVisible => CurrentStep == 3;
    public bool IsPreferencesVisible => CurrentStep == 4;
    public bool IsCompletionVisible => CurrentStep == 5;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanContinue))]
    private UsageMode _selectedUsageMode = UsageMode.Unspecified;

    // Schedule properties
    public DailyScheduleViewModel Weekday { get; } = new("Weekday");
    public DailyScheduleViewModel Weekend { get; } = new("Weekend");

    [ObservableProperty] private string _errorMessage = string.Empty;

    // Preferences
    [ObservableProperty] private bool _enableSnooze = true;
    [ObservableProperty] private bool _enableBreakReminders = false;
    [ObservableProperty] private bool _enableWaterReminders = false;
    [ObservableProperty] private bool _enableSoundAlerts = true;

    // Start with Windows — default ON. User must explicitly confirm disabling it.
    [ObservableProperty] private bool _startWithWindows = true;

    [ObservableProperty] private bool _isPreviewMode;

    public Action? RequestClose;

    public OnboardingViewModel(ISettingsRepository settingsRepo, IScheduler scheduler, MainViewModel mainViewModel, IStartupRegistrar startupRegistrar)
    {
        _settingsRepo = settingsRepo;
        _scheduler = scheduler;
        _mainViewModel = mainViewModel;
        _startupRegistrar = startupRegistrar;

        // On a fresh install (IsConfigured == false), default the toggle to ON so the
        // user sees the recommended choice. On subsequent runs, reflect the actual
        // registry state so the toggle stays in sync with what Windows will do at boot.
        var currentSettings = _settingsRepo.LoadSettings();
        if (currentSettings.IsConfigured)
        {
            try { StartWithWindows = _startupRegistrar.IsStartupEnabled(); }
            catch { StartWithWindows = true; }
        }
        else
        {
            StartWithWindows = true;
        }

        // Defaults
        var defaultSchedule = new DailySchedule(new TimeOnly(22, 0), new TimeOnly(7, 0));
        Weekday.Load(defaultSchedule);
        Weekend.Load(defaultSchedule);
    }

    public bool CanContinue => CurrentStep != 1 || SelectedUsageMode != UsageMode.Unspecified;

    [RelayCommand]
    private void NextStep()
    {
        if (CurrentStep == 3) // Schedule setup
        {
            if (!Weekday.TryGetModel(out _, out var err)) { ErrorMessage = err; return; }
            if (!Weekend.TryGetModel(out _, out err)) { ErrorMessage = err; return; }
            ErrorMessage = string.Empty;
        }

        if (CurrentStep < 5)
        {
            CurrentStep++;
        }
    }

    [RelayCommand]
    private void PreviousStep()
    {
        if (CurrentStep > 0)
        {
            CurrentStep--;
        }
    }

    [RelayCommand]
    private void SelectGaming()
    {
        SelectedUsageMode = UsageMode.Gaming;
        NextStep();
    }

    [RelayCommand]
    private void SelectWork()
    {
        SelectedUsageMode = UsageMode.Work;
        NextStep();
    }

    [RelayCommand]
    private void Close()
    {
        RequestClose?.Invoke();
    }

    [RelayCommand]
    private void Finish()
    {
        if (IsPreviewMode)
        {
            RequestClose?.Invoke();
            return;
        }

        var settings = _settingsRepo.LoadSettings();
        
        settings.UsageMode = SelectedUsageMode;

        if (Weekday.TryGetModel(out var weekdayModel, out _))
            settings.WeekdaySchedule = weekdayModel;
        
        if (Weekend.TryGetModel(out var weekendModel, out _))
            settings.WeekendSchedule = weekendModel;

        settings.EnableSnooze = EnableSnooze;
        settings.EnableBreaks = EnableBreakReminders;
        settings.EnableWaterReminders = EnableWaterReminders;
        settings.EnableSoundAlerts = EnableSoundAlerts;

        settings.IsConfigured = true;
        _settingsRepo.SaveSettings(settings);

        // Apply the auto-start choice the user made on the Preferences step.
        // This is the ONLY place auto-start gets enabled on a fresh install.
        try
        {
            if (StartWithWindows)
                _startupRegistrar.EnableStartup();
            else
                _startupRegistrar.DisableStartup();
        }
        catch
        {
            // Registry write failures should not abort onboarding completion.
        }

        RequestClose?.Invoke();

        _mainViewModel.HandleStartup();
        _ = _scheduler.StartAsync();
    }
}
