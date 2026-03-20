using Microsoft.Data.Sqlite;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Persistence;

public sealed class SqliteInstallSessionRepository : IInstallSessionRepository
{
    private readonly string _connectionString;

    public SqliteInstallSessionRepository(string dbPath)
    {
        _connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
        Initialize();
    }

    private void Initialize()
    {
        using var c = new SqliteConnection(_connectionString);
        c.Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = @"CREATE TABLE IF NOT EXISTS install_sessions (
Id INTEGER PRIMARY KEY AUTOINCREMENT,
StartedAt TEXT NOT NULL,
EndedAt TEXT NULL,
DeviceName TEXT NOT NULL,
DeviceInstanceId TEXT NOT NULL,
PackageName TEXT NOT NULL,
InfPath TEXT NULL,
Status TEXT NOT NULL,
BackupFolder TEXT NULL,
RollbackCommand TEXT NULL,
Notes TEXT NULL);";
        cmd.ExecuteNonQuery();
    }

    public async Task<long> InsertAsync(InstallSession session, CancellationToken cancellationToken = default)
    {
        await using var c = new SqliteConnection(_connectionString);
        await c.OpenAsync(cancellationToken);
        var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO install_sessions (StartedAt, EndedAt, DeviceName, DeviceInstanceId, PackageName, InfPath, Status, BackupFolder, RollbackCommand, Notes)
VALUES ($StartedAt, $EndedAt, $DeviceName, $DeviceInstanceId, $PackageName, $InfPath, $Status, $BackupFolder, $RollbackCommand, $Notes);
SELECT last_insert_rowid();";
        Bind(cmd, session);
        return (long)(await cmd.ExecuteScalarAsync(cancellationToken) ?? 0L);
    }

    public async Task UpdateAsync(InstallSession session, CancellationToken cancellationToken = default)
    {
        await using var c = new SqliteConnection(_connectionString);
        await c.OpenAsync(cancellationToken);
        var cmd = c.CreateCommand();
        cmd.CommandText = @"UPDATE install_sessions SET EndedAt=$EndedAt, DeviceName=$DeviceName, DeviceInstanceId=$DeviceInstanceId, PackageName=$PackageName, InfPath=$InfPath, Status=$Status, BackupFolder=$BackupFolder, RollbackCommand=$RollbackCommand, Notes=$Notes WHERE Id=$Id;";
        cmd.Parameters.AddWithValue("$Id", session.Id);
        Bind(cmd, session);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void Bind(SqliteCommand cmd, InstallSession session)
    {
        if (!cmd.Parameters.Contains("$StartedAt")) cmd.Parameters.AddWithValue("$StartedAt", session.StartedAt.ToString("O"));
        if (!cmd.Parameters.Contains("$EndedAt")) cmd.Parameters.AddWithValue("$EndedAt", (object?)session.EndedAt?.ToString("O") ?? DBNull.Value);
        if (!cmd.Parameters.Contains("$DeviceName")) cmd.Parameters.AddWithValue("$DeviceName", session.DeviceName);
        if (!cmd.Parameters.Contains("$DeviceInstanceId")) cmd.Parameters.AddWithValue("$DeviceInstanceId", session.DeviceInstanceId);
        if (!cmd.Parameters.Contains("$PackageName")) cmd.Parameters.AddWithValue("$PackageName", session.PackageName);
        if (!cmd.Parameters.Contains("$InfPath")) cmd.Parameters.AddWithValue("$InfPath", (object?)session.InfPath ?? DBNull.Value);
        if (!cmd.Parameters.Contains("$Status")) cmd.Parameters.AddWithValue("$Status", session.Status);
        if (!cmd.Parameters.Contains("$BackupFolder")) cmd.Parameters.AddWithValue("$BackupFolder", (object?)session.BackupFolder ?? DBNull.Value);
        if (!cmd.Parameters.Contains("$RollbackCommand")) cmd.Parameters.AddWithValue("$RollbackCommand", (object?)session.RollbackCommand ?? DBNull.Value);
        if (!cmd.Parameters.Contains("$Notes")) cmd.Parameters.AddWithValue("$Notes", (object?)session.Notes ?? DBNull.Value);
    }

    public async Task<IReadOnlyList<InstallSession>> GetRecentAsync(int take = 50, CancellationToken cancellationToken = default)
    {
        var list = new List<InstallSession>();
        await using var c = new SqliteConnection(_connectionString);
        await c.OpenAsync(cancellationToken);
        var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT Id, StartedAt, EndedAt, DeviceName, DeviceInstanceId, PackageName, InfPath, Status, BackupFolder, RollbackCommand, Notes FROM install_sessions ORDER BY Id DESC LIMIT $take;";
        cmd.Parameters.AddWithValue("$take", take);
        await using var r = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await r.ReadAsync(cancellationToken))
        {
            list.Add(new InstallSession
            {
                Id = r.GetInt64(0),
                StartedAt = DateTimeOffset.Parse(r.GetString(1)),
                EndedAt = r.IsDBNull(2) ? null : DateTimeOffset.Parse(r.GetString(2)),
                DeviceName = r.GetString(3),
                DeviceInstanceId = r.GetString(4),
                PackageName = r.GetString(5),
                InfPath = r.IsDBNull(6) ? null : r.GetString(6),
                Status = r.GetString(7),
                BackupFolder = r.IsDBNull(8) ? null : r.GetString(8),
                RollbackCommand = r.IsDBNull(9) ? null : r.GetString(9),
                Notes = r.IsDBNull(10) ? null : r.GetString(10)
            });
        }
        return list;
    }
}
