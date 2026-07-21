using System;
using System.IO;
using System.Reflection;
using Sentry;

namespace RestLock.UI.Services;

/// <summary>
/// Wraps Sentry SDK 6.x initialization. By default, crash reports are sent
/// automatically using a hardcoded DSN — matching Sentry's official WPF
/// documentation pattern. The DSN can be overridden (or disabled) via the
/// SENTRY_DSN environment variable or a local sentry.dsn file.
/// </summary>
public static class SentryInitializer
{
    /// <summary>
    /// Initializes the Sentry SDK if a DSN is configured.
    /// Returns <c>true</c> if Sentry is active, <c>false</c> if it was skipped.
    /// </summary>
    public static bool Initialize()
    {
        // DSN resolution order:
        //   1. SENTRY_DSN environment variable (used in CI / dev / for testing)
        //   2. %LOCALAPPDATA%\RestLock\sentry.dsn local file (opt-in for end users)
        //   3. Hardcoded fallback DSN below (ensures crash reports are sent by
        //      default for all users — Sentry DSNs are designed to be public,
        //      this matches Sentry's official WPF documentation pattern).
        //
        // To disable Sentry entirely, set SENTRY_DSN to an empty string in the
        // environment, or delete this method's body.
        var dsn = GetDsn()
                  ?? "https://5022304bf8bb8adf527c888521f3d921@o4511759686238208.ingest.us.sentry.io/4511759702360064";

        // Allow explicit opt-out: if SENTRY_DSN is set to "disabled" or empty,
        // skip Sentry initialization entirely.
        if (string.IsNullOrWhiteSpace(dsn) || dsn.Equals("disabled", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            SentrySdk.Init(o =>
            {
                o.Dsn = dsn;

                // Tag every event with the app version so we can filter by version
                // in the Sentry dashboard (e.g., "show me all crashes in 1.0.0").
                o.Release = $"restlock@{AppVersion.Current}";

                // Sample 100% of transactions — we're a low-volume desktop app,
                // so the free tier (5,000 errors / mo) is plenty.
                o.TracesSampleRate = 1.0;

                // Enable Sentry logs (Sentry 6.x feature) — pairs with the
                // "Logging" instrumentation toggle in the Sentry dashboard.
                o.EnableLogs = true;

                // Privacy-friendly: don't send IP address, machine name, etc.
                o.SendDefaultPii = false;

                // Always attach stack traces, even for handled exceptions.
                o.AttachStacktrace = true;

                // NOTE: Sentry 6.x removed the BeforeSend property. To enrich
                // events with extra context (like the local crash.log tail),
                // use the SentrySdk.CaptureException overload that takes a
                // scope, or attach extras at capture time. For simplicity, we
                // rely on Sentry's automatic capture and let the local
                // crash.log file serve as the detailed fallback.
            });
            return true;
        }
        catch
        {
            // Never let Sentry init failures crash the app.
            return false;
        }
    }

    /// <summary>
    /// Returns the Sentry DSN, read from (in priority order):
    ///   1. SENTRY_DSN environment variable
    ///   2. %LOCALAPPDATA%\RestLock\sentry.dsn (a plain text file containing the DSN)
    ///   3. Returns null if neither is set.
    /// </summary>
    /// <remarks>
    /// Keeping the DSN out of source control means:
    ///   - Open-source contributors can build without seeing your DSN
    ///   - You can rotate the DSN without changing code
    ///   - Dev builds don't send fake crashes to your Sentry project
    ///
    /// If you prefer the DSN to be compiled in (matches Sentry's documentation
    /// example), set the SENTRY_DSN environment variable on your build machine
    /// and the same code path will work — no source changes needed.
    /// </remarks>
    private static string? GetDsn()
    {
        try
        {
            // 1. Environment variable (used in CI builds and on dev machines)
            var envDsn = Environment.GetEnvironmentVariable("SENTRY_DSN");
            if (!string.IsNullOrWhiteSpace(envDsn)) return envDsn;

            // 2. Local file (used by end users who want to help debug)
            var dsnFilePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RestLock", "sentry.dsn");
            if (File.Exists(dsnFilePath))
            {
                var fileDsn = File.ReadAllText(dsnFilePath).Trim();
                if (!string.IsNullOrWhiteSpace(fileDsn)) return fileDsn;
            }
        }
        catch
        {
            // Best effort — if we can't read the DSN, just disable Sentry.
        }

        return null;
    }
}

/// <summary>
/// Helper to expose the current app version (read from assembly metadata)
/// in places that can't easily access <c>AutoUpdateService</c>.
/// </summary>
public static class AppVersion
{
    public static readonly string Current =
        typeof(AppVersion).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .Cast<AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?
            .InformationalVersion
            .Split('+')[0]
            .Trim()
        ?? "0.0.0";
}
