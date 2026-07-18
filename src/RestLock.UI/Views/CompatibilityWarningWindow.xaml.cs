using RestLock.UI.ViewModels;
using Wpf.Ui.Controls;

namespace RestLock.UI.Views;

public partial class CompatibilityWarningWindow : FluentWindow
{
    public CompatibilityWarningWindow(CompatibilityWarningViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
