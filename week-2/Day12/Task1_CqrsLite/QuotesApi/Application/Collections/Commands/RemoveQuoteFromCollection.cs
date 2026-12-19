using MediatR;
using QuotesApi.Domain;
using QuotesApi.Repositories;

namespace QuotesApi.Application.Collections.Commands;

public sealed record RemoveQuoteFromCollectionCommand(Guid CollectionId, int QuoteId) : IRequest;

public sealed class RemoveQuoteFromCollectionHandler(
    ICollectionRepository collections,
    ILogger<RemoveQuoteFromCollectionHandler> logger) : IRequestHandler<RemoveQuoteFromCollectionCommand>
{
    public async Task Handle(RemoveQuoteFromCollectionCommand command, CancellationToken ct)
    {
        var collection = await collections.GetByIdAsync(command.CollectionId, ct)
            ?? throw new DomainException(
                DomainErrorCode.CollectionNotFound,
                $"Collection {command.CollectionId} was not found.");

        collection.RemoveItem(command.QuoteId); // throws ItemNotFound when the quote is not in the collection
        await collections.UpdateAsync(collection, ct);

        logger.LogInformation(
            "Removed quote {QuoteId} from collection {CollectionId}", command.QuoteId, command.CollectionId);
    }
}
