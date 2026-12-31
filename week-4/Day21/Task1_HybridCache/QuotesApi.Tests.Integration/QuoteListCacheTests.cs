using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using QuotesApi.Domain.Quotes;
using QuotesApi.Infrastructure.Caching;
using QuotesApi.Repositories;

namespace QuotesApi.Tests.Integration;

/// <summary>The real HybridCache with a fake, slow repository that counts how often it is asked.</summary>
public class QuoteListCacheTests
{
    private readonly IQuoteRepository _repository = Substitute.For<IQuoteRepository>();
    private readonly QuoteListCache _cache;

    public QuoteListCacheTests()
    {
        _repository.GetPagedAsync(default, default, default).ReturnsForAnyArgs(async _ =>
        {
            await Task.Delay(200);
            return (IReadOnlyList<Quote>)[Quote.Create("Ada", "Hello", DateTimeOffset.UnixEpoch).Value];
        });
        _repository.CountAsync(default).ReturnsForAnyArgs(1);

        var services = new ServiceCollection().AddLogging().AddScoped(_ => _repository).AddSingleton<QuoteListCache>();
        services.AddHybridCache();
        _cache = services.BuildServiceProvider().GetRequiredService<QuoteListCache>();
    }

    [Fact]
    public async Task HundredRequestsAtOnce_ForAMissingPage_ReadTheDatabaseOnce()
    {
        var lists = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => Task.Run(() => _cache.GetAsync(1, 10, default).AsTask())));

        lists.Should().OnlyContain(l => l.TotalCount == 1 && l.Quotes[0].Author == "Ada");
        await _repository.ReceivedWithAnyArgs(1).GetPagedAsync(default, default, default);
        await _repository.ReceivedWithAnyArgs(1).CountAsync(default);
    }

    [Fact]
    public async Task DifferentPagesAndSizes_AreCachedSeparately()
    {
        await _cache.GetAsync(1, 10, default);
        await _cache.GetAsync(2, 10, default);
        await _cache.GetAsync(1, 20, default);
        await _cache.GetAsync(1, 10, default); // the only one that is already there

        await _repository.ReceivedWithAnyArgs(3).GetPagedAsync(default, default, default);
    }
}
