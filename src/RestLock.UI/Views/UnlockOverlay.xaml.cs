using System.Windows;

namespace RestLock.UI.Views;

public partial class UnlockOverlay : Window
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

    protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (_isPreviewMode && e.Key == System.Windows.Input.Key.Escape)
        {
            Close();
            e.Handled = true;
        }
        base.OnPreviewKeyDown(e);
    }
}
