using System.Security.Claims;
using QuotesApi.Application;
using QuotesApi.Authorization;
using QuotesApi.Domain;
// using QuotesApi.Infrastructure.BackgroundJobs;
using QuotesApi.Infrastructure.Options;
using QuotesApi.Infrastructure.Auth;
using QuotesApi.Infrastructure.Http;
using QuotesApi.Infrastructure.Messaging;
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
            IQuoteRepository repository,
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
            var quotes = await repository.GetPagedAsync(page, pageSize, ct);
            logger.LogInformation(
                "GET /api/quotes returned {Count} quotes (page={Page}, size={Size})",
                quotes.Count,
                page,
                pageSize);

            // A header, so the body stays the same array. The UI needs it to show "Page 1 of N".
            response.Headers["X-Total-Count"] = (await repository.CountAsync(ct)).ToString();

            return Results.Ok(quotes);
        });

        group.MapPost("/", async Task<IResult> (
            QuoteInputRequest request,
            QuoteInputValidator validator,
            QuoteCreationService creation,
            // QuoteQueue queue,
            QuotePublisher publisher,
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
            logger.LogInformation("POST /api/quotes created quote {QuoteId}", created.Id);

            // The email is slow, so the worker sends it after we reply. CancellationToken.None: the quote is
            // already saved, so its job must be queued even if the user closes the page now.
            // await queue.AddAsync(created.Id, CancellationToken.None);

            // Tell the topic; the slow work happens later in the consumers. We do not pass ct: the quote is
            // already saved, so the news must go out even if the user closes the page now.
            await publisher.PublishAsync(new QuoteCreated(created.Id));

            return Results.Created($"/api/quotes/{created.Id}", created);
        }).RequireAuthorization(Policies.CanEditQuotes);

        group.MapGet("/{id:int}", async Task<IResult> (
            int id,
            IQuoteRepository repository,
            ILogger<QuoteEndpointsLogCategory> logger,
            CancellationToken ct) =>
        {
            var quote = await repository.GetByIdAsync(id, ct);
            if (quote is null)
            {
                logger.LogInformation("GET /api/quotes/{QuoteId} not found", id);
                return Results.NotFound();
            }

            return Results.Ok(quote);
        });

        group.MapDelete("/{id:int}", async Task<IResult> (
            int id,
            QuoteDeletionService deletion,
            ILogger<QuoteEndpointsLogCategory> logger,
            CancellationToken ct) =>
        {
            var deleted = await deletion.DeleteAsync(id, ct);
            if (!deleted)
            {
                logger.LogInformation("DELETE /api/quotes/{QuoteId} not found", id);
                return Results.NotFound();
            }

            logger.LogInformation("DELETE /api/quotes/{QuoteId} succeeded", id);
            return Results.NoContent();
        }).RequireAuthorization(Policies.CanEditQuotes, Policies.CanDeleteOwnQuote);

        return app;
    }

    private static Dictionary<string, string[]> ToValidationErrors(IEnumerable<DomainError> errors) =>
        errors
            .GroupBy(e => e.Field ?? string.Empty)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());
}

public sealed record QuoteInputRequest(string? Author, string? Text);