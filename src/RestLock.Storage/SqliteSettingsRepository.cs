using Microsoft.Data.Sqlite;
using RestLock.Core.Interfaces;
using RestLock.Models;
using System;

namespace RestLock.Storage;

public class SqliteSettingsRepository : ISettingsRepository
{
    private readonly string _connectionString;

    public SqliteSettingsRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public AppSettings LoadSettings()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var settings = new AppSettings();

        // 1. Load from AppSettings
        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT ApplicationVersion, 
                   COALESCE(WeekdayWorkEnds, WorkEndsAt), COALESCE(WeekdayRestEnds, RestEndsAt),
                   COALESCE(WeekendWorkEnds, WorkEndsAt), COALESCE(WeekendRestEnds, RestEndsAt),
                   EnableTrayIcon, IsConfigured, EnableSnooze, SnoozeDurationMinutes, MaxSnoozePerSession,
                   EnableBreaks, WorkIntervalMinutes, BreakDurationMinutes, EnableSoundAlerts
            FROM AppSettings 
            WHERE Id = 1";

        using (var reader = command.ExecuteReader())
        {
            if (reader.Read())
            {
                settings.ApplicationVersion = reader.GetString(0);
                settings.WeekdaySchedule = new DailySchedule
                {
                    WorkEndsAt = TimeOnly.Parse(reader.GetString(1)),
                    RestEndsAt = TimeOnly.Parse(reader.GetString(2))
                };
                settings.WeekendSchedule = new DailySchedule
                {
                    WorkEndsAt = TimeOnly.Parse(reader.GetString(3)),
                    RestEndsAt = TimeOnly.Parse(reader.GetString(4))
                };
                settings.EnableTrayIcon = reader.GetBoolean(5);
                settings.IsConfigured = reader.GetBoolean(6);

                if (!reader.IsDBNull(7)) settings.EnableSnooze = reader.GetBoolean(7);
                if (!reader.IsDBNull(8)) settings.SnoozeDurationMinutes = reader.GetInt32(8);
                if (!reader.IsDBNull(9)) settings.MaxSnoozePerSession = reader.GetInt32(9);
                if (!reader.IsDBNull(10)) settings.EnableBreaks = reader.GetBoolean(10);
                if (!reader.IsDBNull(11)) settings.WorkIntervalMinutes = reader.GetInt32(11);
                if (!reader.IsDBNull(12)) settings.BreakDurationMinutes = reader.GetInt32(12);
                if (!reader.IsDBNull(13)) settings.EnableSoundAlerts = reader.GetBoolean(13);
            }
        }

        // 2. Load Overrides
        var overridesCmd = connection.CreateCommand();
        overridesCmd.CommandText = "SELECT DayOfWeek, WorkEndsAt, RestEndsAt FROM ScheduleOverrides";
        using (var reader = overridesCmd.ExecuteReader())
        {
            while (reader.Read())
            {
                var day = (DayOfWeek)reader.GetInt32(0);
                var workEnds = TimeOnly.Parse(reader.GetString(1));
                var restEnds = TimeOnly.Parse(reader.GetString(2));
                settings.Schedule.Overrides[day] = new DailySchedule(workEnds, restEnds, true);
            }
        }

        return settings;
    }

    public void SaveSettings(AppSettings settings)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var transaction = connection.BeginTransaction();

        // 1. Save AppSettings
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
            INSERT INTO AppSettings (Id, ApplicationVersion, WorkEndsAt, RestEndsAt, WeekdayWorkEnds, WeekdayRestEnds, WeekendWorkEnds, WeekendRestEnds, EnableTrayIcon, IsConfigured, EnableSnooze, SnoozeDurationMinutes, MaxSnoozePerSession, EnableBreaks, WorkIntervalMinutes, BreakDurationMinutes, EnableSoundAlerts)
            VALUES (1, $ApplicationVersion, $WorkEndsAt, $RestEndsAt, $WeekdayWorkEnds, $WeekdayRestEnds, $WeekendWorkEnds, $WeekendRestEnds, $EnableTrayIcon, $IsConfigured, $EnableSnooze, $SnoozeDurationMinutes, $MaxSnoozePerSession, $EnableBreaks, $WorkIntervalMinutes, $BreakDurationMinutes, $EnableSoundAlerts)
            ON CONFLICT(Id) DO UPDATE SET 
                ApplicationVersion = excluded.ApplicationVersion,
                WorkEndsAt = excluded.WorkEndsAt,
                RestEndsAt = excluded.RestEndsAt,
                WeekdayWorkEnds = excluded.WeekdayWorkEnds,
                WeekdayRestEnds = excluded.WeekdayRestEnds,
                WeekendWorkEnds = excluded.WeekendWorkEnds,
                WeekendRestEnds = excluded.WeekendRestEnds,
                EnableTrayIcon = excluded.EnableTrayIcon,
                IsConfigured = excluded.IsConfigured,
                EnableSnooze = excluded.EnableSnooze,
                SnoozeDurationMinutes = excluded.SnoozeDurationMinutes,
                MaxSnoozePerSession = excluded.MaxSnoozePerSession,
                EnableBreaks = excluded.EnableBreaks,
                WorkIntervalMinutes = excluded.WorkIntervalMinutes,
                BreakDurationMinutes = excluded.BreakDurationMinutes,
                EnableSoundAlerts = excluded.EnableSoundAlerts;";
        
        command.Parameters.AddWithValue("$ApplicationVersion", settings.ApplicationVersion);
        command.Parameters.AddWithValue("$WorkEndsAt", settings.WeekdaySchedule.WorkEndsAt.ToString("HH:mm:ss"));
        command.Parameters.AddWithValue("$RestEndsAt", settings.WeekdaySchedule.RestEndsAt.ToString("HH:mm:ss"));
        
        command.Parameters.AddWithValue("$WeekdayWorkEnds", settings.WeekdaySchedule.WorkEndsAt.ToString("HH:mm:ss"));
        command.Parameters.AddWithValue("$WeekdayRestEnds", settings.WeekdaySchedule.RestEndsAt.ToString("HH:mm:ss"));
        command.Parameters.AddWithValue("$WeekendWorkEnds", settings.WeekendSchedule.WorkEndsAt.ToString("HH:mm:ss"));
        command.Parameters.AddWithValue("$WeekendRestEnds", settings.WeekendSchedule.RestEndsAt.ToString("HH:mm:ss"));

        command.Parameters.AddWithValue("$EnableTrayIcon", settings.EnableTrayIcon);
        command.Parameters.AddWithValue("$IsConfigured", settings.IsConfigured);
        command.Parameters.AddWithValue("$EnableSnooze", settings.EnableSnooze);
        command.Parameters.AddWithValue("$SnoozeDurationMinutes", settings.SnoozeDurationMinutes);
        command.Parameters.AddWithValue("$MaxSnoozePerSession", settings.MaxSnoozePerSession);
        command.Parameters.AddWithValue("$EnableBreaks", settings.EnableBreaks);
        command.Parameters.AddWithValue("$WorkIntervalMinutes", settings.WorkIntervalMinutes);
        command.Parameters.AddWithValue("$BreakDurationMinutes", settings.BreakDurationMinutes);
        command.Parameters.AddWithValue("$EnableSoundAlerts", settings.EnableSoundAlerts);
        
        command.ExecuteNonQuery();

        // 2. Save Overrides
        var deleteOverridesCmd = connection.CreateCommand();
        deleteOverridesCmd.Transaction = transaction;
        deleteOverridesCmd.CommandText = "DELETE FROM ScheduleOverrides";
        deleteOverridesCmd.ExecuteNonQuery();

        foreach (var kvp in settings.Schedule.Overrides)
        {
            if (kvp.Value.IsOverride)
            {
                var insertOverrideCmd = connection.CreateCommand();
                insertOverrideCmd.Transaction = transaction;
                insertOverrideCmd.CommandText = @"
                    INSERT INTO ScheduleOverrides (DayOfWeek, WorkEndsAt, RestEndsAt)
                    VALUES ($DayOfWeek, $WorkEndsAt, $RestEndsAt)";
                insertOverrideCmd.Parameters.AddWithValue("$DayOfWeek", (int)kvp.Key);
                insertOverrideCmd.Parameters.AddWithValue("$WorkEndsAt", kvp.Value.WorkEndsAt.ToString("HH:mm:ss"));
                insertOverrideCmd.Parameters.AddWithValue("$RestEndsAt", kvp.Value.RestEndsAt.ToString("HH:mm:ss"));
                insertOverrideCmd.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    }
}
