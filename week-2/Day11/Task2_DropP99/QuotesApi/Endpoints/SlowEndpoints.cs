using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;

namespace QuotesApi.Endpoints;

/// <summary>
/// the fixed version of the slow endpoint. Same URL, same JSON, so the same load test can be
/// </summary>
public static class SlowEndpoints
{
    public static IEndpointRouteBuilder MapSlowEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/slow/authors-with-quotes", async (QuotesDbContext db, CancellationToken ct) =>
        {
            // ONE query: SELECT Author, COUNT(*) ... GROUP BY Author. The database does the grouping and
            // only 500 small rows come back, instead of 501 round trips.
            var result = await db.Quotes
                .GroupBy(q => q.Author)
                .Select(g => new { author = g.Key, count = g.Count() })
                .ToListAsync(ct);
            return Results.Ok(result);
        });

        return app;
    }
}
