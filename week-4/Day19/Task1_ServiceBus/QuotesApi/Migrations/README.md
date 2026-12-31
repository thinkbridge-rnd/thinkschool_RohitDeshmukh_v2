# Migrations

One folder per database provider, each with its own context subclass and its own model snapshot.

| Provider   | Context                    | Folder                 |
|------------|----------------------------|------------------------|
| SQL Server | `SqlServerQuotesDbContext` | `Migrations/SqlServer` |
| SQLite     | `SqliteQuotesDbContext`    | `Migrations/Sqlite`    |

Add a migration to **both** whenever the model changes (run from `master-project/`):

```
dotnet ef migrations add <Name> --project QuotesApi --context SqlServerQuotesDbContext --output-dir Migrations/SqlServer
dotnet ef migrations add <Name> --project QuotesApi --context SqliteQuotesDbContext   --output-dir Migrations/Sqlite
```

To drop SQLite: delete `Migrations/Sqlite`, `Data/SqliteQuotesDbContext.cs`, the `case Sqlite` in
`ServiceCollectionExtensions`, and the SQLite test factories.
