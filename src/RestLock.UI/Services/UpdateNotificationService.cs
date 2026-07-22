using CommunityToolkit.Mvvm.ComponentModel;
using RestLock.Core.Interfaces;
using RestLock.UI.ViewModels;
using RestLock.UI.Views;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text.Json;
using System.Threading;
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
    /// Checks GitHub for a newer release, with automatic retry on network failure.
    ///
    /// v1.1.0+: If the network is unavailable when this is called (e.g., the user
    /// just booted their PC and Wi-Fi hasn't connected yet), the method waits
    /// for the network to come up, then retries. This fixes the silent failure
    /// where the update check ran at startup, found no network, and gave up —
    /// leaving the user without update notifications for the entire session.
    ///
    /// Retry schedule:
    ///   • Attempt 1: immediately (after the 3s startup delay from App.xaml.cs)
    ///   • If no network or API fails: wait 30s, retry
    ///   • If still failing: wait 30s, retry
    ///   • Max 6 attempts (total ~3 minutes), then give up silently
    ///
    /// All attempts run on a background thread — the UI is never blocked.
    /// </summary>
    public async Task CheckWithRetryAsync()
    {
        const int maxAttempts = 6;
        const int retryDelaySeconds = 30;

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            DebugLog($"UpdateCheck: attempt {attempt} of {maxAttempts}");

            // Check if the network is available before hitting the API.
            if (!IsNetworkAvailable())
            {
                DebugLog($"UpdateCheck: network not available — waiting {retryDelaySeconds}s before retry");
                await Task.Delay(TimeSpan.FromSeconds(retryDelaySeconds)).ConfigureAwait(false);
                continue;
            }

            // Network is available — try the actual check.
            bool success = await CheckAsync().ConfigureAwait(false);

            if (success)
            {
                DebugLog($"UpdateCheck: attempt {attempt} succeeded — exiting retry loop");
                return;
            }

            // Check failed (network dropped during the call, GitHub returned
            // an error, etc.) — wait and retry.
            if (attempt < maxAttempts)
            {
                DebugLog($"UpdateCheck: attempt {attempt} failed — waiting {retryDelaySeconds}s before retry");
                await Task.Delay(TimeSpan.FromSeconds(retryDelaySeconds)).ConfigureAwait(false);
            }
        }

        DebugLog($"UpdateCheck: all {maxAttempts} attempts failed — giving up");
    }

    /// <summary>
    /// Checks GitHub for a newer release. If found, stores the version + URL
    /// and attempts to show the notification window (suppressed during lock).
    /// Returns true if the check succeeded (regardless of whether an update
    /// was found), false if it failed (network error, parse error, etc.).
    /// </summary>
    public async Task<bool> CheckAsync()
    {
        // DEBUG: Write each step to the crash log so we can see where it fails.
        // Search for these lines in %LOCALAPPDATA%\RestLock\crash.log
        DebugLog("UpdateCheck: starting CheckAsync");
        DebugLog($"UpdateCheck: CurrentVersion = {CurrentVersion}");

        try
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("User-Agent", "RestLock-App");
            client.Timeout = TimeSpan.FromSeconds(10);

            DebugLog($"UpdateCheck: calling GitHub API at {GitHubApiUrl}");
            var response = await client.GetStringAsync(GitHubApiUrl).ConfigureAwait(false);
            DebugLog($"UpdateCheck: got response, length = {response.Length}");

            using var doc = JsonDocument.Parse(response);

            if (!doc.RootElement.TryGetProperty("tag_name", out var tagEl))
            {
                DebugLog("UpdateCheck: NO tag_name found in response — aborting");
                return true; // API call succeeded, but no tag_name — don't retry
            }
            string remoteTag = tagEl.GetString() ?? string.Empty;
            string remoteVersion = remoteTag.TrimStart('v');
            DebugLog($"UpdateCheck: remoteTag = '{remoteTag}', remoteVersion = '{remoteVersion}'");

            string? htmlUrl = doc.RootElement.TryGetProperty("html_url", out var urlEl)
                ? urlEl.GetString()
                : GitHubApiUrl;
            DebugLog($"UpdateCheck: htmlUrl = {htmlUrl}");

            bool isNewer = IsNewerVersion(remoteVersion, CurrentVersion);
            DebugLog($"UpdateCheck: IsNewerVersion('{remoteVersion}', '{CurrentVersion}') = {isNewer}");

            if (!isNewer)
            {
                // No update — clear any previously stored info
                LatestVersion = null;
                DownloadUrl = null;
                DebugLog("UpdateCheck: no update available — clearing stored info");
                return true; // success — don't retry
            }

            // Update is available — store the info (fires PropertyChanged)
            LatestVersion = remoteVersion;
            DownloadUrl = htmlUrl;
            DebugLog($"UpdateCheck: UPDATE AVAILABLE — stored LatestVersion = {LatestVersion}, DownloadUrl = {DownloadUrl}");

            // Try to show the popup (will be suppressed if screen is locked)
            ShowNotificationIfNotLocked();
            DebugLog("UpdateCheck: ShowNotificationIfNotLocked() returned");
            return true;
        }
        catch (Exception ex)
        {
            DebugLog($"UpdateCheck: EXCEPTION — {ex.GetType().Name}: {ex.Message}");
            return false; // failure — caller should retry
        }
        finally
        {
            DebugLog("UpdateCheck: CheckAsync complete");
        }
    }

    /// <summary>
    /// Returns true if the machine has any active network connection
    /// (Ethernet, Wi-Fi, VPN, etc.). Uses NetworkInterface.GetIsNetworkAvailable()
    /// which is fast (no network call) and returns false if all interfaces
    /// are down or disconnected.
    /// </summary>
    private static bool IsNetworkAvailable()
    {
        try
        {
            bool available = NetworkInterface.GetIsNetworkAvailable();
            DebugLog($"UpdateCheck: IsNetworkAvailable() = {available}");
            return available;
        }
        catch (Exception ex)
        {
            DebugLog($"UpdateCheck: IsNetworkAvailable() threw {ex.GetType().Name} — assuming true");
            return true; // err on the side of trying the API call
        }
    }

    /// <summary>
    /// Writes a line to the crash log for debugging. Remove this method once
    /// the update notification issue is resolved.
    /// </summary>
    private static void DebugLog(string message)
    {
        try
        {
            var logPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RestLock", "crash.log");
            var dir = Path.GetDirectoryName(logPath);
            if (dir != null && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}\n");
        }
        catch { }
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
