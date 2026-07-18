using RestLock.Services.Interfaces;
using System.Runtime.InteropServices;

namespace RestLock.Services.Platform;

public sealed class LowLevelKeyboardHook : IKeyboardInterceptor, IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    
    // Virtual key codes
    private const int VK_TAB = 0x09;
    private const int VK_ESCAPE = 0x1B;
    private const int VK_LWIN = 0x5B;
    private const int VK_RWIN = 0x5C;
    private const int VK_F4 = 0x73;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private const int VK_CONTROL = 0x11;
    private const int VK_SHIFT = 0x10;

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private IntPtr _hookId = IntPtr.Zero;
    private readonly LowLevelKeyboardProc _proc;

    public LowLevelKeyboardHook()
    {
        _proc = HookCallback;
    }

    public void StartBlocking()
    {
        if (_hookId == IntPtr.Zero)
        {
            // Passing null! (IntPtr.Zero in some P/Invoke signatures) to GetModuleHandle
            // returns the handle of the current module — the canonical form for
            // SetWindowsHookEx WH_KEYBOARD_LL. We don't need to query
            // Process.GetCurrentProcess().MainModule, which throws Win32Exception
            // on 32-bit/64-bit access mismatches and InvalidOperationException if the
            // process has already exited.
            //
            // Reference: https://learn.microsoft.com/windows/win32/api/libloaderapi/nf-libloaderapi-getmodulehandlew
            //            "If this parameter is NULL, GetModuleHandle returns a handle to the file used to create the calling process (.exe file)."
            IntPtr hModule = GetModuleHandle(null!);
            _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, hModule, 0);
        }
    }

    public void StopBlocking()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var hookStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            
            bool ctrlDown = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
            bool shiftDown = (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;

            // Block Win key
            if (hookStruct.vkCode == VK_LWIN || hookStruct.vkCode == VK_RWIN)
                return (IntPtr)1;

            // Block Alt+Tab
            if (hookStruct.vkCode == VK_TAB && (hookStruct.flags & 0x20) != 0)
                return (IntPtr)1;

            // Block Alt+F4
            if (hookStruct.vkCode == VK_F4 && (hookStruct.flags & 0x20) != 0)
                return (IntPtr)1;

            // Block Alt+Escape
            if (hookStruct.vkCode == VK_ESCAPE && (hookStruct.flags & 0x20) != 0)
                return (IntPtr)1;

            // Block Ctrl+Escape (Start Menu)
            if (hookStruct.vkCode == VK_ESCAPE && ctrlDown && !shiftDown)
                return (IntPtr)1;

            // Block Ctrl+Shift+Escape (Task Manager)
            if (hookStruct.vkCode == VK_ESCAPE && ctrlDown && shiftDown)
                return (IntPtr)1;
        }
        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        StopBlocking();
    }
}
