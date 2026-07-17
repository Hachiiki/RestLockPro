using System.Windows;
using System.Windows.Input;
using Wpf.Ui.Controls; // Required for FluentWindow

namespace RestLock.UI.Views;

public partial class UnlockOverlay : FluentWindow
{
    private readonly bool _isPreviewMode;

    public UnlockOverlay(bool previewMode = false)
    {
        _isPreviewMode = previewMode;
        InitializeComponent();

        if (!_isPreviewMode)
            return;

        Topmost = false;
        WindowState = WindowState.Normal;
        WindowStyle = WindowStyle.ToolWindow;
        Height = 300;
        Width = 500;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Opacity = 1;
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