using MediatR;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;

namespace QuotesApi.Application.Collections.Queries;

public sealed record AuthorLeaderboardRow(string Author, int Quotes, DateTime FirstQuoteAt, DateTime LastQuoteAt, int Collections);

public sealed record GetAuthorLeaderboardQuery(int MinQuotes, int Top) : IRequest<IReadOnlyList<AuthorLeaderboardRow>>;

/// <summary>
/// Authors ranked by how many quotes they have, plus in how many collections their quotes appear.
///   GroupBy + Count/Min/Max          -> GROUP BY Author with COUNT, MIN, MAX
///   Where AFTER GroupBy              -> HAVING COUNT(*) >= @min
///   from c in Collections from i in c.Items join q ... group c.Id by q.Author -> SelectMany + join + group
///   g.Distinct().Count()             -> COUNT(DISTINCT CollectionId): a collection counts once even if it holds 5 of the author's quotes
///   join ... into j from x in j.DefaultIfEmpty() -> LEFT JOIN, so an author in no collection still appears (with 0).
///   (int?)ic.Collections ?? 0 -> COALESCE(...,0). The cast matters: on a LEFT JOIN miss the column is NULL, and reading NULL into a plain int throws.
///   OrderByDescending().ThenBy() + Take -> ORDER BY Quotes DESC, Author  TOP (@top)
/// </summary>
public sealed class GetAuthorLeaderboardHandler(QuotesDbContext db)
    : IRequestHandler<GetAuthorLeaderboardQuery, IReadOnlyList<AuthorLeaderboardRow>>
{
    public async Task<IReadOnlyList<AuthorLeaderboardRow>> Handle(GetAuthorLeaderboardQuery query, CancellationToken ct)
    {
        var min = query.MinQuotes;

        var perAuthor = db.Quotes.AsNoTracking()
            .GroupBy(q => q.Author)
            .Select(g => new { Author = g.Key, Quotes = g.Count(), FirstAt = g.Min(q => q.CreatedAt), LastAt = g.Max(q => q.CreatedAt) })
            .Where(a => a.Quotes >= min); // a Where after GroupBy is a HAVING

        var inCollections =
            from c in db.Collections.AsNoTracking()
            from i in c.Items
            join q in db.Quotes on i.QuoteId equals q.Id
            group c.Id by q.Author into g
            select new { Author = g.Key, Collections = g.Distinct().Count() };

        var rows = await (
                from a in perAuthor
                join ic in inCollections on a.Author equals ic.Author into found
                from ic in found.DefaultIfEmpty()
                orderby a.Quotes descending, a.Author
                select new AuthorLeaderboardRow(a.Author, a.Quotes, a.FirstAt, a.LastAt, (int?)ic.Collections ?? 0))
            .Take(query.Top)
            .ToListAsync(ct);

        return rows;
    }
}
