using MediatR;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;

namespace QuotesApi.Application.Collections.Queries;

/// <summary>One page of results plus the total, so a screen can draw "page 2 of 7".</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int Size);

/// <summary>Read model for the "my collections" screen: numbers worked out by SQL, no aggregate loaded.</summary>
public sealed record CollectionSummaryView(Guid Id, string Name, int QuoteCount, int AuthorCount, DateTime? LastAddedAt);

public sealed record GetMyCollectionsQuery(string OwnerId, int Page, int Size) : IRequest<PagedResult<CollectionSummaryView>>;

/// <summary>
/// LINQ used here, and what SQL it becomes:
///   Where            -> WHERE OwnerId = @owner
///   let + join       -> a correlated sub-select of (collection item JOIN quote); deleted quotes drop out via the global filter
///   Count()          -> COUNT(*) over that sub-select
///   Select().Distinct().Count() -> COUNT(DISTINCT Author)
///   Max(x => (DateTime?)x.AddedAt) -> MAX(AddedAt); the cast to a nullable type is what lets an empty collection return null
///   OrderBy().ThenBy() + Skip/Take -> ORDER BY Name, Id OFFSET .. FETCH NEXT ..  (stable paging)
///   a constructor call in the last Select -> the record is filled straight from the columns
/// Everything runs in the database. Nothing is loaded just to be counted in C#.
/// </summary>
public sealed class GetMyCollectionsHandler(QuotesDbContext db)
    : IRequestHandler<GetMyCollectionsQuery, PagedResult<CollectionSummaryView>>
{
    public async Task<PagedResult<CollectionSummaryView>> Handle(GetMyCollectionsQuery query, CancellationToken ct)
    {
        var mine = db.Collections.AsNoTracking().Where(c => c.OwnerId == query.OwnerId);

        var total = await mine.CountAsync(ct);

        var items = await (
                from c in mine
                let live = from i in c.Items
                           join q in db.Quotes on i.QuoteId equals q.Id
                           select new { i.AddedAt, q.Author }
                orderby c.Name, c.Id
                select new CollectionSummaryView(
                    c.Id,
                    c.Name,
                    live.Count(),
                    live.Select(x => x.Author).Distinct().Count(),
                    live.Max(x => (DateTime?)x.AddedAt)))
            .Skip((query.Page - 1) * query.Size)
            .Take(query.Size)
            .ToListAsync(ct);

        return new PagedResult<CollectionSummaryView>(items, total, query.Page, query.Size);
    }
}
