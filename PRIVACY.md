# RestLock Privacy Policy

**Last updated: July 19, 2026**

RestLock is a Windows desktop application that helps you manage rest periods by
locking your screen on a schedule. This policy explains what data the app
collects, where it's stored, and who it's shared with.

## TL;DR

- **No personal data is collected.** RestLock does not ask for your name, email,
  location, or any identifying information.
- **All your settings, schedules, and lock session history stay on your PC** in
  a local SQLite database at `%LOCALAPPDATA%\RestLock\restlock.db`.
- **Crash reports are sent to Sentry** so we can fix bugs. These contain
  exception details, stack traces, and basic environment info (OS version, app
  version) — but no personal information.
- **An update check contacts GitHub** once per app launch (3 seconds after
  startup) to see if a newer version is available. Your IP address is visible
  to GitHub during this request, same as visiting any website.

## Data stored locally on your PC

All of this data lives in `%LOCALAPPDATA%\RestLock\` and never leaves your
machine unless you explicitly choose to share it (e.g., by sending us the
crash log file):

| File | Purpose | Contains |
|---|---|---|
| `restlock.db` | SQLite database | Schedule, settings, lock session history |
| `crash.log` | Local crash log (rotated, max 2 MB) | Exception messages + stack traces |
| `crash.log.1` | Rotated archive of crash.log | Same as above (older entries) |
| `sentry.dsn` | Optional — only if you create it manually | Sentry project URL |
| `compat-warning-dismissed.flag` | Empty flag file | Marks that you dismissed the Windows compatibility warning |
| `clean-exit.flag` | Empty flag file (transient) | Used by the watchdog to detect clean vs. forced shutdown |

To delete all local data: uninstall RestLock, then delete the
`%LOCALAPPDATA%\RestLock\` folder.

## Data sent to Sentry (crash reporting)

When RestLock crashes or hits an unhandled exception, the following information
is sent to our Sentry project (`sentry.io`):

- **Exception type and message** (e.g., `System.NullReferenceException: Object
  reference not set...`)
- **Stack trace** (the call chain that led to the crash, including file names
  and line numbers from the source code)
- **App version** (e.g., `1.0.0`) — tagged as `release`
- **OS info** (e.g., "Windows 11 build 22631") — Sentry auto-detects this
- **Timestamp** of the crash
- **Last 8 KB of `crash.log`** — sent as an "extra" attachment (Sentry 6.x
  may attach this automatically; if not, the local file is still available)

**What is NOT sent:**
- Your name, email, or any account information (we don't have accounts)
- Your IP address (Sentry's `SendDefaultPii` is set to `false`)
- Your machine name
- The contents of your `restlock.db` database
- Your schedule settings
- Any documents or files on your PC
- Browsing history, clipboard contents, or keystrokes

**How to disable Sentry crash reporting:**
Set the `SENTRY_DSN` environment variable to the literal string `disabled`:

```cmd
setx SENTRY_DSN "disabled"
```

Then restart RestLock. Crash reports will only be written to the local
`crash.log` file and will not be sent anywhere.

## Data sent to GitHub (update check)

Three seconds after RestLock starts, it makes an HTTPS request to:

```
https://api.github.com/repos/Hachiiki/RestLockPro/releases/latest
```

This request includes:
- `User-Agent: RestLock-App` HTTP header
- Your IP address (visible to GitHub, same as visiting any website)
- Standard request metadata (TLS handshake, etc.)

GitHub responds with the latest release tag (e.g., `v1.0.0`). If the remote
version is newer than your installed version, RestLock shows a notification
window with a link to the release page. **RestLock does not auto-download or
auto-install updates** — you have to click the link and install manually.

**How to disable the update check:**
Currently there is no in-app toggle. To disable, you would need to modify the
source code (remove the call to `RunUpdateCheckAsync()` in `App.xaml.cs`).
A toggle in Settings is planned for v1.1.

## Third-party services

| Service | Purpose | Their privacy policy |
|---|---|---|
| Sentry | Crash reporting | https://sentry.io/legal/privacy/ |
| GitHub API | Update check | https://docs.github.com/en/site-policy/privacy-policies/github-privacy-statement |

RestLock does **not** integrate with any advertising, analytics, or tracking
services. No Google Analytics, no Adobe Analytics, no Microsoft App Center, no
Application Insights.

## Open-source

RestLock's source code is open and available at
https://github.com/Hachiiki/RestLockPro. You can audit the data collection
yourself by reviewing:

- `src/RestLock.UI/Services/SentryInitializer.cs` — Sentry initialization
- `src/RestLock.UI/Services/AutoUpdateService.cs` — GitHub update check
- `src/RestLock.UI/App.xaml.cs` — exception handlers that call Sentry
- `src/RestLock.Storage/` — all SQLite database access

## Children's privacy

RestLock is not directed at children under 13. We do not knowingly collect
personal information from children. If you believe a child has provided us
personal information, please open an issue on GitHub and we will delete it.

## Changes to this policy

If we change this privacy policy, we'll update the "Last updated" date at the
top of this file and commit the change to the GitHub repository. For material
changes (e.g., adding new data collection), we'll also surface a notification
in the app on next launch.

## Contact

If you have questions about this privacy policy or your data, please open an
issue at https://github.com/Hachiiki/RestLockPro/issues.

## License

This privacy policy document is licensed under CC0 1.0 Universal (Public
Domain Dedication). You're free to copy, modify, and reuse it for your own
projects without attribution.
