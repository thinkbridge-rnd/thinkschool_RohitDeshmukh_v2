using Microsoft.Data.SqlClient;

namespace QuotesApi.Extensions;

public static class DatabaseProviders
{
    // SQL Server first: it is the primary engine. SQLite is the fallback when no SQL Server is available.
    public const string SqlServer = "SqlServer";
    public const string Sqlite = "Sqlite";

    /// <summary>
    /// ConnectionStrings:DefaultConnection from appsettings, with the password added from Database:Password
    /// (environment variable Database__Password or user-secrets). The password never lives in a file in the repo.
    /// </summary>
    public static string SqlServerConnectionString(IConfiguration configuration)
    {
        var raw = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is not set. Put the SQL Server connection string (without the password) in appsettings.");
        var builder = new SqlConnectionStringBuilder(raw);
        var password = configuration["Database:Password"];
        if (!string.IsNullOrEmpty(password))
        {
            builder.Password = password;
        }
        return builder.ConnectionString;
    }
}
