using Microsoft.Win32;
using RestLock.Services.Interfaces;
using System.Diagnostics;

namespace RestLock.Services.Platform;

public class RegistryStartupRegistrar : IStartupRegistrar
{
    private const string RunKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "RestLock";

    public void EnableStartup()
    {
        string? appPath = Process.GetCurrentProcess().MainModule?.FileName;
        if (appPath != null)
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            key?.SetValue(AppName, $"\"{appPath}\"");
        }
    }

    public void DisableStartup()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        key?.DeleteValue(AppName, throwOnMissingValue: false);
    }

    public bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(AppName) != null;
    }
}
