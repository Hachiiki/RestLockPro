using System;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using RestLock.UI.ViewModels;
using RestLock.UI.Views;

namespace RestLock.UI.Services;

public static class AutoUpdateService
{
    private const string GitHubApiUrl = "https://api.github.com/repos/Hachiiki/RestLockPro/releases/latest";

    /// <summary>
    /// The current app version, read from the <c>AssemblyInformationalVersion</c>
    /// attribute on this assembly. That attribute is populated by the SDK from
    /// the <c>&lt;Version&gt;</c> property in <c>RestLock.UI.csproj</c> — so
    /// updating the version is now a single-line change in the csproj instead
    /// of needing to remember to update this constant too.
    ///
    /// Falls back to "0.0.0" if the attribute is missing (shouldn't happen
    /// in normal builds, but defensive).
    /// </summary>
    private static readonly string CurrentVersion =
        typeof(AutoUpdateService).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion
            .Split('+')[0]  // strip build metadata if present (e.g. "1.0.0+abc123" -> "1.0.0")
            .Trim()
        ?? "0.0.0";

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
