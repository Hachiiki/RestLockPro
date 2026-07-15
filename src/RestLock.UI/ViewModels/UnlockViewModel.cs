using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace RestLock.UI.ViewModels;

public partial class UnlockViewModel : ObservableObject
{
    [ObservableProperty]
    private string _message = RestLock.Models.LockScreenMessages.UnlockMessage;

    [ObservableProperty]
    private bool _isPreviewMode;

    public Action? RequestClose;

    [RelayCommand]
    private void Close()
    {
        RequestClose?.Invoke();
    }
}
