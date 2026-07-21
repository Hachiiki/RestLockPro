using CommunityToolkit.Mvvm.ComponentModel;
using RestLock.Core.Interfaces;
using RestLock.UI.ViewModels;
using RestLock.UI.Views;
using System;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace RestLock.UI.Services;

/// <summary>
/// Injectable singleton service that checks GitHub for newer RestLock releases
/// and manages update notification display.
///
/// Key behaviors (v1.1.0+):
///   • The update check runs 3 seconds after startup (same as before).
///   • If an update is available AND the screen is NOT currently locked, the
///     UpdateNotificationWindow pops up (same as before).
///   • If an update is available BUT the screen IS locked, the window is
///     suppressed — the user would see it behind the lock screen anyway.
///     Instead, the Settings window shows a banner so the user can download
///     the update at their convenience.
///   • After the screen unlocks, ShowNotificationIfNotLocked() is called
///     again from MainViewModel.OnUnlockTriggered — so the user gets the
///     popup if they missed it during lock.
/// </summary>
public partial class UpdateNotificationService : ObservableObject
{
    private const string GitHubApiUrl = "https://api.github.com/repos/Hachiiki/RestLockPro/releases/latest";

    private readonly ILockStateManager _lockStateManager;

    /// <summary>
    /// The current app version, read from AssemblyInformationalVersion.
    /// Same logic as the old AutoUpdateService.CurrentVersion.
    /// </summary>
    private static readonly string CurrentVersion =
        typeof(UpdateNotificationService).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .Cast<AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?
            .InformationalVersion
            .Split('+')[0]
            .Trim()
        ?? "0.0.0";

    /// <summary>
    /// The latest version found on GitHub, or null if no update is available
    /// (or if the check hasn't run yet / failed).
    /// </summary>
    [ObservableProperty]
    private string? _latestVersion;

    /// <summary>
    /// The GitHub release URL for the latest version, or null if no update.
    /// </summary>
    [ObservableProperty]
    private string? _downloadUrl;

    /// <summary>
    /// True if LatestVersion is set (i.e., a newer version was found on GitHub).
    /// Bound to the Settings window banner visibility.
    /// </summary>
    public bool IsUpdateAvailable => !string.IsNullOrEmpty(LatestVersion);

    /// <summary>
    /// The current installed version, for display in the Settings banner.
    /// </summary>
    public string InstalledVersion => CurrentVersion;

    public UpdateNotificationService(ILockStateManager lockStateManager)
    {
        _lockStateManager = lockStateManager;
    }

    // When LatestVersion changes, also fire PropertyChanged for IsUpdateAvailable
    // so the Settings banner can react.
    partial void OnLatestVersionChanged(string? value)
    {
        OnPropertyChanged(nameof(IsUpdateAvailable));
    }

    /// <summary>
    /// Checks GitHub for a newer release. If found, stores the version + URL
    /// and attempts to show the notification window (suppressed during lock).
    /// </summary>
    public async Task CheckAsync()
    {
        try
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("User-Agent", "RestLock-App");
            client.Timeout = TimeSpan.FromSeconds(10);

            var response = await client.GetStringAsync(GitHubApiUrl).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(response);

            if (!doc.RootElement.TryGetProperty("tag_name", out var tagEl)) return;
            string remoteTag = tagEl.GetString() ?? string.Empty;
            string remoteVersion = remoteTag.TrimStart('v');

            string? htmlUrl = doc.RootElement.TryGetProperty("html_url", out var urlEl)
                ? urlEl.GetString()
                : GitHubApiUrl;

            if (!IsNewerVersion(remoteVersion, CurrentVersion))
            {
                // No update — clear any previously stored info
                LatestVersion = null;
                DownloadUrl = null;
                return;
            }

            // Update is available — store the info (fires PropertyChanged)
            LatestVersion = remoteVersion;
            DownloadUrl = htmlUrl;

            // Try to show the popup (will be suppressed if screen is locked)
            ShowNotificationIfNotLocked();
        }
        catch
        {
            // Silently ignore network errors — never crash the app for an update check
        }
    }

    /// <summary>
    /// Shows the UpdateNotificationWindow IF an update is available AND the
    /// screen is not currently locked. Called from:
    ///   • CheckAsync() — right after the check completes
    ///   • MainViewModel.OnUnlockTriggered — when the lock screen closes,
    ///     so the user sees the popup they missed during lock
    /// </summary>
    public void ShowNotificationIfNotLocked()
    {
        if (!IsUpdateAvailable) return;

        // Don't show the popup if the screen is locked — it would appear
        // behind the lock screen and be invisible. The Settings banner
        // will still inform the user.
        try
        {
            var state = _lockStateManager.GetCurrentState();
            if (state.IsLocked) return;
        }
        catch
        {
            // If we can't check lock state, err on the side of showing the notification.
        }

        Application.Current?.Dispatcher?.Invoke(() =>
        {
            try
            {
                // Don't stack notification windows — if one is already open, skip.
                foreach (var w in Application.Current.Windows)
                {
                    if (w is UpdateNotificationWindow) return;
                }

                var vm = new UpdateNotificationViewModel(LatestVersion!, CurrentVersion, DownloadUrl ?? "");
                var window = new UpdateNotificationWindow { DataContext = vm };
                vm.RequestClose = () => window.Close();
                window.Show();
            }
            catch { }
        });
    }

    private static bool IsNewerVersion(string remote, string local)
    {
        if (Version.TryParse(remote, out var rv) && Version.TryParse(local, out var lv))
            return rv > lv;
        return false;
    }
}
