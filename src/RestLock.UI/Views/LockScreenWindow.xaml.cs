using System.Windows;
using System.Windows.Input;
using Wpf.Ui.Controls; // Required for FluentWindow

namespace RestLock.UI.Views;

public partial class LockScreenWindow : FluentWindow
{
    private readonly System.Windows.Threading.DispatcherTimer? _topmostTimer;
    private readonly bool _isPreviewMode;

    public LockScreenWindow(bool previewMode = false)
    {
        _isPreviewMode = previewMode;
        InitializeComponent();

        if (_isPreviewMode)
        {
            this.Topmost = false;
            return;
        }

        _topmostTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _topmostTimer.Tick += (s, e) =>
        {
            this.Topmost = false;
            this.Topmost = true;
            this.Activate();
            this.Focus();
        };
        
        this.Loaded += (s, e) => _topmostTimer.Start();
        this.Closed += (s, e) => _topmostTimer.Stop();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (_isPreviewMode)
        {
            if (e.Key == Key.Escape)
            {
                this.Close();
                e.Handled = true;
            }
            return;
        }

        // Prevent Alt+F4 from closing the window as a fallback
        if (e.Key == Key.System && e.SystemKey == Key.F4)
        {
            e.Handled = true;
        }
        base.OnPreviewKeyDown(e);
    }
}