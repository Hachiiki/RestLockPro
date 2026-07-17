using System.Windows;
using System.Windows.Interop;

namespace RestLock.UI.Views;

public partial class UpdateNotificationWindow : Wpf.Ui.Controls.FluentWindow
{
    public UpdateNotificationWindow()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Position window at bottom-right corner of the primary screen
        var screen = System.Windows.SystemParameters.WorkArea;
        this.Left = screen.Right - this.Width - 16;
        this.Top = screen.Bottom - this.Height - 16;
    }
}
