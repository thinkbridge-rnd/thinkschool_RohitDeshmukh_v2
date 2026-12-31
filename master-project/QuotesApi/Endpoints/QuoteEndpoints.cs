using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Application;
using QuotesApi.Authorization;
using QuotesApi.Data;
using QuotesApi.Domain;
using QuotesApi.Infrastructure.Caching;
using QuotesApi.Infrastructure.Options;
using QuotesApi.Infrastructure.Auth;
using QuotesApi.Infrastructure.Http;
using QuotesApi.Infrastructure.Observability;
using QuotesApi.Infrastructure.Time;
using Microsoft.Extensions.Options;
using QuotesApi.Domain.Quotes;
using QuotesApi.Domain.Users;
using QuotesApi.Repositories;

namespace QuotesApi.Endpoints;

public sealed class QuoteEndpointsLogCategory;

public static class QuoteEndpoints
{
    public static IEndpointRouteBuilder MapQuoteEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/quotes");
        group.MapGet("/", async Task<IResult> (
            QuoteListCache cache,
            IOptionsSnapshot<PagingOptions> paging,
            ILogger<QuoteEndpointsLogCategory> logger,
            HttpResponse response,
            CancellationToken ct,
            int page = 1,
            int? size = null) =>
        {
            // IOptionsSnapshot: bound again for each request, so an edit to Paging in appsettings.json
            // applies to the next request without a restart.
            var pageSize = paging.Value.Resolve(size);
            var list = await cache.GetAsync(Math.Max(1, page), pageSize, ct);
            logger.LogInformation(
                "GET /api/quotes returned {Count} quotes (page={Page}, size={Size})",
                list.Quotes.Count,
                page,
                pageSize);

            // A header, so the body stays the same array. The UI needs it to show "Page 1 of N".
            response.Headers["X-Total-Count"] = list.TotalCount.ToString();

            return Results.Ok(list.Quotes);
        });

        group.MapPost("/", async Task<IResult> (
            QuoteInputRequest request,
            QuoteInputValidator validator,
            QuoteCreationService creation,
            QuoteListCache cache,
            ClaimsPrincipal user,
            ILogger<QuoteEndpointsLogCategory> logger,
            CancellationToken ct) =>
        {
            var errors = validator.Validate(request);
            if (errors.Count > 0)
            {
                logger.LogWarning("Rejected invalid POST /api/quotes payload");
                return Results.ValidationProblem(errors);
            }

            // The validator only catches blanks; Quote.Create is the authority on every rule (e.g. length).
            var result = await creation.CreateAsync(request.Author, request.Text, user.GetOwnerKey(), ct);
            if (result.IsFailure)
            {
                logger.LogWarning(
                    "Rejected POST /api/quotes: {Errors}",
                    string.Join("; ", result.Errors));
                return Results.ValidationProblem(ToValidationErrors(result.Errors));
            }

            var created = result.Value;
            await cache.ClearAsync();
            logger.LogInformation("POST /api/quotes created quote {QuoteId}", created.Id);

            return Results.Created($"/api/quotes/{created.Id}", created);
        }).RequireAuthorization(Policies.CanEditQuotes);

        group.MapGet("/{id:int}", async Task<IResult> (
            int id,
            IQuoteRepository repository,
            QuotesDbContext db,
            ClaimsPrincipal user,
            HttpRequest request,
            ILogger<QuoteEndpointsLogCategory> logger,
            CancellationToken ct) =>
        {
            // An expired token: 401 makes the app renew it. Else the owner would see Mine = false.
            if (request.Headers.Authorization.Count > 0 && user.Identity?.IsAuthenticated != true)
            {
                return Results.Unauthorized();
            }

            var quote = await repository.GetByIdAsync(id, ct);
            if (quote is null)
            {
                logger.LogInformation("GET /api/quotes/{QuoteId} not found", id);
                return Results.NotFound();
            }

            var mine = quote.OwnerId is not null && quote.OwnerId == user.GetOwnerKey();
            return Results.Ok(new QuoteDetailResponse(
                quote.Id, quote.Author, quote.Text, quote.CreatedAt, quote.IsDeleted,
                await GetCreatorNameAsync(quote.OwnerId, db, ct), mine));
        });

        group.MapDelete("/{id:int}", async Task<IResult> (
            int id,
            QuoteDeletionService deletion,
            QuoteListCache cache,
            ILogger<QuoteEndpointsLogCategory> logger,
            CancellationToken ct) =>
        {
            var deleted = await deletion.DeleteAsync(id, ct);
            if (!deleted)
            {
                logger.LogInformation("DELETE /api/quotes/{QuoteId} not found", id);
                return Results.NotFound();
            }

            await cache.ClearAsync();
            logger.LogInformation("DELETE /api/quotes/{QuoteId} succeeded", id);
            return Results.NoContent();
        }).RequireAuthorization(Policies.CanEditQuotes, Policies.CanDeleteOwnQuote);

        return app;
    }

    /// <summary>The part of the email before the @. Quotes are public, so never the whole email.</summary>
    private static async Task<string?> GetCreatorNameAsync(string? ownerId, QuotesDbContext db, CancellationToken ct)
    {
        var parts = ownerId?.Split('|', 2);
        if (parts is not [var scheme, var subject]) return null;
        if (scheme == "entra") return "a Microsoft user"; // we store only their id
        if (!int.TryParse(subject, out var userId)) return null;

        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync(ct);
        return email?.Split('@')[0];
    }

    private static Dictionary<string, string[]> ToValidationErrors(IEnumerable<DomainError> errors) =>
        errors
            .GroupBy(e => e.Field ?? string.Empty)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());
}

public sealed record QuoteInputRequest(string? Author, string? Text);

/// <summary>CreatedBy: who added it, null when unknown. Mine: is that the caller?</summary>
public sealed record QuoteDetailResponse(
    int Id, string Author, string Text, DateTime CreatedAt, bool IsDeleted, string? CreatedBy, bool Mine);