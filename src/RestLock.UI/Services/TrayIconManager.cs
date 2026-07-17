using System;
using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using RestLock.UI.ViewModels;
using Wpf.Ui.Controls;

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
        
        _notifyIcon = new NotifyIcon(components)
        {
            Icon = SystemIcons.Shield, // Consider replacing with your own .ico file
            Text = "RestLock - Monitoring Schedule",
            Visible = true
        };
        
        _notifyIcon.DoubleClick += (s, e) => OpenSettings();
        
        _notifyIcon.MouseUp += (s, e) =>
        {
            if (e.Button == MouseButtons.Right)
            {
                ShowModernContextMenu();
            }
        };
    }

    private void ShowModernContextMenu()
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            var menu = new System.Windows.Controls.ContextMenu
            {
                Style = (Style)System.Windows.Application.Current.FindResource(typeof(System.Windows.Controls.ContextMenu))
            };

            // 1. Configuration Item
            var configItem = new System.Windows.Controls.MenuItem 
            { 
                Header = "Configuration", 
                Icon = new SymbolIcon { Symbol = SymbolRegular.Settings24 } 
            };
            configItem.Click += (s, e) => OpenSettings();
            menu.Items.Add(configItem);

            var settingsRepo = _serviceProvider.GetRequiredService<RestLock.Core.Interfaces.ISettingsRepository>();
            var settings = settingsRepo.LoadSettings();

            // 2. Pause Item
            var pauseItem = new System.Windows.Controls.MenuItem 
            { 
                Header = $"Pause for 2 Hours ({settings.WeeklyPausesUsed}/2 used)", 
                Icon = new SymbolIcon { Symbol = SymbolRegular.Pause24 } 
            };
            if (settings.WeeklyPausesUsed >= 2) pauseItem.IsEnabled = false;
            pauseItem.Click += (s, e) =>
            {
                settings.PausedUntil = DateTime.Now.AddHours(2);
                settings.WeeklyPausesUsed++;
                settingsRepo.SaveSettings(settings);
            };
            menu.Items.Add(pauseItem);

#if DEBUG
            menu.Items.Add(new Separator());

            // 2. Preview Dashboard Item
            var previewItem = new System.Windows.Controls.MenuItem 
            { 
                Header = "Preview Dashboard", 
                Icon = new SymbolIcon { Symbol = SymbolRegular.Eye24 } 
            };
            previewItem.Click += (s, e) => OpenPreviewDashboard();
            menu.Items.Add(previewItem);
#endif

            menu.Items.Add(new Separator());

            // 3. Quit Item
            var quitItem = new System.Windows.Controls.MenuItem 
            { 
                Header = "Quit", 
                Icon = new SymbolIcon 
                { 
                    Symbol = SymbolRegular.Dismiss24, 
                    Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 82, 82))
                } 
            };
            quitItem.Click += (s, e) =>
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    System.Windows.Application.Current.Shutdown();
                });
            };
            menu.Items.Add(quitItem);

            // Display the menu at the current mouse position
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
        });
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
                    if (existingWindow.WindowState == WindowState.Minimized)
                    {
                        existingWindow.WindowState = WindowState.Normal;
                    }
                    return;
                }
            }

            var vm = _serviceProvider.GetRequiredService<SettingsViewModel>();
            var newWindow = new RestLock.UI.Views.SettingsWindow(vm);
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

    public void UpdateTooltip(string text)
    {
        if (_notifyIcon != null)
        {
            // WinForms NotifyIcon Text is limited to 63 chars
            _notifyIcon.Text = text.Length > 63 ? text.Substring(0, 63) : text;
        }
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