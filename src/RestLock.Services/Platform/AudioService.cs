using RestLock.Services.Interfaces;
using System.IO;
using System.Media;
using System.Reflection;

namespace RestLock.Services.Platform;

public class AudioService : IAudioService
{
    private readonly string _soundsPath;

    public AudioService()
    {
        string assemblyFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
        _soundsPath = Path.Combine(assemblyFolder, "Sounds");
    }

    public void PlayWarningGentle()
    {
        PlaySound("warning-gentle.wav");
    }

    public void PlayWarningInsistent()
    {
        PlaySound("warning-insistent.wav");
    }

    public void PlayCountdownUrgent()
    {
        PlaySound("countdown-urgent.wav");
    }

    private void PlaySound(string fileName)
    {
        try
        {
            string fullPath = Path.Combine(_soundsPath, fileName);
            if (File.Exists(fullPath))
            {
                using var player = new SoundPlayer(fullPath);
                player.Play();
            }
        }
        catch
        {
            // Ignore sound errors
        }
    }
}
