using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace QuotesApi.Data;

/// <summary>SQL Server flavour of the context. Its migrations live in Migrations/SqlServer.</summary>
public sealed class SqlServerQuotesDbContext(DbContextOptions<SqlServerQuotesDbContext> options) : QuotesDbContext(options);

/// <summary>
/// Only used by `dotnet ef` (see Migrations/README.md). Generating a migration never connects to the
/// database, so the connection string is a placeholder, not a real server or secret.
/// </summary>
public sealed class SqlServerDesignTimeFactory : IDesignTimeDbContextFactory<SqlServerQuotesDbContext>
{
    public SqlServerQuotesDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SqlServerQuotesDbContext>()
            .UseSqlServer("Server=.;Database=QuotesDesignTime;Trusted_Connection=True;").Options);
}
