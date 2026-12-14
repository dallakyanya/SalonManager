using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SalonManager.Data;

/// <summary>Используется только командами dotnet ef при создании миграций.</summary>
public class SalonDbContextFactory : IDesignTimeDbContextFactory<SalonDbContext>
{
    public SalonDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SalonDbContext>().UseSqlite("Data Source=design.db").Options);
}
