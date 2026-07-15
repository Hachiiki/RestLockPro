using RestLock.Models;

namespace RestLock.Core.Interfaces;

public interface ISettingsRepository
{
    AppSettings LoadSettings();
    void SaveSettings(AppSettings settings);
}
