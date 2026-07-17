using Microsoft.Data.Sqlite;
using RestLock.Core.Interfaces;
using RestLock.Models;

namespace RestLock.Storage;

public class SqliteLockStateRepository : ILockStateRepository
{
    private readonly string _connectionString;

    public SqliteLockStateRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public LockState? LoadState()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT IsLocked, LockStarted, UnlockTime, LastShutdown, RestartDetected 
            FROM LockState 
            WHERE Id = 1";

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return new LockState
            {
                IsLocked = reader.GetBoolean(0),
                LockStarted = reader.IsDBNull(1) ? null : DateTime.Parse(reader.GetString(1)),
                UnlockTime = reader.IsDBNull(2) ? null : DateTime.Parse(reader.GetString(2)),
                LastShutdown = reader.IsDBNull(3) ? null : DateTime.Parse(reader.GetString(3)),
                RestartDetected = reader.GetBoolean(4)
            };
        }
        
        return null;
    }

    public void SaveState(LockState state)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO LockState (Id, IsLocked, LockStarted, UnlockTime, LastShutdown, RestartDetected)
            VALUES (1, $IsLocked, $LockStarted, $UnlockTime, $LastShutdown, $RestartDetected)
            ON CONFLICT(Id) DO UPDATE SET 
                IsLocked = excluded.IsLocked,
                LockStarted = excluded.LockStarted,
                UnlockTime = excluded.UnlockTime,
                LastShutdown = excluded.LastShutdown,
                RestartDetected = excluded.RestartDetected;";
        
        command.Parameters.AddWithValue("$IsLocked", state.IsLocked);
        command.Parameters.AddWithValue("$LockStarted", state.LockStarted?.ToString("O") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$UnlockTime", state.UnlockTime?.ToString("O") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$LastShutdown", state.LastShutdown?.ToString("O") ?? (object)DBNull.Value);
        command.Parameters.AddWithValue("$RestartDetected", state.RestartDetected);
        
        command.ExecuteNonQuery();
    }

    public void DeleteState()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM LockState WHERE Id = 1";
        command.ExecuteNonQuery();
    }
}
