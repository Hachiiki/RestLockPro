using System;
using System.IO;

namespace RestLock.UI.Services;

/// <summary>
/// Detects whether the current Windows version is compatible with RestLock's
/// design assumptions (Windows 11 Fluent Design, Mica backdrops, etc.) and
/// remembers whether the user has dismissed the compatibility warning.
/// </summary>
///
/// <remarks>
/// <para><b>Detection rules</b></para>
/// <list type="bullet">
///   <item><b>Windows 11</b> (build ≥ 22000): full support — no warning.</item>
///   <item><b>Windows 10</b> (build 10240–21999): partial support — Mica may not
///   work, but the app functions. Show a soft warning once.</item>
///   <item><b>Below Windows 10</b>: unsupported — show a hard warning. The app
///   will likely still launch but may have visual or functional issues.</item>
/// </list>
///
/// <para><b>"Don't show again" persistence</b></para>
/// <para>
/// To avoid requiring a schema migration for a new AppSettings field, we use a
/// flag file at <c>%LOCALAPPDATA%\RestLock\compat-warning-dismissed.flag</c>.
/// If the file exists, the warning is suppressed. The user can re-enable it by
/// deleting the file.
/// </para>
/// </remarks>
public static class CompatibilityChecker
{
    /// <summary>
    /// Minimum Windows build number for full Windows 11 support.
    /// Build 22000 = the first Windows 11 release (21H2).
    /// </summary>
    private const int Windows11MinBuild = 22000;

    /// <summary>
    /// Minimum Windows build number for Windows 10 support.
    /// Build 10240 = the first Windows 10 release (1507).
    /// </summary>
    private const int Windows10MinBuild = 10240;

    private static readonly string DismissedFlagPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RestLock", "compat-warning-dismissed.flag");

    /// <summary>
    /// Classifies the current OS into a compatibility tier.
    /// </summary>
    public enum CompatibilityTier
    {
        /// <summary>Windows 11 or later — all features supported.</summary>
        FullySupported,

        /// <summary>Windows 10 — app works but Mica/Fluent may be missing.</summary>
        PartiallySupported,

        /// <summary>Below Windows 10 — unsupported, may have major issues.</summary>
        Unsupported
    }

    /// <summary>
    /// Returns the current OS compatibility tier. Safe to call from any thread.
    /// </summary>
    public static CompatibilityTier Detect()
    {
        try
        {
            // Environment.OSVersion returns an OperatingSystem object. The actual
            // Windows version numbers live on its .Version property (a System.Version
            // with Major / Minor / Build / Revision fields).
            //
            // Note: Environment.OSVersion returns accurate values on Windows 10/11
            // ONLY if the app.manifest declares supportedOS for Win10/11. Our
            // app.manifest does this, so we're good.
            var ver = Environment.OSVersion.Version;

            // Windows 11 reports as 10.0.22000.x or higher
            // Windows 10 reports as 10.0.10240.x to 10.0.21999.x
            // Windows 8.1 reports as 6.3.x
            // Windows 8 reports as 6.2.x
            // Windows 7 reports as 6.1.x

            if (ver.Major > 10) return CompatibilityTier.FullySupported; // future-proof
            if (ver.Major < 10) return CompatibilityTier.Unsupported;

            // Major == 10: distinguish Win10 from Win11 by build number
            if (ver.Build >= Windows11MinBuild) return CompatibilityTier.FullySupported;
            if (ver.Build >= Windows10MinBuild) return CompatibilityTier.PartiallySupported;
            return CompatibilityTier.Unsupported;
        }
        catch
        {
            // If OS detection fails for any reason, assume fully supported
            // rather than annoy the user with a spurious warning.
            return CompatibilityTier.FullySupported;
        }
    }

    /// <summary>
    /// Returns a human-readable description of the current OS for display
    /// in the warning dialog. Best-effort — falls back to a generic string.
    /// </summary>
    public static string GetOsFriendlyName()
    {
        try
        {
            var ver = Environment.OSVersion.Version;
            if (ver.Major > 10 || (ver.Major == 10 && ver.Build >= Windows11MinBuild))
                return $"Windows 11 (Build {ver.Build})";
            if (ver.Major == 10 && ver.Build >= Windows10MinBuild)
                return $"Windows 10 (Build {ver.Build})";
            return $"Windows {ver.Major}.{ver.Minor} (Build {ver.Build})";
        }
        catch
        {
            return "Unknown Windows version";
        }
    }

    /// <summary>
    /// True if the user has previously dismissed the compatibility warning
    /// (i.e. the dismissed-flag file exists).
    /// </summary>
    public static bool IsWarningDismissed()
    {
        try { return File.Exists(DismissedFlagPath); }
        catch { return false; }
    }

    /// <summary>
    /// Writes the dismissed-flag file so the warning won't show again.
    /// </summary>
    public static void DismissWarning()
    {
        try
        {
            var dir = Path.GetDirectoryName(DismissedFlagPath);
            if (dir != null && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(DismissedFlagPath, DateTime.Now.ToString("o"));
        }
        catch
        {
            // Best effort — if we can't write the flag, the warning will just
            // show again next launch. Not a critical failure.
        }
    }

    /// <summary>
    /// Removes the dismissed-flag file so the warning can show again.
    /// (Useful if the user upgrades Windows and wants to see if the warning
    /// is gone — or for testing.)
    /// </summary>
    public static void ResetDismissedFlag()
    {
        try
        {
            if (File.Exists(DismissedFlagPath))
                File.Delete(DismissedFlagPath);
        }
        catch
        {
            // Best effort.
        }
    }
}
