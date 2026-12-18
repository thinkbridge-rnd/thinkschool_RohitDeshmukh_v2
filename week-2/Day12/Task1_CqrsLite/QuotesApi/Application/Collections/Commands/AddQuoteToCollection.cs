using MediatR;
using QuotesApi.Domain;
using QuotesApi.Domain.Collections;
using QuotesApi.Repositories;

namespace QuotesApi.Application.Collections.Commands;

/// <summary>
/// A command is only data: "add this quote to that collection". IRequest (no type argument) is the MediatR marker that says
/// "send me to a handler; there is no answer". Whoever wants to see the result asks the read side (GetCollectionQuery).
/// </summary>
public sealed record AddQuoteToCollectionCommand(Guid CollectionId, int QuoteId) : IRequest;

/// <summary>
/// Handles exactly one use case. The rules (no duplicates, max 50 items) live in Collection.AddItem;
/// this class only orchestrates: load, check the other aggregate, call the domain method, save.
/// </summary>
public sealed class AddQuoteToCollectionHandler(
    ICollectionRepository collections,
    IQuoteRepository quotes,
    IClock clock,
    ILogger<AddQuoteToCollectionHandler> logger) : IRequestHandler<AddQuoteToCollectionCommand>
{
    public async Task Handle(AddQuoteToCollectionCommand command, CancellationToken ct)
    {
        // 1. Load the write model (the full aggregate, tracked, so EF can save the change).
        var collection = await collections.GetByIdAsync(command.CollectionId, ct)
            ?? throw new DomainException(
                DomainErrorCode.CollectionNotFound,
                $"Collection {command.CollectionId} was not found.");

        // 2. Cross-aggregate check belongs in the application layer, not inside the aggregate.
        if (await quotes.GetByIdAsync(command.QuoteId, ct) is null)
        {
            throw new DomainException(
                DomainErrorCode.QuoteNotFound,
                $"Quote {command.QuoteId} was not found.");
        }

        // 3. The domain enforces its own invariants (duplicate quote, collection full).
        collection.AddItem(command.QuoteId, clock.UtcNow.UtcDateTime);

        // 4. Save. The repository turns concurrency conflicts and duplicate-key races into DomainExceptions.
        await collections.UpdateAsync(collection, ct);

        logger.LogInformation(
            "Added quote {QuoteId} to collection {CollectionId}", command.QuoteId, command.CollectionId);
    }
}