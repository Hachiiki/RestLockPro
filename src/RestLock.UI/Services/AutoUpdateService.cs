using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using RestLock.UI.ViewModels;
using RestLock.UI.Views;

namespace RestLock.UI.Services;

public static class AutoUpdateService
{
    private const string GitHubApiUrl = "https://api.github.com/repos/Hachiiki/RestLockPro/releases/latest";
    private const string CurrentVersion = "1.0.0";

    public static async Task CheckForUpdatesAsync()
    {
        try
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("User-Agent", "RestLock-App");
            client.Timeout = TimeSpan.FromSeconds(10);

            var response = await client.GetStringAsync(GitHubApiUrl);
            using var doc = JsonDocument.Parse(response);

            if (!doc.RootElement.TryGetProperty("tag_name", out var tagEl)) return;
            string remoteTag = tagEl.GetString() ?? string.Empty;
            
            // Normalize: strip leading 'v' prefix
            string remoteVersion = remoteTag.TrimStart('v');
            
            string? htmlUrl = doc.RootElement.TryGetProperty("html_url", out var urlEl)
                ? urlEl.GetString()
                : GitHubApiUrl;

            if (!IsNewerVersion(remoteVersion, CurrentVersion)) return;

            // Show notification on UI thread
            Application.Current.Dispatcher.Invoke(() =>
            {
                var vm = new UpdateNotificationViewModel(remoteVersion, CurrentVersion, htmlUrl ?? "");
                var window = new UpdateNotificationWindow { DataContext = vm };
                vm.RequestClose = () => window.Close();
                window.Show();
            });
        }
        catch
        {
            // Silently ignore network errors — never crash the app for an update check
        }
    }

    private static bool IsNewerVersion(string remote, string local)
    {
        if (Version.TryParse(remote, out var rv) && Version.TryParse(local, out var lv))
            return rv > lv;
        return false;
    }
}
