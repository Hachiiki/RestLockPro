using System;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using RestLock.Core.Interfaces;
using RestLock.Models;
using RestLock.UI.ViewModels;
using Wpf.Ui.Controls;

namespace RestLock.UI.Services;

public class TrayIconManager : IDisposable
{
    private NotifyIcon? _notifyIcon;
    private readonly IServiceProvider _serviceProvider;
    private readonly IScheduler _scheduler;

    public TrayIconManager(IServiceProvider serviceProvider, IScheduler scheduler)
    {
        _serviceProvider = serviceProvider;
        _scheduler = scheduler;
    }

    public void Initialize()
    {
        var components = new System.ComponentModel.Container();

        _notifyIcon = new NotifyIcon(components)
        {
            // Load the embedded app.ico from the assembly's resources (set via
            // <ApplicationIcon>Assets\app.ico</ApplicationIcon> in RestLock.UI.csproj).
            // Falls back to SystemIcons.Shield if the embedded icon is missing.
            Icon = LoadEmbeddedAppIcon() ?? SystemIcons.Shield,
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

    /// <summary>
    /// Loads the app icon from the running EXE's Win32 resources.
    /// This works because <c>&lt;ApplicationIcon&gt;Assets\app.ico&lt;/ApplicationIcon&gt;</c>
    /// in RestLock.UI.csproj embeds the .ico into the EXE's resource section.
    /// Returns null if extraction fails (caller falls back to a system icon).
    /// </summary>
    private static Icon? LoadEmbeddedAppIcon()
    {
        try
        {
            // Environment.ProcessPath is the path to the current exe (.NET 6+).
            // Icon.ExtractAssociatedIcon reads the Win32 icon resource embedded
            // by <ApplicationIcon> — returns a 32x32 icon suitable for the tray.
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath)) return null;

            return Icon.ExtractAssociatedIcon(exePath);
        }
        catch
        {
            // Best effort — never crash the tray icon over an icon load failure.
            return null;
        }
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
            // Disable if weekly limit reached
            if (settings.WeeklyPausesUsed >= 2) pauseItem.IsEnabled = false;

            // v1.1.1: Disable pause once the 5-minute warning (SecondWarning)
            // has fired. Once you're within 5 minutes of lock, it's too late
            // to pause — the user should wrap up and prepare for the lock.
            if (_scheduler.CurrentWarningLevel >= WarningLevel.SecondWarning)
            {
                pauseItem.IsEnabled = false;
                pauseItem.Header += " (locked)";
            }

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

            menu.Items.Add(new Separator());

            // 3. Quit Item — DEBUG ONLY.
            // In Release builds, there is intentionally NO "Quit" option in the
            // tray menu. This is by design: RestLock is meant to enforce rest
            // schedules, and a "Quit" button would let users bypass the lock.
            // End users can still exit via:
            //   - Uninstalling the app (the installer taskkills both processes)
            //   - Killing both RestLock.UI.exe AND RestLock.Watchdog.exe in
            //     Task Manager within 2 seconds (before the watchdog respawns)
            // Developers get the Quit item in Debug builds for easy testing.
            var quitItem = new System.Windows.Controls.MenuItem
            {
                Header = "Quit (Debug)",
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
#endif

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