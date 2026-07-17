using System.Windows;
using System.Windows.Input;
using Wpf.Ui.Controls; // Required for FluentWindow

namespace RestLock.UI.Views;

public partial class CountdownWindow : FluentWindow
{
    private readonly bool _isPreviewMode;

    public CountdownWindow(bool previewMode = false)
    {
        _isPreviewMode = previewMode;
        InitializeComponent();

        if (!_isPreviewMode)
            return;

        Topmost = false;
        WindowState = WindowState.Normal;
        WindowStyle = WindowStyle.ToolWindow;
        Height = 400;
        Width = 500;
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

    private void OnStartCountdownClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.CountdownViewModel vm)
        {
            vm.Start();
        }
    }
}