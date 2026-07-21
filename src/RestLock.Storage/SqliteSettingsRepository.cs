using Microsoft.Data.Sqlite;
using RestLock.Core.Interfaces;
using RestLock.Models;
using System;
using System.Collections.Generic;
using System.Linq;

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
                   EnableBreaks, WorkIntervalMinutes, BreakDurationMinutes, EnableSoundAlerts,
                   EnableWaterReminders, WaterIntervalMinutes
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
                if (!reader.IsDBNull(14)) settings.EnableWaterReminders = reader.GetBoolean(14);
                if (!reader.IsDBNull(15)) settings.WaterIntervalMinutes = reader.GetInt32(15);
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
            INSERT INTO AppSettings (Id, ApplicationVersion, WorkEndsAt, RestEndsAt, WeekdayWorkEnds, WeekdayRestEnds, WeekendWorkEnds, WeekendRestEnds, EnableTrayIcon, IsConfigured, EnableSnooze, SnoozeDurationMinutes, MaxSnoozePerSession, EnableBreaks, WorkIntervalMinutes, BreakDurationMinutes, EnableSoundAlerts, EnableWaterReminders, WaterIntervalMinutes)
            VALUES (1, $ApplicationVersion, $WorkEndsAt, $RestEndsAt, $WeekdayWorkEnds, $WeekdayRestEnds, $WeekendWorkEnds, $WeekendRestEnds, $EnableTrayIcon, $IsConfigured, $EnableSnooze, $SnoozeDurationMinutes, $MaxSnoozePerSession, $EnableBreaks, $WorkIntervalMinutes, $BreakDurationMinutes, $EnableSoundAlerts, $EnableWaterReminders, $WaterIntervalMinutes)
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
                EnableSoundAlerts = excluded.EnableSoundAlerts,
                EnableWaterReminders = excluded.EnableWaterReminders,
                WaterIntervalMinutes = excluded.WaterIntervalMinutes;";
        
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
        command.Parameters.AddWithValue("$EnableWaterReminders", settings.EnableWaterReminders);
        command.Parameters.AddWithValue("$WaterIntervalMinutes", settings.WaterIntervalMinutes);
        
        command.ExecuteNonQuery();

        // 2. Save Overrides — diff-based.
        //
        // Previously this step did `DELETE FROM ScheduleOverrides` then re-inserted
        // every override on every save. For 7 rows max that's fine perf-wise, but
        // it's wasteful and (more importantly) it breaks any future audit-log or
        // trigger that watches the ScheduleOverrides table — every save would look
        // like all rows were deleted and re-added.
        //
        // New approach: load the existing rows into a dictionary, then for each
        // desired override decide INSERT / UPDATE / no-op based on the diff,
        // and DELETE only the rows that should no longer exist.
        //
        // All operations run inside the same transaction, so the save is still
        // atomic — either all overrides are updated or none are.
        ApplyOverridesDiff(connection, transaction, settings.Schedule.Overrides);

        transaction.Commit();
    }

    /// <summary>
    /// Applies a diff between the currently-stored ScheduleOverrides and the
    /// desired set, executing the minimal set of INSERT / UPDATE / DELETE
    /// statements. See the comment in <see cref="SaveSettings"/> for why.
    /// </summary>
    private static void ApplyOverridesDiff(
        SqliteConnection connection,
        SqliteTransaction transaction,
        IDictionary<DayOfWeek, DailySchedule> desiredOverrides)
    {
        // 1. Load existing overrides from the DB into a (DayOfWeek -> (WorkEnds, RestEnds)) map.
        var existing = new Dictionary<DayOfWeek, (string WorkEnds, string RestEnds)>();
        var loadCmd = connection.CreateCommand();
        loadCmd.Transaction = transaction;
        loadCmd.CommandText = "SELECT DayOfWeek, WorkEndsAt, RestEndsAt FROM ScheduleOverrides";
        using (var reader = loadCmd.ExecuteReader())
        {
            while (reader.Read())
            {
                var day = (DayOfWeek)reader.GetInt32(0);
                existing[day] = (reader.GetString(1), reader.GetString(2));
            }
        }

        // 2. Build the desired set, filtering out any IsOverride == false entries
        //    (those represent "use default schedule for this day" and should not
        //    have a row in ScheduleOverrides at all).
        var desired = new Dictionary<DayOfWeek, (string WorkEnds, string RestEnds)>();
        foreach (var kvp in desiredOverrides)
        {
            if (kvp.Value.IsOverride)
            {
                desired[kvp.Key] = (
                    kvp.Value.WorkEndsAt.ToString("HH:mm:ss"),
                    kvp.Value.RestEndsAt.ToString("HH:mm:ss"));
            }
        }

        // 3. DELETE rows that are in `existing` but not in `desired`.
        var removedDays = existing.Keys.Except(desired.Keys).ToList();
        foreach (var day in removedDays)
        {
            var delCmd = connection.CreateCommand();
            delCmd.Transaction = transaction;
            delCmd.CommandText = "DELETE FROM ScheduleOverrides WHERE DayOfWeek = $day";
            delCmd.Parameters.AddWithValue("$day", (int)day);
            delCmd.ExecuteNonQuery();
        }

        // 4. For each desired row: INSERT if new, UPDATE if changed, no-op if unchanged.
        foreach (var kvp in desired)
        {
            if (existing.TryGetValue(kvp.Key, out var existingVal))
            {
                // Row exists — only UPDATE if values actually changed.
                if (existingVal.WorkEnds != kvp.Value.WorkEnds || existingVal.RestEnds != kvp.Value.RestEnds)
                {
                    var updCmd = connection.CreateCommand();
                    updCmd.Transaction = transaction;
                    updCmd.CommandText = @"
                        UPDATE ScheduleOverrides
                        SET WorkEndsAt = $work, RestEndsAt = $rest
                        WHERE DayOfWeek = $day";
                    updCmd.Parameters.AddWithValue("$work", kvp.Value.WorkEnds);
                    updCmd.Parameters.AddWithValue("$rest", kvp.Value.RestEnds);
                    updCmd.Parameters.AddWithValue("$day", (int)kvp.Key);
                    updCmd.ExecuteNonQuery();
                }
                // else: identical — skip. This is the main perf win: if the user
                // saves settings without touching overrides, we issue zero writes
                // to the ScheduleOverrides table.
            }
            else
            {
                // New override — INSERT.
                var insCmd = connection.CreateCommand();
                insCmd.Transaction = transaction;
                insCmd.CommandText = @"
                    INSERT INTO ScheduleOverrides (DayOfWeek, WorkEndsAt, RestEndsAt)
                    VALUES ($day, $work, $rest)";
                insCmd.Parameters.AddWithValue("$day", (int)kvp.Key);
                insCmd.Parameters.AddWithValue("$work", kvp.Value.WorkEnds);
                insCmd.Parameters.AddWithValue("$rest", kvp.Value.RestEnds);
                insCmd.ExecuteNonQuery();
            }
        }
    }
}

