using Dapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;
using QuotesApi.Infrastructure.Observability;

namespace QuotesApi.Application.Collections.Queries;

/// <summary>Same question as <see cref="GetCollectionQuotesQuery"/>, answered by hand-written SQL through Dapper.</summary>
public sealed record GetCollectionQuotesDapperQuery(Guid CollectionId) : IRequest<IReadOnlyList<CollectionQuoteView>?>;

/// <summary>
/// The hot read path with Dapper. Same input, same output type as the EF handler, so the two can be compared
/// (see Benchmarks). What is different:
///  - The SQL is written by hand, so there is no LINQ translation and no query-filter magic: the soft-delete rule
///    (IsDeleted = 0) has to be written here, in the SQL. Forgetting it is the classic Dapper bug.
///  - SQL Server dialect only. The EF handler also runs on SQLite; this one does not.
///  - Rows are read as value tuples (structs): no change tracker and no entity objects are created.
/// It reuses EF's connection (db.Database.GetDbConnection()), so it still uses the same pool and connection string.
/// </summary>
public sealed class GetCollectionQuotesDapperHandler(QuotesDbContext db)
    : IRequestHandler<GetCollectionQuotesDapperQuery, IReadOnlyList<CollectionQuoteView>?>
{
    private const string QuotesSql = """
        SELECT q.Id, q.Author, q.[Text], i.AddedAt
        FROM CollectionItems AS i
        INNER JOIN Quotes AS q ON q.Id = i.QuoteId AND q.IsDeleted = 0
        WHERE i.CollectionId = @CollectionId
        ORDER BY i.AddedAt
        """;

    private const string ExistsSql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM Collections WHERE Id = @CollectionId) THEN 1 ELSE 0 END";

    public async Task<IReadOnlyList<CollectionQuoteView>?> Handle(GetCollectionQuotesDapperQuery query, CancellationToken ct)
    {
        using var activity = Telemetry.Source.StartActivity("get-collection-quotes-dapper");
        activity?.SetTag("collection.id", query.CollectionId);

        var connection = db.Database.GetDbConnection(); // Dapper opens it if closed and closes it again
        var parameters = new { query.CollectionId };

        // QueryAsync with a CommandDefinition so the request's CancellationToken reaches the SQL command (the unbuffered
        // variant has no token). Rows are read as value tuples (structs), not entity objects.
        var rows = await connection.QueryAsync<(int Id, string Author, string Text, DateTime AddedAt)>(
            new CommandDefinition(QuotesSql, parameters, cancellationToken: ct));

        var views = new List<CollectionQuoteView>(capacity: 50); // a collection holds at most 50 quotes
        foreach (var row in rows)
        {
            // Dapper returns Kind=Unspecified; EF's mapping marks it UTC, so do the same to give identical JSON ("...Z").
            views.Add(new CollectionQuoteView(row.Id, row.Author, row.Text, DateTime.SpecifyKind(row.AddedAt, DateTimeKind.Utc)));
        }

        activity?.SetTag("collection.item_count", views.Count);

        // Same rule as the EF handler: an empty list is ambiguous, so only then ask whether the collection exists.
        if (views.Count == 0
            && await connection.ExecuteScalarAsync<int>(new CommandDefinition(ExistsSql, parameters, cancellationToken: ct)) == 0)
        {
            return null;
        }

        return views;
    }
}
