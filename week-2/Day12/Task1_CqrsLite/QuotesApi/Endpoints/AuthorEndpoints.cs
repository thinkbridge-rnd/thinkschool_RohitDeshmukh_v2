using MediatR;
using QuotesApi.Application.Collections.Queries;

namespace QuotesApi.Endpoints;

public static class AuthorEndpoints
{
    public static IEndpointRouteBuilder MapAuthorEndpoints(this IEndpointRouteBuilder app)
    {
        // Anonymous read, like GET /api/quotes: authors ranked by number of quotes (HAVING quotes >= min).
        app.MapGet("/api/authors/leaderboard", async Task<IResult> (
            ISender sender,
            CancellationToken ct,
            int min = 2,
            int top = 10) =>
            Results.Ok(await sender.Send(new GetAuthorLeaderboardQuery(Math.Max(min, 1), Math.Clamp(top, 1, 100)), ct)));

        return app;
    }
}
