using MediatR;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;

namespace QuotesApi.Application.Collections.Queries;

/// <summary>Read model: an id, a name and a list of items. It is not the Collection aggregate (no Version, no owner, no methods).</summary>
public sealed record CollectionView(Guid Id, string Name, IReadOnlyList<CollectionItemView> Items);

public sealed record CollectionItemView(int QuoteId, DateTime AddedAt);

public sealed record GetCollectionQuery(Guid Id) : IRequest<CollectionView?>;

/// <summary>
/// Reads the collection straight from the tables: AsNoTracking (nothing will be saved), a projection (only these columns),
/// items ordered by when they were added. Null means no such collection (the endpoint answers 404).
/// </summary>
public sealed class GetCollectionHandler(QuotesDbContext db) : IRequestHandler<GetCollectionQuery, CollectionView?>
{
    public async Task<CollectionView?> Handle(GetCollectionQuery query, CancellationToken ct) =>
        await db.Collections
            .AsNoTracking()
            .Where(c => c.Id == query.Id)
            .Select(c => new CollectionView(
                c.Id,
                c.Name,
                c.Items.OrderBy(i => i.AddedAt).Select(i => new CollectionItemView(i.QuoteId, i.AddedAt)).ToList()))
            .FirstOrDefaultAsync(ct);
}
