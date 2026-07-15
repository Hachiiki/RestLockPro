using Microsoft.Data.Sqlite;
using System.IO;

namespace RestLock.Storage;

public static class DatabaseInitializer
{
    public static string InitializeDatabase()
    {
        string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RestLock");
        if (!Directory.Exists(appDataPath))
        {
            Directory.CreateDirectory(appDataPath);
        }

        string dbPath = Path.Combine(appDataPath, "restlock.db");
        string connectionString = $"Data Source={dbPath}";

        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS LockState (
                Id INTEGER PRIMARY KEY,
                IsLocked INTEGER NOT NULL,
                LockStarted TEXT,
                UnlockTime TEXT,
                LastShutdown TEXT,
                RestartDetected INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS AppSettings (
                Id INTEGER PRIMARY KEY,
                ApplicationVersion TEXT NOT NULL,
                WorkEndsAt TEXT NOT NULL,
                RestEndsAt TEXT NOT NULL,
                EnableTrayIcon INTEGER NOT NULL,
                IsConfigured INTEGER NOT NULL
            );
        ";
        command.ExecuteNonQuery();

        return connectionString;
    }
}
