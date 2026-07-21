using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using RestLock.Core.Interfaces;
using RestLock.Models;
using RestLock.Services.Interfaces;
using RestLock.UI.Views;
using System.Windows;

namespace RestLock.UI.ViewModels;

public partial class PreviewDashboardViewModel : ObservableObject
{
    private readonly IServiceProvider _serviceProvider;
    private readonly List<Window> _openPreviews = new();

    public PreviewDashboardViewModel(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    [RelayCommand]
    private void PreviewLockScreenNormal()
    {
        ShowLockScreen(LockScreenMessageType.Normal);
    }

    [RelayCommand]
    private void PreviewLockScreenRestartDetected()
    {
        ShowLockScreen(LockScreenMessageType.RestartDetected);
    }

    [RelayCommand]
    private void PreviewLockScreenShutdownReturn()
    {
        ShowLockScreen(LockScreenMessageType.ShutdownAndReturn);
    }

    private void ShowLockScreen(LockScreenMessageType messageType)
    {
        var vm = new LockScreenViewModel(
            _serviceProvider.GetRequiredService<ISystemShutdownService>(),
            _serviceProvider.GetRequiredService<ILockStateManager>(),
            messageType)
        {
            IsPreviewMode = true
        };

        var window = new LockScreenWindow(previewMode: true);
        window.DataContext = vm;
        vm.RequestClose = () => window.Close();

        window.Show();
        _openPreviews.Add(window);
    }

    [RelayCommand]
    private void PreviewWarning10Min()
    {
        var vm = new WarningViewModel("You have 10 minutes left.", "Please finish what you're doing.")
        {
            IsPreviewMode = true
        };
        var window = new WarningWindow();
        window.DataContext = vm;
        vm.RequestClose = () => window.Close();
        window.Show();
        _openPreviews.Add(window);
    }

    [RelayCommand]
    private void PreviewWarning5Min()
    {
        var vm = new WarningViewModel("5 minutes left.", "Start wrapping things up.")
        {
            IsPreviewMode = true
        };
        var window = new WarningWindow();
        window.DataContext = vm;
        vm.RequestClose = () => window.Close();
        window.Show();
        _openPreviews.Add(window);
    }

    [RelayCommand]
    private void PreviewCountdown()
    {
        var vm = new CountdownViewModel { IsPreviewMode = true };
        var window = new CountdownWindow(previewMode: true);
        window.DataContext = vm;
        vm.RequestClose = () => window.Close();
        window.Show();
        _openPreviews.Add(window);
    }

    [RelayCommand]
    private void PreviewBreakReminder()
    {
        var vm = new BreakReminderViewModel(breakDurationMinutes: 2);
        var window = new BreakReminderWindow();
        window.DataContext = vm;
        vm.RequestClose = () => window.Close();
        vm.Start();
        window.Show();
        _openPreviews.Add(window);
    }

    /// <summary>
    /// Shows a preview of the WaterReminderWindow. Unlike the real reminder
    /// (which auto-closes after 30 seconds), the preview stays open until the
    /// user dismisses it — so devs can inspect the layout at their leisure.
    /// </summary>
    [RelayCommand]
    private void PreviewWaterReminder()
    {
        var vm = new WaterReminderViewModel();
        var window = new WaterReminderWindow();
        window.DataContext = vm;
        vm.RequestClose = () => window.Close();
        window.Show();
        _openPreviews.Add(window);
    }

    [RelayCommand]
    private void PreviewUnlock()
    {
        var vm = new UnlockViewModel { IsPreviewMode = true };
        var window = new UnlockOverlay(previewMode: true);
        window.DataContext = vm;
        vm.RequestClose = () => window.Close();
        window.Show();
        _openPreviews.Add(window);
    }

    [RelayCommand]
    private void PreviewOnboarding()
    {
        var vm = new OnboardingViewModel(
            _serviceProvider.GetRequiredService<ISettingsRepository>(),
            _serviceProvider.GetRequiredService<IScheduler>(),
            _serviceProvider.GetRequiredService<MainViewModel>(),
            _serviceProvider.GetRequiredService<RestLock.Services.Interfaces.IStartupRegistrar>())
        {
            IsPreviewMode = true
        };

        var window = new OnboardingWindow(vm, previewMode: true);
        vm.RequestClose = () => window.Close();
        window.Show();
        _openPreviews.Add(window);
    }

    [RelayCommand]
    private void CloseAll()
    {
        foreach (var w in _openPreviews.ToList())
        {
            w.Close();
        }
        _openPreviews.Clear();
    }
}
