using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestLock.Core.Interfaces;
using RestLock.Models;
using RestLock.Services.Interfaces;
using System.Windows;
using System.Windows.Threading;

namespace RestLock.UI.ViewModels;

public partial class LockScreenViewModel : ObservableObject
{
    private readonly ISystemShutdownService _shutdownService;
    private readonly ILockStateManager _lockStateManager;
    private static readonly LockScreenMessageType[] _messageTypes = Enum.GetValues<LockScreenMessageType>();
    private readonly DispatcherTimer _upgradeTimer;

    [ObservableProperty]
    private string _message = string.Empty;

    [ObservableProperty]
    private string _subMessage = string.Empty;

    [ObservableProperty]
    private bool _showShutdownButton;

    [ObservableProperty]
    private bool _isPreviewMode;

    [ObservableProperty]
    private bool _hasPrevious;

    [ObservableProperty]
    private bool _hasNext;

    [ObservableProperty]
    private int _currentMessageIndex;

    [ObservableProperty]
    private bool _showUpgradeLink = true;

    [ObservableProperty]
    private bool _showUpgradeOverlay;

    [ObservableProperty]
    private bool _showUpgradeFeatures;

    [ObservableProperty]
    private bool _showUpgradeProcessing;

    [ObservableProperty]
    private int _upgradeProgress;

    [ObservableProperty]
    private string _upgradeStatusText = string.Empty;

    [ObservableProperty]
    private bool _upgradeCompleted;

    [ObservableProperty]
    private string _upgradePunchline = string.Empty;

    public Action? RequestClose;

    public LockScreenViewModel(
        ISystemShutdownService shutdownService,
        ILockStateManager lockStateManager,
        LockScreenMessageType messageType)
    {
        _shutdownService = shutdownService;
        _lockStateManager = lockStateManager;

        SetMessage(messageType);
        _showShutdownButton = true;

        _upgradeTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(25)
        };
        _upgradeTimer.Tick += UpgradeTimer_Tick;
    }

    private void SetMessage(LockScreenMessageType type)
    {
        var fullMessage = LockScreenMessages.GetMessage(type).Split('\n');
        Message = fullMessage[0];
        SubMessage = fullMessage.Length > 1 ? string.Join("\n", fullMessage.Skip(1)) : string.Empty;
    }

    partial void OnIsPreviewModeChanged(bool value)
    {
        if (value)
        {
            CurrentMessageIndex = Array.IndexOf(_messageTypes, LockScreenMessageType.Normal);
            UpdateNavigationState();
        }
    }

    private void UpdateNavigationState()
    {
        HasPrevious = CurrentMessageIndex > 0;
        HasNext = CurrentMessageIndex < _messageTypes.Length - 1;
    }

    partial void OnCurrentMessageIndexChanged(int value)
    {
        SetMessage(_messageTypes[value]);
        UpdateNavigationState();
    }

    [RelayCommand]
    private void NextMessage()
    {
        if (CurrentMessageIndex < _messageTypes.Length - 1)
            CurrentMessageIndex++;
    }

    [RelayCommand]
    private void PreviousMessage()
    {
        if (CurrentMessageIndex > 0)
            CurrentMessageIndex--;
    }

    [RelayCommand]
    private void ExitPreview()
    {
        RequestClose?.Invoke();
    }

    [RelayCommand]
    private void Shutdown()
    {
        if (IsPreviewMode)
            return;

        _lockStateManager.RecordShutdown();
        _shutdownService.Shutdown();
    }

    [RelayCommand]
    private void Upgrade()
    {
        ShowUpgradeOverlay = true;
        ShowUpgradeFeatures = true;
        ShowUpgradeProcessing = false;
        UpgradeCompleted = false;
        UpgradePunchline = string.Empty;
    }

    [RelayCommand]
    private void BecomePro()
    {
        ShowUpgradeFeatures = false;
        ShowUpgradeProcessing = true;
        UpgradeProgress = 0;
        UpgradeStatusText = "Processing secure payment...";
        _upgradeTimer.Start();
    }

    [RelayCommand]
    private void DismissUpgrade()
    {
        _upgradeTimer.Stop();
        ShowUpgradeOverlay = false;
        ShowUpgradeFeatures = false;
        ShowUpgradeProcessing = false;
        UpgradeProgress = 0;
        UpgradeStatusText = string.Empty;
        UpgradeCompleted = false;
        UpgradePunchline = string.Empty;
    }

    private void UpgradeTimer_Tick(object? sender, EventArgs e)
    {
        if (UpgradeProgress < 100)
        {
            UpgradeProgress += 2;
            if (UpgradeProgress < 60)
                UpgradeStatusText = "Processing secure payment...";
            else if (UpgradeProgress < 90)
                UpgradeStatusText = "Verifying license...";
            else
                UpgradeStatusText = "Activating RestLock Pro...";
        }
        else
        {
            _upgradeTimer.Stop();
            UpgradeStatusText = "Payment of \u20B1 99.99 successful! \u2713";
            _ = ShowUpgradePunchlineAsync();
        }
    }

    private async Task ShowUpgradePunchlineAsync()
    {
        await Task.Delay(1500);
        Application.Current.Dispatcher.Invoke(() =>
        {
            UpgradeStatusText = "RestLock Pro activated! \u2713";
        });
        await Task.Delay(1500);
        Application.Current.Dispatcher.Invoke(() =>
        {
            UpgradeCompleted = true;
            UpgradePunchline = "Just kidding. \U0001F480 You still need to rest. Nice try.";
        });
    }
}
