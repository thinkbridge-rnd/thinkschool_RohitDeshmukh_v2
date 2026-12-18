using MediatR;
using QuotesApi.Domain.Collections;
using QuotesApi.Repositories;

namespace QuotesApi.Application.Collections.Commands;

/// <summary>"Create a collection". Returns only the new id: a command does not hand back the aggregate.</summary>
public sealed record CreateCollectionCommand(string? Name, string OwnerId) : IRequest<Guid>;

public sealed class CreateCollectionHandler(
    ICollectionRepository collections,
    ILogger<CreateCollectionHandler> logger) : IRequestHandler<CreateCollectionCommand, Guid>
{
    public async Task<Guid> Handle(CreateCollectionCommand command, CancellationToken ct)
    {
        // The aggregate validates the name (3-80 characters) and the owner.
        var collection = Collection.Create(command.Name, command.OwnerId);
        await collections.AddAsync(collection, ct);

        logger.LogInformation("Created collection {CollectionId}", collection.Id);
        return collection.Id;
    }
}
