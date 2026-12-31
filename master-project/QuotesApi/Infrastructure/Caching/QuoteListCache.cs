using System.ComponentModel;
using Microsoft.Extensions.Caching.Hybrid;
using QuotesApi.Repositories;

namespace QuotesApi.Infrastructure.Caching;

/// <summary>A quote as the list shows it. Redis could not read a Quote back: its setters are private.</summary>
public sealed record QuoteListItem(int Id, string Author, string Text, DateTime CreatedAt, bool IsDeleted);

/// <summary>One page and the total count. Immutable, so all requests can share one copy.</summary>
[ImmutableObject(true)]
public sealed record QuoteList(IReadOnlyList<QuoteListItem> Quotes, int TotalCount);

/// <summary>Keeps the pages of GET /api/quotes for one minute.</summary>
public sealed class QuoteListCache(HybridCache cache, IServiceScopeFactory scopes, ILogger<QuoteListCache> logger)
{
    private const string Tag = "quotes";

    // Clearing does not reach the memory of other copies of the API, so memory keeps a page only 10 seconds.
    private static readonly HybridCacheEntryOptions Times = new()
    {
        Expiration = TimeSpan.FromMinutes(1),
        LocalCacheExpiration = TimeSpan.FromSeconds(10),
    };

    // 100 requests for the same missing page run LoadAsync once and share its result.
    public ValueTask<QuoteList> GetAsync(int page, int size, CancellationToken ct) =>
        cache.GetOrCreateAsync($"quotes:page={page}:size={size}", token => LoadAsync(page, size, token), Times,
            [Tag], ct);

    // One new or deleted quote changes many pages, so all of them are cleared.
    // No CancellationToken: the change is saved, so this must finish even if the user has left.
    public async Task ClearAsync()
    {
        try
        {
            await cache.RemoveByTagAsync(Tag);
        }
        catch (Exception ex)
        {
            // Redis is down. The quote is saved, so no error for the user. Old pages are gone in a minute.
            logger.LogError(ex, "Could not clear the quotes list in Redis");
        }
    }

    private async ValueTask<QuoteList> LoadAsync(int page, int size, CancellationToken ct)
    {
        // Its own scope: other requests wait for this too, so it must not end with the first request.
        await using var scope = scopes.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IQuoteRepository>();

        var quotes = await repository.GetPagedAsync(page, size, ct);
        var total = await repository.CountAsync(ct);
        logger.LogInformation("Not in the cache: loaded page {Page} (size {Size}) from the database", page, size);

        return new QuoteList(
            quotes.Select(q => new QuoteListItem(q.Id, q.Author, q.Text, q.CreatedAt, q.IsDeleted)).ToList(), total);
    }
}
