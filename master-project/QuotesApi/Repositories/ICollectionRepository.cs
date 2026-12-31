using QuotesApi.Domain.Collections;

namespace QuotesApi.Repositories;

public interface ICollectionRepository
{
    /// <summary>Loads the full aggregate (including items), tracked for modification.</summary>
    Task<Collection?> GetByIdAsync(Guid id, CancellationToken ct);
    /// <summary>The owner's collections, by name. Read only: not tracked.</summary>
    Task<IReadOnlyList<Collection>> GetByOwnerAsync(string ownerId, CancellationToken ct);
    /// <summary>Loads every collection that contains the quote, tracked for modification.</summary>
    Task<IReadOnlyList<Collection>> GetContainingQuoteAsync(int quoteId, CancellationToken ct);
    Task AddAsync(Collection collection, CancellationToken ct);
    Task UpdateAsync(Collection collection, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
