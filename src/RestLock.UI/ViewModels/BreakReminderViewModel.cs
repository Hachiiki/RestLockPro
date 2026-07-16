using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Windows.Threading;

namespace RestLock.UI.ViewModels;

public partial class BreakReminderViewModel : ObservableObject
{
    [ObservableProperty]
    private int _minutesRemaining;

    [ObservableProperty]
    private string _timerText = "";

    [ObservableProperty]
    private string _statusMessage = "Time to take a break!";

    public Action? RequestClose;

    private readonly DispatcherTimer _timer;
    private DateTime _breakEndTime;

    public BreakReminderViewModel(int breakDurationMinutes)
    {
        _minutesRemaining = breakDurationMinutes;
        _breakEndTime = DateTime.Now.AddMinutes(breakDurationMinutes);
        TimerText = FormatTime(TimeSpan.FromMinutes(breakDurationMinutes));

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += OnTick;
    }

    public void Start()
    {
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var remaining = _breakEndTime - DateTime.Now;
        if (remaining <= TimeSpan.Zero)
        {
            _timer.Stop();
            TimerText = "00:00";
            StatusMessage = "Break over! Back to work.";
            // Auto-close after 3 seconds
            var closeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            closeTimer.Tick += (_, _) => { closeTimer.Stop(); RequestClose?.Invoke(); };
            closeTimer.Start();
            return;
        }

        TimerText = FormatTime(remaining);
        MinutesRemaining = (int)Math.Ceiling(remaining.TotalMinutes);
    }

    private static string FormatTime(TimeSpan ts) => $"{(int)ts.TotalMinutes:D2}:{ts.Seconds:D2}";

    [RelayCommand]
    private void Dismiss()
    {
        _timer.Stop();
        RequestClose?.Invoke();
    }
}
