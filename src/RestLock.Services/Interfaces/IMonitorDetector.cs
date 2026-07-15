using System.Windows;

namespace RestLock.Services.Interfaces;

public interface IMonitorDetector
{
    IEnumerable<Rect> GetAllMonitors();
}
