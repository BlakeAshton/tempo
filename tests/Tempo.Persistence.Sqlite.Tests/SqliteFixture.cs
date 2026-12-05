using Tempo.Persistence.Sqlite;

namespace Tempo.Persistence.Sqlite.Tests;

public sealed class SqliteFixture : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "tempo-tests-" + Guid.NewGuid().ToString("N"));
    public SqliteConnectionFactory Factory { get; }

    public SqliteFixture()
    {
        Directory.CreateDirectory(_dir);
        Factory = new SqliteConnectionFactory(Path.Combine(_dir, "test.db"));
    }

    public async Task<SqliteCalendarRepository> CreateMigratedRepositoryAsync()
    {
        await new MigrationRunner(Factory).MigrateAsync();
        return new SqliteCalendarRepository(Factory);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { /* best effort */ }
    }
}
