using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

namespace RestLock.UI.ViewModels;

public partial class StartupWarningViewModel : ObservableObject
{
    /// <summary>
    /// Set to <c>true</c> if the user confirmed they want to disable auto-start.
    /// Set to <c>false</c> (default) if they cancelled or closed the window.
    /// </summary>
    public bool Confirmed { get; private set; }

    public Action? RequestClose;

    [RelayCommand]
    private void KeepEnabled()
    {
        // User chose to keep auto-start ON — do not disable.
        Confirmed = false;
        RequestClose?.Invoke();
    }

    [RelayCommand]
    private void DisableAnyway()
    {
        // User explicitly confirmed they want to disable auto-start.
        Confirmed = true;
        RequestClose?.Invoke();
    }
}
