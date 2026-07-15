using Microsoft.Data.Sqlite;
using RestLock.Core.Interfaces;
using RestLock.Models;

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

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT ApplicationVersion, WorkEndsAt, RestEndsAt, EnableTrayIcon, IsConfigured 
            FROM AppSettings 
            WHERE Id = 1";

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new AppSettings
            {
                ApplicationVersion = reader.GetString(0),
                Schedule = new RestSchedule
                {
                    WorkEndsAt = TimeOnly.Parse(reader.GetString(1)),
                    RestEndsAt = TimeOnly.Parse(reader.GetString(2))
                },
                EnableTrayIcon = reader.GetBoolean(3),
                IsConfigured = reader.GetBoolean(4)
            };
        }

        // Return defaults if none in DB
        return new AppSettings();
    }

    public void SaveSettings(AppSettings settings)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO AppSettings (Id, ApplicationVersion, WorkEndsAt, RestEndsAt, EnableTrayIcon, IsConfigured)
            VALUES (1, $ApplicationVersion, $WorkEndsAt, $RestEndsAt, $EnableTrayIcon, $IsConfigured)
            ON CONFLICT(Id) DO UPDATE SET 
                ApplicationVersion = excluded.ApplicationVersion,
                WorkEndsAt = excluded.WorkEndsAt,
                RestEndsAt = excluded.RestEndsAt,
                EnableTrayIcon = excluded.EnableTrayIcon,
                IsConfigured = excluded.IsConfigured;";
        
        command.Parameters.AddWithValue("$ApplicationVersion", settings.ApplicationVersion);
        command.Parameters.AddWithValue("$WorkEndsAt", settings.Schedule.WorkEndsAt.ToString("HH:mm:ss"));
        command.Parameters.AddWithValue("$RestEndsAt", settings.Schedule.RestEndsAt.ToString("HH:mm:ss"));
        command.Parameters.AddWithValue("$EnableTrayIcon", settings.EnableTrayIcon);
        command.Parameters.AddWithValue("$IsConfigured", settings.IsConfigured);
        
        command.ExecuteNonQuery();
    }
}
