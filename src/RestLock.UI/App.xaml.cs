using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RestLock.Core.Interfaces;
using RestLock.Infrastructure.DependencyInjection;
using RestLock.Infrastructure.Logging;
using RestLock.Storage;
using RestLock.UI.ViewModels;
using RestLock.Services.Interfaces;
using System.Windows;
using System.Threading;

namespace RestLock.UI;

public partial class App : Application
{
    private IHost? _host;
    private static Mutex? _mutex;

    protected override async void OnStartup(StartupEventArgs e)
    {
        // Global exception handlers to prevent silent crashes
        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            var ex = args.ExceptionObject as Exception;
            System.IO.File.AppendAllText(
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RestLock", "crash.log"),
                $"[{DateTime.Now}] FATAL: {ex?.Message}\n{ex?.StackTrace}\n\n");
        };
        this.DispatcherUnhandledException += (s, args) =>
        {
            System.IO.File.AppendAllText(
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RestLock", "crash.log"),
                $"[{DateTime.Now}] UI ERROR: {args.Exception.Message}\n{args.Exception.StackTrace}\n\n");
            args.Handled = true; // Prevent crash
        };

        const string appName = "RestLock_SingleInstance_Mutex";
        bool createdNew;
        _mutex = new Mutex(true, appName, out createdNew);

        if (!createdNew)
        {
            // Another instance is already running
            Application.Current.Shutdown();
            return;
        }

        string dbConnectionString = DatabaseInitializer.InitializeDatabase();

        _host = Host.CreateDefaultBuilder(e.Args)
            .UseRestLockLogging()
            .ConfigureServices((context, services) =>
            {
                services.AddRestLockServices(dbConnectionString);
                services.AddSingleton<MainViewModel>();
                services.AddTransient<SettingsViewModel>();
                services.AddTransient<OnboardingViewModel>();
                services.AddSingleton<RestLock.UI.Services.TrayIconManager>();
            })
            .Build();

        await _host.StartAsync();

        // Register startup if not already registered (first run)
        var startupRegistrar = _host.Services.GetRequiredService<IStartupRegistrar>();
        if (!startupRegistrar.IsStartupEnabled())
        {
            startupRegistrar.EnableStartup();
        }

        var settingsRepo = _host.Services.GetRequiredService<ISettingsRepository>();
        var settings = settingsRepo.LoadSettings();

        // Initialize Tray Icon
        var trayIconManager = _host.Services.GetRequiredService<RestLock.UI.Services.TrayIconManager>();
        trayIconManager.Initialize();

        if (!settings.IsConfigured)
        {
            var vm = _host.Services.GetRequiredService<OnboardingViewModel>();
            var window = new RestLock.UI.Views.OnboardingWindow(vm);
            vm.RequestClose = () => window.Close();
            window.Show();
        }
        else
        {
            var mainViewModel = _host.Services.GetRequiredService<MainViewModel>();
            mainViewModel.HandleStartup();

            var scheduler = _host.Services.GetRequiredService<IScheduler>();
            _ = scheduler.StartAsync();

            // Auto-update check (fire-and-forget, 3s delay to not slow startup)
            _ = Task.Delay(3000).ContinueWith(_ => RestLock.UI.Services.AutoUpdateService.CheckForUpdatesAsync());
        }

        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host != null)
        {
            var scheduler = _host.Services.GetRequiredService<IScheduler>();
            scheduler.Stop();
            
            await _host.StopAsync();
            _host.Dispose();
        }

        _mutex?.ReleaseMutex();
        base.OnExit(e);
    }
}
