using System;
using System.Diagnostics;

namespace RestLock.Watchdog;

class Program
{
    static void Main(string[] args)
    {
        if (args.Length < 1)
            return;

        if (!int.TryParse(args[0], out int mainPid))
            return;

        try
        {
            var mainProcess = Process.GetProcessById(mainPid);
            string mainPath = mainProcess.MainModule?.FileName ?? "RestLock.UI.exe";
            
            // Wait for the main UI process to exit
            mainProcess.WaitForExit();

            // If the main process exits while the watchdog is still running, it means it was forcefully closed (e.g. via Task Manager).
            // A clean unlock will kill the watchdog process first.
            
            // So we restart it immediately!
            Process.Start(new ProcessStartInfo
            {
                FileName = mainPath,
                UseShellExecute = true
            });
        }
        catch
        {
            // Fail silently if process is already dead or access is denied
        }
    }
}
