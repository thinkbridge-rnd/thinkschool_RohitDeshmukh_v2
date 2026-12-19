using System.Security.Claims;
using MediatR;
using QuotesApi.Application.Collections.Commands;
using QuotesApi.Application.Collections.Queries;
using QuotesApi.Authorization;

namespace QuotesApi.Endpoints;

/// <summary>
/// Endpoints only translate HTTP to a MediatR command (write) or query (read) and back.
/// After a command the endpoint asks a query for the response body: commands return no aggregate. The CancellationToken
/// parameter is bound to HttpContext.RequestAborted, so a client disconnect cancels the work
/// all the way down to the SQL command. Invariant violations surface as DomainException and
/// are mapped by DomainExceptionHandler; a cancelled request ends with 499 (see Program.cs).
/// </summary>
public static class CollectionEndpoints
{
    public static IEndpointRouteBuilder MapCollectionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/collections");

        group.MapPost("/", async Task<IResult> (
            CreateCollectionRequest request,
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            // The owner is the caller. It is never taken from the request body.
            var owner = user.GetOwnerKey();
            if (owner is null)
            {
                return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "The token has no subject to own a collection.");
            }

            var id = await sender.Send(new CreateCollectionCommand(request.Name, owner), ct);
            var view = await sender.Send(new GetCollectionQuery(id), ct);
            return Results.Created($"/api/collections/{id}", CollectionResponse.From(view!));
        }).RequireAuthorization(Policies.CanEditQuotes);

        // READ: the caller's own collections, one page at a time (GetMyCollectionsQuery, a LINQ read model).
        group.MapGet("/", async Task<IResult> (
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct,
            int page = 1,
            int size = 10) =>
        {
            var owner = user.GetOwnerKey();
            if (owner is null)
            {
                return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "The token has no subject.");
            }

            var result = await sender.Send(new GetMyCollectionsQuery(owner, Math.Max(page, 1), Math.Clamp(size, 1, 50)), ct);
            return Results.Ok(result);
        }).RequireAuthorization();

        group.MapGet("/{id:guid}", async Task<IResult> (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var view = await sender.Send(new GetCollectionQuery(id), ct);
            return view is null
                ? Results.NotFound()
                : Results.Ok(CollectionResponse.From(view));
        });

        group.MapGet("/{id:guid}/quotes", async Task<IResult> (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var quotes = await sender.Send(new GetCollectionQuotesQuery(id), ct);
            return quotes is null ? Results.NotFound() : Results.Ok(quotes);
        });

        // Same read as /quotes, answered by the Dapper handler. Kept side by side so the two can be timed against each other.
        group.MapGet("/{id:guid}/quotes-dapper", async Task<IResult> (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var quotes = await sender.Send(new GetCollectionQuotesDapperQuery(id), ct);
            return quotes is null ? Results.NotFound() : Results.Ok(quotes);
        });

        group.MapDelete("/{id:guid}", async Task<IResult> (
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var deleted = await sender.Send(new DeleteCollectionCommand(id), ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization(Policies.CanEditQuotes, Policies.CanModifyOwnCollection);

        group.MapPost("/{id:guid}/items", async Task<IResult> (
            Guid id,
            AddCollectionItemRequest request,
            ISender sender,
            CancellationToken ct) =>
        {
            await sender.Send(new AddQuoteToCollectionCommand(id, request.QuoteId), ct);
            var view = await sender.Send(new GetCollectionQuery(id), ct);
            return Results.Ok(CollectionResponse.From(view!));
        }).RequireAuthorization(Policies.CanEditQuotes, Policies.CanModifyOwnCollection);

        group.MapDelete("/{id:guid}/items/{quoteId:int}", async Task<IResult> (
            Guid id,
            int quoteId,
            ISender sender,
            CancellationToken ct) =>
        {
            await sender.Send(new RemoveQuoteFromCollectionCommand(id, quoteId), ct);
            return Results.NoContent();
        }).RequireAuthorization(Policies.CanEditQuotes, Policies.CanModifyOwnCollection);

        return app;
    }
}

public sealed record CreateCollectionRequest(string? Name);

public sealed record AddCollectionItemRequest(int QuoteId);

public sealed record CollectionItemResponse(int QuoteId, DateTime AddedAt);

public sealed record CollectionResponse(
    Guid Id,
    string Name,
    IReadOnlyList<CollectionItemResponse> Items)
{
    public static CollectionResponse From(CollectionView view) => new(
        view.Id,
        view.Name,
        view.Items.Select(i => new CollectionItemResponse(i.QuoteId, i.AddedAt)).ToList());
}
