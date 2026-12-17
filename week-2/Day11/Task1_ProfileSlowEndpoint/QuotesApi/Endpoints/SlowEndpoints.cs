using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;

namespace QuotesApi.Endpoints;

/// <summary>
/// DELIBERATELY SLOW (Day 11 profiling exercise). Do not copy this pattern.
/// Two anti-patterns on purpose: an N+1 query, and no index on Quotes.Author.
/// </summary>
public static class SlowEndpoints
{
    public static IEndpointRouteBuilder MapSlowEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/slow/authors-with-quotes", async (QuotesDbContext db, CancellationToken ct) =>
        {
            // 1 query: every distinct author.
            var authors = await db.Quotes.Select(q => q.Author).Distinct().ToListAsync(ct);

            // N queries: one per author. Each one filters on Author, which has no index, so each scans the table.
            var result = new List<object>();
            foreach (var author in authors)
            {
                var quotes = await db.Quotes.AsNoTracking()
                    .Where(q => q.Author == author)
                    .Select(q => q.Text)
                    .ToListAsync(ct);
                result.Add(new { author, count = quotes.Count });
            }
            return Results.Ok(result);
        });

        return app;
    }
}
