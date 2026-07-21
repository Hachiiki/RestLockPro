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
                IsConfigured INTEGER NOT NULL,
                EnableSnooze INTEGER NOT NULL DEFAULT 1,
                SnoozeDurationMinutes INTEGER NOT NULL DEFAULT 5,
                MaxSnoozePerSession INTEGER NOT NULL DEFAULT 1,
                EnableBreaks INTEGER NOT NULL DEFAULT 0,
                WorkIntervalMinutes INTEGER NOT NULL DEFAULT 50,
                BreakDurationMinutes INTEGER NOT NULL DEFAULT 10,
                EnableSoundAlerts INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS ScheduleOverrides (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                DayOfWeek INTEGER NOT NULL,
                WorkEndsAt TEXT NOT NULL,
                RestEndsAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS LockSessions (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                StartTime TEXT NOT NULL,
                EndTime TEXT NOT NULL,
                CompletedSuccessfully INTEGER NOT NULL
            );
        ";
        command.ExecuteNonQuery();

        // Migration for AppSettings
        var checkCmd = connection.CreateCommand();
        checkCmd.CommandText = "PRAGMA table_info(AppSettings)";
        bool hasWeekdayWorkEnds = false;
        using (var reader = checkCmd.ExecuteReader())
        {
            while (reader.Read())
            {
                if (reader.GetString(1) == "WeekdayWorkEnds")
                {
                    hasWeekdayWorkEnds = true;
                    break;
                }
            }
        }

        if (!hasWeekdayWorkEnds)
        {
            var migrationCmd = connection.CreateCommand();
            migrationCmd.CommandText = @"
                ALTER TABLE AppSettings ADD COLUMN WeekdayWorkEnds TEXT;
                ALTER TABLE AppSettings ADD COLUMN WeekdayRestEnds TEXT;
                ALTER TABLE AppSettings ADD COLUMN WeekendWorkEnds TEXT;
                ALTER TABLE AppSettings ADD COLUMN WeekendRestEnds TEXT;
                
                UPDATE AppSettings 
                SET WeekdayWorkEnds = WorkEndsAt, 
                    WeekdayRestEnds = RestEndsAt,
                    WeekendWorkEnds = WorkEndsAt,
                    WeekendRestEnds = RestEndsAt;
            ";
            migrationCmd.ExecuteNonQuery();
        }

        // Migration for Snooze
        var checkSnoozeCmd = connection.CreateCommand();
        checkSnoozeCmd.CommandText = "PRAGMA table_info(AppSettings)";
        bool hasSnooze = false;
        using (var reader = checkSnoozeCmd.ExecuteReader())
        {
            while (reader.Read())
            {
                if (reader.GetString(1) == "EnableSnooze")
                {
                    hasSnooze = true;
                    break;
                }
            }
        }

        if (!hasSnooze)
        {
            var snoozeMigrateCmd = connection.CreateCommand();
            snoozeMigrateCmd.CommandText = @"
                ALTER TABLE AppSettings ADD COLUMN EnableSnooze INTEGER NOT NULL DEFAULT 1;
                ALTER TABLE AppSettings ADD COLUMN SnoozeDurationMinutes INTEGER NOT NULL DEFAULT 5;
                ALTER TABLE AppSettings ADD COLUMN MaxSnoozePerSession INTEGER NOT NULL DEFAULT 1;
            ";
            snoozeMigrateCmd.ExecuteNonQuery();
        }

        // Migration for Breaks
        var checkBreaksCmd = connection.CreateCommand();
        checkBreaksCmd.CommandText = "PRAGMA table_info(AppSettings)";
        bool hasBreaks = false;
        using (var reader = checkBreaksCmd.ExecuteReader())
        {
            while (reader.Read())
            {
                if (reader.GetString(1) == "EnableBreaks")
                {
                    hasBreaks = true;
                    break;
                }
            }
        }

        if (!hasBreaks)
        {
            var breaksMigrateCmd = connection.CreateCommand();
            breaksMigrateCmd.CommandText = @"
                ALTER TABLE AppSettings ADD COLUMN EnableBreaks INTEGER NOT NULL DEFAULT 0;
                ALTER TABLE AppSettings ADD COLUMN WorkIntervalMinutes INTEGER NOT NULL DEFAULT 50;
                ALTER TABLE AppSettings ADD COLUMN BreakDurationMinutes INTEGER NOT NULL DEFAULT 10;
            ";
            breaksMigrateCmd.ExecuteNonQuery();
        }

        // Migration for Sounds
        var checkSoundsCmd = connection.CreateCommand();
        checkSoundsCmd.CommandText = "PRAGMA table_info(AppSettings)";
        bool hasSounds = false;
        using (var reader = checkSoundsCmd.ExecuteReader())
        {
            while (reader.Read())
            {
                if (reader.GetString(1) == "EnableSoundAlerts")
                {
                    hasSounds = true;
                    break;
                }
            }
        }

        if (!hasSounds)
        {
            var soundsMigrateCmd = connection.CreateCommand();
            soundsMigrateCmd.CommandText = @"
                ALTER TABLE AppSettings ADD COLUMN EnableSoundAlerts INTEGER NOT NULL DEFAULT 1;
            ";
            soundsMigrateCmd.ExecuteNonQuery();
        }

        // Migration for Water Reminders (v1.1.0)
        var checkWaterCmd = connection.CreateCommand();
        checkWaterCmd.CommandText = "PRAGMA table_info(AppSettings)";
        bool hasWater = false;
        using (var reader = checkWaterCmd.ExecuteReader())
        {
            while (reader.Read())
            {
                if (reader.GetString(1) == "EnableWaterReminders")
                {
                    hasWater = true;
                    break;
                }
            }
        }

        if (!hasWater)
        {
            var waterMigrateCmd = connection.CreateCommand();
            waterMigrateCmd.CommandText = @"
                ALTER TABLE AppSettings ADD COLUMN EnableWaterReminders INTEGER NOT NULL DEFAULT 0;
                ALTER TABLE AppSettings ADD COLUMN WaterIntervalMinutes INTEGER NOT NULL DEFAULT 60;
            ";
            waterMigrateCmd.ExecuteNonQuery();
        }

        return connectionString;
    }
}
