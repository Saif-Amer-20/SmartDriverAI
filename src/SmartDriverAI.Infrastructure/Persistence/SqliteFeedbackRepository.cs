using Microsoft.Data.Sqlite;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Persistence;

public sealed class SqliteFeedbackRepository : IFeedbackRepository
{
    private readonly string _connectionString;

    public SqliteFeedbackRepository(string dbPath)
    {
        _connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
        Initialize();
    }

    private void Initialize()
    {
        using var c = new SqliteConnection(_connectionString);
        c.Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS feedback (PackageKey TEXT PRIMARY KEY, SuccessCount INTEGER NOT NULL, FailureCount INTEGER NOT NULL, AverageRiskPenalty REAL NOT NULL);";
        cmd.ExecuteNonQuery();
    }

    public async Task<FeedbackRecord> GetAsync(string packageKey, CancellationToken cancellationToken = default)
    {
        await using var c = new SqliteConnection(_connectionString);
        await c.OpenAsync(cancellationToken);
        var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT PackageKey, SuccessCount, FailureCount, AverageRiskPenalty FROM feedback WHERE PackageKey=$k;";
        cmd.Parameters.AddWithValue("$k", packageKey);
        await using var r = await cmd.ExecuteReaderAsync(cancellationToken);
        if (await r.ReadAsync(cancellationToken))
        {
            return new FeedbackRecord
            {
                PackageKey = r.GetString(0),
                SuccessCount = r.GetInt32(1),
                FailureCount = r.GetInt32(2),
                AverageRiskPenalty = r.GetDouble(3)
            };
        }
        return new FeedbackRecord { PackageKey = packageKey };
    }

    public async Task RecordOutcomeAsync(string packageKey, bool success, double riskPenalty, CancellationToken cancellationToken = default)
    {
        var current = await GetAsync(packageKey, cancellationToken);
        current.SuccessCount += success ? 1 : 0;
        current.FailureCount += success ? 0 : 1;
        var total = current.SuccessCount + current.FailureCount;
        current.AverageRiskPenalty = total == 0 ? riskPenalty : ((current.AverageRiskPenalty * Math.Max(total - 1, 0)) + riskPenalty) / total;

        await using var c = new SqliteConnection(_connectionString);
        await c.OpenAsync(cancellationToken);
        var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO feedback (PackageKey, SuccessCount, FailureCount, AverageRiskPenalty)
VALUES ($k,$s,$f,$r)
ON CONFLICT(PackageKey) DO UPDATE SET SuccessCount=excluded.SuccessCount, FailureCount=excluded.FailureCount, AverageRiskPenalty=excluded.AverageRiskPenalty;";
        cmd.Parameters.AddWithValue("$k", current.PackageKey);
        cmd.Parameters.AddWithValue("$s", current.SuccessCount);
        cmd.Parameters.AddWithValue("$f", current.FailureCount);
        cmd.Parameters.AddWithValue("$r", current.AverageRiskPenalty);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }
}
