using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

namespace RestLock.UI.ViewModels;

public partial class WarningViewModel : ObservableObject
{
    [ObservableProperty]
    private string _message;

    [ObservableProperty]
    private string _subMessage;

    [ObservableProperty]
    private bool _isPreviewMode;

    [ObservableProperty]
    private bool _canSnooze;

    [ObservableProperty]
    private string _snoozeCountLabel;

    [ObservableProperty]
    private string _snoozeButtonText;

    public Action? RequestClose;
    private Action? _snoozeAction;

    public WarningViewModel(string message, string subMessage, int snoozesRemaining = 0, int snoozeDuration = 5, Action? snoozeAction = null)
    {
        _message = message;
        _subMessage = subMessage;
        _canSnooze = snoozesRemaining > 0;
        _snoozeCountLabel = $"{snoozesRemaining} snoozes remaining";
        _snoozeButtonText = $"Snooze {snoozeDuration} min";
        _snoozeAction = snoozeAction;
    }

    [RelayCommand]
    private void Dismiss()
    {
        RequestClose?.Invoke();
    }

    [RelayCommand]
    private void Snooze()
    {
        _snoozeAction?.Invoke();
        RequestClose?.Invoke();
    }
}
