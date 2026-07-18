using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

namespace RestLock.UI.ViewModels;

public partial class CompatibilityWarningViewModel : ObservableObject
{
    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private string _osName;

    [ObservableProperty]
    private string _bodyText;

    [ObservableProperty]
    private bool _dontShowAgain;

    /// <summary>
    /// Set to <c>true</c> if the user closed the dialog via Continue (any
    /// button that lets them proceed). Set to <c>false</c> if they used
    /// the window's X button (treated the same as Continue for now, since
    /// we don't want to block them from using the app).
    /// </summary>
    public bool ContinueClicked { get; private set; }

    public Action? RequestClose;

    public CompatibilityWarningViewModel(string title, string osName, string bodyText)
    {
        _title = title;
        _osName = osName;
        _bodyText = bodyText;
    }

    [RelayCommand]
    private void Continue()
    {
        ContinueClicked = true;
        if (DontShowAgain)
        {
            RestLock.UI.Services.CompatibilityChecker.DismissWarning();
        }
        RequestClose?.Invoke();
    }
}
