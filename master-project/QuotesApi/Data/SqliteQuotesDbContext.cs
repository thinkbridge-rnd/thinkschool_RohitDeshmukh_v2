using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace QuotesApi.Data;

/// <summary>SQLite flavour of the context. Its migrations live in Migrations/Sqlite.</summary>
public sealed class SqliteQuotesDbContext(DbContextOptions<SqliteQuotesDbContext> options) : QuotesDbContext(options);

/// <summary>
/// Only used by `dotnet ef` (see Migrations/README.md). Generating a migration never opens the database,
/// so the connection string is a placeholder.
/// </summary>
public sealed class SqliteDesignTimeFactory : IDesignTimeDbContextFactory<SqliteQuotesDbContext>
{
    public SqliteQuotesDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SqliteQuotesDbContext>().UseSqlite("Data Source=design-time.db").Options);
}
