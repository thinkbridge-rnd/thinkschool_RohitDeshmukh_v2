using System.ComponentModel;
using Microsoft.Extensions.Caching.Hybrid;
using QuotesApi.Repositories;

namespace QuotesApi.Infrastructure.Caching;

/// <summary>A quote as the list shows it. Quote itself has private setters, so it could not be read back from the cache.</summary>
public sealed record QuoteListItem(int Id, string Author, string Text, DateTime CreatedAt, bool IsDeleted);

/// <summary>One page and the total count, cached together. Immutable, so every request can share the same object.</summary>
[ImmutableObject(true)]
public sealed record QuoteList(IReadOnlyList<QuoteListItem> Quotes, int TotalCount);

/// <summary>Keeps the pages of GET /api/quotes in the cache for one minute.</summary>
public sealed class QuoteListCache(HybridCache cache, IServiceScopeFactory scopes, ILogger<QuoteListCache> logger)
{
    private const string Tag = "quotes";

    // Clearing does not reach the memory of other copies of the API, so memory keeps a page for only 10 seconds.
    private static readonly HybridCacheEntryOptions Times = new()
    {
        Expiration = TimeSpan.FromMinutes(1),
        LocalCacheExpiration = TimeSpan.FromSeconds(10),
    };

    // If many requests want the same missing page, HybridCache runs LoadAsync once and they all get its result.
    public ValueTask<QuoteList> GetAsync(int page, int size, CancellationToken ct) =>
        cache.GetOrCreateAsync($"quotes:page={page}:size={size}", token => LoadAsync(page, size, token), Times,
            [Tag], ct);

    // One new or deleted quote moves the quotes on many pages and changes the total, so every page is cleared.
    // It takes no token: the change is already saved, so the clearing must finish even if the user has left.
    public async Task ClearAsync()
    {
        try
        {
            await cache.RemoveByTagAsync(Tag);
        }
        catch (Exception ex)
        {
            // Redis is down. The quote is saved, so the user must not get an error. Old pages are gone in a minute.
            logger.LogError(ex, "Could not clear the quotes list in Redis");
        }
    }

    private async ValueTask<QuoteList> LoadAsync(int page, int size, CancellationToken ct)
    {
        // Its own scope: other requests wait for this result too, so it must not depend on the request that came first.
        await using var scope = scopes.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IQuoteRepository>();

        var quotes = await repository.GetPagedAsync(page, size, ct);
        var total = await repository.CountAsync(ct);
        logger.LogInformation("Not in the cache: loaded page {Page} (size {Size}) from the database", page, size);

        return new QuoteList(
            quotes.Select(q => new QuoteListItem(q.Id, q.Author, q.Text, q.CreatedAt, q.IsDeleted)).ToList(), total);
    }
}
