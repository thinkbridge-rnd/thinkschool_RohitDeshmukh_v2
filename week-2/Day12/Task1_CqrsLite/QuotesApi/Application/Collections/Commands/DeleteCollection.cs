using MediatR;
using QuotesApi.Repositories;

namespace QuotesApi.Application.Collections.Commands;

/// <summary>"Delete this collection". The answer is true when it existed, false when there was nothing to delete (the endpoint maps that to 404).</summary>
public sealed record DeleteCollectionCommand(Guid CollectionId) : IRequest<bool>;

public sealed class DeleteCollectionHandler(ICollectionRepository collections)
    : IRequestHandler<DeleteCollectionCommand, bool>
{
    // No async/await: nothing happens after the repository call, so its task is returned as is.
    public Task<bool> Handle(DeleteCollectionCommand command, CancellationToken ct) =>
        collections.DeleteAsync(command.CollectionId, ct);
}
