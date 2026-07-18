using RestLock.UI.ViewModels;
using Wpf.Ui.Controls;

namespace RestLock.UI.Views;

public partial class StartupWarningWindow : FluentWindow
{
    public StartupWarningWindow(StartupWarningViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
