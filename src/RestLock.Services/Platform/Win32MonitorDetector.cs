using RestLock.Services.Interfaces;
using System.Runtime.InteropServices;
using System.Windows;

namespace RestLock.Services.Platform;

public class Win32MonitorDetector : IMonitorDetector
{
    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("User32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("Shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    private const int MDT_EFFECTIVE_DPI = 0;

    public IEnumerable<Rect> GetAllMonitors()
    {
        return System.Windows.Forms.Screen.AllScreens.Select(s =>
        {
            var dpi = GetScreenDpi(s);
            double scaleX = 96.0 / dpi.dpiX;
            double scaleY = 96.0 / dpi.dpiY;

            return new Rect(
                s.Bounds.Left * scaleX,
                s.Bounds.Top * scaleY,
                s.Bounds.Width * scaleX,
                s.Bounds.Height * scaleY);
        });
    }

    private static (uint dpiX, uint dpiY) GetScreenDpi(System.Windows.Forms.Screen screen)
    {
        try
        {
            var pt = new POINT { X = screen.Bounds.Left + 1, Y = screen.Bounds.Top + 1 };
            var hMonitor = MonitorFromPoint(pt, 2);
            if (GetDpiForMonitor(hMonitor, MDT_EFFECTIVE_DPI, out uint dpiX, out uint dpiY) == 0)
                return (dpiX, dpiY);
        }
        catch
        {
        }
        return (96, 96);
    }
}
