using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace RestLock.UI.ViewModels;

public partial class WarningViewModel : ObservableObject
{
    [ObservableProperty]
    private string _message;

    [ObservableProperty]
    private string _subMessage;

    [ObservableProperty]
    private bool _isPreviewMode;

    public Action? RequestClose;

    public WarningViewModel(string message, string subMessage)
    {
        _message = message;
        _subMessage = subMessage;
    }

    [RelayCommand]
    private void Dismiss()
    {
        RequestClose?.Invoke();
    }
}
