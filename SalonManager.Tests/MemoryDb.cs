using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SalonManager.Data;

namespace SalonManager.Tests;

/// <summary>Временная база SQLite в памяти, заполненная DbSeeder.</summary>
public sealed class MemoryDb : IDbContextFactory<SalonDbContext>, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<SalonDbContext> _options;

    public MemoryDb()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<SalonDbContext>().UseSqlite(_connection).Options;

        using var db = CreateDbContext();
        DbSeeder.Seed(db);
    }

    public SalonDbContext CreateDbContext() => new(_options);

    public void Dispose() => _connection.Dispose();
}
