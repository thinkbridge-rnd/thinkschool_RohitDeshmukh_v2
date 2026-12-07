using Microsoft.EntityFrameworkCore;
using QuotesApi.Models;
using QuotesApi.Data;

namespace QuotesApi.Repositories;

public sealed class QuoteRepository(
    QuotesDbContext db,
    ILogger<QuoteRepository> logger) : IQuoteRepository
{
    public async Task<IReadOnlyList<Quote>> GetPagedAsync(
        int page,
        int size,
        CancellationToken ct = default
    )
    {
        varSafePage
    }
}
