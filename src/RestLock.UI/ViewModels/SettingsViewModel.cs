using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestLock.Core.Interfaces;
using RestLock.Models;
using System;
using System.Windows;
using RestLock.UI.Views;

namespace RestLock.UI.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsRepository _settingsRepo;
    private readonly IScheduler _scheduler;
    private readonly MainViewModel _mainViewModel;
    private readonly IServiceProvider _serviceProvider;

    public string[] Hours { get; } = { "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11", "12" };
    public string[] Minutes { get; } = { "00", "15", "30", "45" };
    public string[] AmPm { get; } = { "AM", "PM" };

    [ObservableProperty] private string _workEndsHour = "10";
    [ObservableProperty] private string _workEndsMinute = "00";
    [ObservableProperty] private string _workEndsAmPm = "PM";

    [ObservableProperty] private string _restEndsHour = "07";
    [ObservableProperty] private string _restEndsMinute = "00";
    [ObservableProperty] private string _restEndsAmPm = "AM";

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public Action? RequestClose;

    public SettingsViewModel(ISettingsRepository settingsRepo, IScheduler scheduler, MainViewModel mainViewModel, IServiceProvider serviceProvider)
    {
        _settingsRepo = settingsRepo;
        _scheduler = scheduler;
        _mainViewModel = mainViewModel;
        _serviceProvider = serviceProvider;

        var current = _settingsRepo.LoadSettings();
        if (current.IsConfigured)
        {
            WorkEndsHour = current.Schedule.WorkEndsAt.ToString("hh");
            WorkEndsMinute = current.Schedule.WorkEndsAt.ToString("mm");
            WorkEndsAmPm = current.Schedule.WorkEndsAt.ToString("tt");

            RestEndsHour = current.Schedule.RestEndsAt.ToString("hh");
            RestEndsMinute = current.Schedule.RestEndsAt.ToString("mm");
            RestEndsAmPm = current.Schedule.RestEndsAt.ToString("tt");
        }
    }

    [RelayCommand]
    private void Save()
    {
        string workTimeString = $"{WorkEndsHour}:{WorkEndsMinute} {WorkEndsAmPm}";
        string restTimeString = $"{RestEndsHour}:{RestEndsMinute} {RestEndsAmPm}";

        if (!TimeOnly.TryParse(workTimeString, out TimeOnly workEnds))
        {
            ErrorMessage = "Invalid Work Ends time.";
            return;
        }

        if (!TimeOnly.TryParse(restTimeString, out TimeOnly restEnds))
        {
            ErrorMessage = "Invalid Rest Ends time.";
            return;
        }

        ErrorMessage = string.Empty;

        var settings = _settingsRepo.LoadSettings();
        settings.Schedule.WorkEndsAt = workEnds;
        settings.Schedule.RestEndsAt = restEnds;
        
        bool wasConfigured = settings.IsConfigured;
        settings.IsConfigured = true;
        _settingsRepo.SaveSettings(settings);

        RequestClose?.Invoke();
        
        if (!wasConfigured)
        {
            _mainViewModel.HandleStartup();
            _ = _scheduler.StartAsync();
        }
    }

    [RelayCommand]
    private void PreviewLockScreen()
    {
        var vm = new PreviewDashboardViewModel(_serviceProvider);
        var dashboard = new PreviewDashboardWindow { DataContext = vm };
        dashboard.Show();
    }
}
