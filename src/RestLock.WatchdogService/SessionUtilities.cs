using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RestLock.WatchdogService;

/// <summary>
/// P/Invoke wrappers for launching a process in the active user's session
/// from a Windows Service (which runs in Session 0 as SYSTEM).
///
/// A service cannot simply call Process.Start() — the process would start in
/// Session 0 (no UI). To launch RestLock.UI.exe in the user's desktop session,
/// we need to:
///   1. Get the active console session ID (WTSGetActiveConsoleSessionId)
///   2. Query the user's access token for that session (WTSQueryUserToken)
///   3. Create the process with that token (CreateProcessAsUser)
///
/// This is the standard pattern documented in:
/// https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessasuserw
/// </summary>
internal static class SessionUtilities
{
    [DllImport("kernel32.dll")]
    public static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("wtsapi32.dll", SetLastError = true)]
    public static extern bool WTSQueryUserToken(uint sessionId, out IntPtr token);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern bool CreateProcessAsUserW(
        IntPtr hToken,
        string? lpApplicationName,
        string lpCommandLine,
        IntPtr lpProcessAttributes,
        IntPtr lpThreadAttributes,
        bool bInheritHandles,
        uint dwCreationFlags,
        IntPtr lpEnvironment,
        string? lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("userenv.dll", SetLastError = true)]
    public static extern bool CreateEnvironmentBlock(out IntPtr lpEnvironment, IntPtr hToken, bool bInherit);

    [DllImport("userenv.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DestroyEnvironmentBlock(IntPtr lpEnvironment);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool CloseHandle(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct STARTUPINFO
    {
        public int cb;
        public string lpReserved;
        public string lpDesktop;
        public string lpTitle;
        public uint dwX;
        public uint dwY;
        public uint dwXSize;
        public uint dwYSize;
        public uint dwXCountChars;
        public uint dwYCountChars;
        public uint dwFillAttribute;
        public uint dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput;
        public IntPtr hStdOutput;
        public IntPtr hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_INFORMATION
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public uint dwProcessId;
        public uint dwThreadId;
    }

    private const uint NORMAL_PRIORITY_CLASS = 0x0020;
    private const uint CREATE_UNICODE_ENVIRONMENT = 0x0400;
    private const uint DETACHED_PROCESS = 0x00000008;

    /// <summary>
    /// Returns the session ID of the physically-attached console user, or
    /// 0xFFFFFFFF if no user is logged in (e.g., at the lock screen before
    /// logon, or via RDP only).
    /// </summary>
    public static uint GetActiveConsoleSessionId()
    {
        return WTSGetActiveConsoleSessionId();
    }

    /// <summary>
    /// Launches the specified executable in the active user's desktop session.
    /// Returns true if the process was created successfully, false otherwise.
    ///
    /// This is the ONLY way to start a GUI process from a Windows Service
    /// (Session 0) such that it appears on the user's desktop.
    /// </summary>
    public static bool LaunchProcessInActiveSession(string exePath)
    {
        var sessionId = WTSGetActiveConsoleSessionId();
        if (sessionId == 0xFFFFFFFF)
        {
            // No active console session — no user logged in at the physical console.
            return false;
        }

        if (!WTSQueryUserToken(sessionId, out var userToken))
        {
            // Token query failed — the session might be a service session or RDP.
            return false;
        }

        try
        {
            // Create the environment block for the user — without this, the
            // launched process won't have the right environment variables
            // (PATH, USERPROFILE, etc.) and may fail to find config files.
            IntPtr envBlock = IntPtr.Zero;
            bool createdEnv = CreateEnvironmentBlock(out envBlock, userToken, false);

            try
            {
                var si = new STARTUPINFO
                {
                    cb = Marshal.SizeOf<STARTUPINFO>(),
                    lpDesktop = @"winsta0\default"
                };

                // Quote the path in case it contains spaces.
                var cmdLine = $"\"{exePath}\"";

                uint creationFlags = NORMAL_PRIORITY_CLASS | DETACHED_PROCESS;
                if (createdEnv && envBlock != IntPtr.Zero)
                    creationFlags |= CREATE_UNICODE_ENVIRONMENT;

                var success = CreateProcessAsUserW(
                    userToken,
                    null,                   // lpApplicationName — use lpCommandLine instead
                    cmdLine,                // full command line
                    IntPtr.Zero,            // default process security
                    IntPtr.Zero,            // default thread security
                    false,                  // don't inherit handles
                    creationFlags,
                    envBlock,               // user's environment block (or IntPtr.Zero)
                    null,                   // inherit current directory
                    ref si,
                    out var pi);

                if (success)
                {
                    // Close the process and thread handles — we don't need them.
                    // The process will continue running independently.
                    if (pi.hProcess != IntPtr.Zero) CloseHandle(pi.hProcess);
                    if (pi.hThread != IntPtr.Zero) CloseHandle(pi.hThread);
                }

                return success;
            }
            finally
            {
                if (createdEnv && envBlock != IntPtr.Zero)
                    DestroyEnvironmentBlock(envBlock);
            }
        }
        finally
        {
            CloseHandle(userToken);
        }
    }
}
