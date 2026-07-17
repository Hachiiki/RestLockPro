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
}
