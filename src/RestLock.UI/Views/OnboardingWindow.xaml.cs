using RestLock.UI.ViewModels;
using System.Windows;
using System.Windows.Input;
using Wpf.Ui.Controls;

namespace RestLock.UI.Views;

public partial class OnboardingWindow : FluentWindow
{
    private readonly bool _isPreviewMode;

    public OnboardingWindow(OnboardingViewModel viewModel, bool previewMode = false)
    {
        _isPreviewMode = previewMode;
        InitializeComponent();
        DataContext = viewModel;

        if (!_isPreviewMode)
            return;

        Topmost = false;
        WindowState = WindowState.Normal;
        WindowStyle = WindowStyle.ToolWindow;
        Height = 540;
        Width = 640;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (_isPreviewMode && e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
        base.OnPreviewKeyDown(e);
    }

    /// <summary>
    /// Intercepts the user's attempt to turn OFF "Start with Windows" and shows a
    /// confirmation dialog. If they cancel, the toggle reverts to ON.
    /// Turning it ON never requires confirmation.
    /// </summary>
    private void StartupToggle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleSwitch) return;
        if (DataContext is not OnboardingViewModel vm) return;

        // By the time Click fires, TwoWay binding has already pushed the new value into the VM.
        if (vm.StartWithWindows)
        {
            // User turned it ON — nothing to confirm.
            return;
        }

        // User is trying to turn it OFF — show the warning dialog.
        var warningVm = new StartupWarningViewModel();
        var warningWindow = new StartupWarningWindow(warningVm)
        {
            Owner = this
        };
        warningVm.RequestClose = () => warningWindow.Close();
        warningWindow.ShowDialog();

        if (!warningVm.Confirmed)
        {
            // User backed out — revert the toggle and the VM state.
            vm.StartWithWindows = true;
        }
    }
}
