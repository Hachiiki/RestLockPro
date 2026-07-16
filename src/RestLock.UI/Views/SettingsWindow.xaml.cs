using Wpf.Ui.Controls;
using RestLock.UI.ViewModels;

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
}