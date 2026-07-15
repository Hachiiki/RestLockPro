using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Threading;

namespace RestLock.UI.ViewModels;

public partial class CountdownViewModel : ObservableObject
{
    [ObservableProperty]
    private int _secondsRemaining = 10;

    [ObservableProperty]
    private bool _isPreviewMode;

    private readonly DispatcherTimer _timer;
    public Action? CountdownFinished;
    public Action? RequestClose;

    public CountdownViewModel()
    {
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += Timer_Tick;
    }

    public void Start()
    {
        SecondsRemaining = 10;
        _timer.Start();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (SecondsRemaining > 1)
        {
            SecondsRemaining--;
        }
        else
        {
            _timer.Stop();
            if (!IsPreviewMode)
            {
                CountdownFinished?.Invoke();
            }
        }
    }

    [RelayCommand]
    private void Close()
    {
        _timer.Stop();
        RequestClose?.Invoke();
    }
}
