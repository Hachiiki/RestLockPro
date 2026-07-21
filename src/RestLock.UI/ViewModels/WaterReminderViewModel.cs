using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

namespace RestLock.UI.ViewModels;

public partial class WaterReminderViewModel : ObservableObject
{
    [ObservableProperty]
    private string _message = "Time to drink water!";

    [ObservableProperty]
    private string _subMessage = "Stay hydrated — even a few sips help you focus.";

    public Action? RequestClose;

    [RelayCommand]
    private void Dismiss()
    {
        RequestClose?.Invoke();
    }

    [RelayCommand]
    private void Snooze()
    {
        // User acknowledged but wants to be reminded again later. The scheduler
        // will fire the next water reminder at the configured interval — this
        // button just closes the current window without affecting the schedule.
        // (We deliberately don't add an extra "snooze 10 minutes" here because
        // water reminders are already non-blocking and auto-close in 30s.)
        RequestClose?.Invoke();
    }
}
