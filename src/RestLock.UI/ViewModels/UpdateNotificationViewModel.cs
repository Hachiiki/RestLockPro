using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;
using System.Windows;

namespace RestLock.UI.ViewModels;

public partial class UpdateNotificationViewModel : ObservableObject
{
    private readonly string _downloadUrl;

    [ObservableProperty]
    private string _updateMessage = string.Empty;

    public Action? RequestClose;

    public UpdateNotificationViewModel(string newVersion, string currentVersion, string downloadUrl)
    {
        _downloadUrl = downloadUrl;
        UpdateMessage = $"Version {newVersion} is available (you have {currentVersion}). Get the latest improvements and security fixes.";
    }

    [RelayCommand]
    private void Dismiss()
    {
        RequestClose?.Invoke();
    }

    [RelayCommand]
    private void Download()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = _downloadUrl,
            UseShellExecute = true
        });
        RequestClose?.Invoke();
    }
}
