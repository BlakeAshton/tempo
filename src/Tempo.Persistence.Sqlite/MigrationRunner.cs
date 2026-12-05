using System.Reflection;
using Microsoft.Data.Sqlite;

namespace Tempo.Persistence.Sqlite;

/// <summary>Applies embedded, ordered *.sql migrations exactly once each, each in its own transaction.</summary>
public sealed class MigrationRunner(SqliteConnectionFactory factory)
{
    private const string Marker = ".Migrations.";

    public async Task<IReadOnlyList<string>> MigrateAsync(CancellationToken ct = default)
    {
        var applied = new List<string>();
        await using var conn = await factory.OpenAsync(ct);

        await using (var create = conn.CreateCommand())
        {
            create.CommandText = "CREATE TABLE IF NOT EXISTS schema_migrations (version TEXT PRIMARY KEY NOT NULL, applied_utc TEXT NOT NULL) STRICT;";
            await create.ExecuteNonQueryAsync(ct);
        }

        var done = new HashSet<string>(StringComparer.Ordinal);
        await using (var q = conn.CreateCommand())
        {
            q.CommandText = "SELECT version FROM schema_migrations";
            await using var r = await q.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) done.Add(r.GetString(0));
        }

        var assembly = typeof(MigrationRunner).Assembly;
        var names = assembly.GetManifestResourceNames()
            .Where(n => n.Contains(Marker, StringComparison.Ordinal) && n.EndsWith(".sql", StringComparison.Ordinal))
            .OrderBy(n => n, StringComparer.Ordinal);

        foreach (var name in names)
        {
            var version = name[(name.IndexOf(Marker, StringComparison.Ordinal) + Marker.Length)..^4];
            if (done.Contains(version)) continue;

            string sql;
            await using (var s = assembly.GetManifestResourceStream(name)!)
            using (var reader = new StreamReader(s))
                sql = await reader.ReadToEndAsync(ct);

            await using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(ct);
            await using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = sql;
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await using (var rec = conn.CreateCommand())
            {
                rec.Transaction = tx;
                rec.CommandText = "INSERT INTO schema_migrations(version, applied_utc) VALUES ($v, $t)";
                rec.Parameters.AddWithValue("$v", version);
                rec.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("O"));
                await rec.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
            applied.Add(version);
        }
        return applied;
    }
}
