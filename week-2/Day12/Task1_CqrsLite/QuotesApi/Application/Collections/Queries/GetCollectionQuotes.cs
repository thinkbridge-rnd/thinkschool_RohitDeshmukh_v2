using MediatR;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;
using QuotesApi.Infrastructure.Observability;

namespace QuotesApi.Application.Collections.Queries;

/// <summary>A query is only data too: "give me the quotes of that collection".</summary>
public sealed record GetCollectionQuotesQuery(Guid CollectionId) : IRequest<IReadOnlyList<CollectionQuoteView>?>;

/// <summary>The read model: exactly the four fields the screen needs, not the Quote entity.</summary>
public sealed record CollectionQuoteView(int Id, string Author, string Text, DateTime AddedAt);

/// <summary>
/// The read side skips the repository and the aggregate: it asks the DbContext for a projection.
/// AsNoTracking = EF does not track the rows (nothing will be saved), and Select = SQL fetches only these columns.
/// Quotes deleted since they were added drop out of the join through the global soft-delete filter.
/// </summary>
public sealed class GetCollectionQuotesHandler(QuotesDbContext db)
    : IRequestHandler<GetCollectionQuotesQuery, IReadOnlyList<CollectionQuoteView>?>
{
    /// <summary>The quotes in the order they were added, or null when the collection does not exist (404).</summary>
    public async Task<IReadOnlyList<CollectionQuoteView>?> Handle(GetCollectionQuotesQuery query, CancellationToken ct)
    {
        using var activity = Telemetry.Source.StartActivity("get-collection-quotes");
        activity?.SetTag("collection.id", query.CollectionId);

        var id = query.CollectionId;
        var views = await (
            from c in db.Collections.AsNoTracking()
            where c.Id == id
            from i in c.Items
            join q in db.Quotes on i.QuoteId equals q.Id
            orderby i.AddedAt
            select new CollectionQuoteView(q.Id, q.Author, q.Text, i.AddedAt))
            .ToListAsync(ct);

        activity?.SetTag("collection.item_count", views.Count);

        // An empty list is ambiguous (no such collection, or nothing in it), so only then ask once more.
        if (views.Count == 0 && !await db.Collections.AsNoTracking().AnyAsync(c => c.Id == id, ct))
        {
            return null;
        }

        return views;
    }
}
