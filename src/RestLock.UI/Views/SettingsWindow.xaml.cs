using Wpf.Ui.Controls;
using RestLock.UI.ViewModels;
using System.Diagnostics;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Navigation;

namespace RestLock.UI.Views;

public partial class SettingsWindow : FluentWindow
{
    private readonly SettingsViewModel _viewModel;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = _viewModel;

        // Wire up the ViewModel's RequestClose action to the Window's Close() method
        _viewModel.RequestClose = () => this.Close();
    }

    /// <summary>
    /// Intercepts the user's attempt to turn OFF "Start with Windows" and shows a
    /// confirmation dialog. If they cancel, the toggle reverts to ON.
    /// Turning it ON never requires confirmation.
    /// </summary>
    private void StartupToggle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleSwitch) return;

        // By the time Click fires, TwoWay binding has already pushed the new value into the VM.
        if (_viewModel.StartWithWindows)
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
            _viewModel.StartWithWindows = true;
        }
    }

    /// <summary>
    /// Opens the CHANGELOG.md link on GitHub in the user's default browser.
    /// Called when the user clicks the hyperlink in the "What's New" tab.
    /// </summary>
    private void OpenChangelogLink(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = e.Uri.AbsoluteUri,
                UseShellExecute = true
            });
            e.Handled = true;
        }
        catch { }
    }
}
