using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using RestLock.UI.ViewModels;

namespace RestLock.UI.Services;

public class TrayIconManager : IDisposable
{
    private NotifyIcon? _notifyIcon;
    private readonly IServiceProvider _serviceProvider;

    public TrayIconManager(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public void Initialize()
    {
        var components = new System.ComponentModel.Container();
        
        var contextMenu = new ContextMenuStrip();
        var settingsItem = new ToolStripMenuItem("Configuration");
        settingsItem.Click += (s, e) => OpenSettings();
        contextMenu.Items.Add(settingsItem);

#if DEBUG
        contextMenu.Items.Add(new ToolStripSeparator());

        var previewMenu = new ToolStripMenuItem("Preview");
        var previewLockScreen = new ToolStripMenuItem("Lock Screen");
        previewLockScreen.Click += (s, e) => OpenPreviewDashboard();
        previewMenu.DropDownItems.Add(previewLockScreen);
        contextMenu.Items.Add(previewMenu);
#endif

        _notifyIcon = new NotifyIcon(components)
        {
            Icon = SystemIcons.Shield,
            Text = "RestLock - Monitoring Schedule",
            Visible = true,
            ContextMenuStrip = contextMenu
        };
        
        _notifyIcon.DoubleClick += (s, e) => OpenSettings();
    }

    private void OpenSettings()
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            foreach (System.Windows.Window window in System.Windows.Application.Current.Windows)
            {
                if (window is RestLock.UI.Views.SettingsWindow existingWindow)
                {
                    existingWindow.Activate();
                    if (existingWindow.WindowState == System.Windows.WindowState.Minimized)
                    {
                        existingWindow.WindowState = System.Windows.WindowState.Normal;
                    }
                    return;
                }
            }

            var vm = _serviceProvider.GetRequiredService<SettingsViewModel>();
            var newWindow = new RestLock.UI.Views.SettingsWindow { DataContext = vm };
            vm.RequestClose = () => newWindow.Close();
            newWindow.Show();
        });
    }

    private void OpenPreviewDashboard()
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            foreach (System.Windows.Window window in System.Windows.Application.Current.Windows)
            {
                if (window is RestLock.UI.Views.PreviewDashboardWindow existingDashboard)
                {
                    existingDashboard.Activate();
                    return;
                }
            }

            var vm = new PreviewDashboardViewModel(_serviceProvider);
            var dashboard = new RestLock.UI.Views.PreviewDashboardWindow { DataContext = vm };
            dashboard.Show();
        });
    }

    public void Dispose()
    {
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
    }
}
