using Microsoft.Data.Sqlite;
using RestLock.Core.Interfaces;
using RestLock.Models;
using System;
using System.Collections.Generic;

namespace RestLock.Storage;

public class SqliteSessionRepository : ISessionRepository
{
    private readonly string _connectionString;

    public SqliteSessionRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public void SaveSession(LockSession session)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO LockSessions (StartTime, EndTime, CompletedSuccessfully)
            VALUES ($StartTime, $EndTime, $CompletedSuccessfully);
            SELECT last_insert_rowid();";
        
        command.Parameters.AddWithValue("$StartTime", session.StartTime.ToString("o"));
        command.Parameters.AddWithValue("$EndTime", session.EndTime.ToString("o"));
        command.Parameters.AddWithValue("$CompletedSuccessfully", session.CompletedSuccessfully ? 1 : 0);

        session.Id = Convert.ToInt32(command.ExecuteScalar());
    }

    public void UpdateSession(LockSession session)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            UPDATE LockSessions 
            SET EndTime = $EndTime, CompletedSuccessfully = $CompletedSuccessfully
            WHERE Id = $Id";
        
        command.Parameters.AddWithValue("$Id", session.Id);
        command.Parameters.AddWithValue("$EndTime", session.EndTime.ToString("o"));
        command.Parameters.AddWithValue("$CompletedSuccessfully", session.CompletedSuccessfully ? 1 : 0);

        command.ExecuteNonQuery();
    }

    public List<LockSession> GetAllSessions()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, StartTime, EndTime, CompletedSuccessfully FROM LockSessions ORDER BY StartTime DESC";

        var sessions = new List<LockSession>();
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                sessions.Add(new LockSession
                {
                    Id = reader.GetInt32(0),
                    StartTime = DateTime.Parse(reader.GetString(1)),
                    EndTime = DateTime.Parse(reader.GetString(2)),
                    CompletedSuccessfully = reader.GetInt32(3) == 1
                });
            }
        }
        return sessions;
    }

    public LockSession? GetLastIncompleteSession()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Id, StartTime, EndTime, CompletedSuccessfully 
            FROM LockSessions 
            WHERE CompletedSuccessfully = 0
            ORDER BY StartTime DESC LIMIT 1";

        using (var reader = command.ExecuteReader())
        {
            if (reader.Read())
            {
                return new LockSession
                {
                    Id = reader.GetInt32(0),
                    StartTime = DateTime.Parse(reader.GetString(1)),
                    EndTime = DateTime.Parse(reader.GetString(2)),
                    CompletedSuccessfully = reader.GetInt32(3) == 1
                };
            }
        }
        return null;
    }
}
