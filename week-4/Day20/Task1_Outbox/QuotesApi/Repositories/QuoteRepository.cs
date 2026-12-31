using Microsoft.EntityFrameworkCore;
using QuotesApi.Domain.Quotes;
using QuotesApi.Domain.Users;
using QuotesApi.Data;
using QuotesApi.Infrastructure.Messaging;

namespace QuotesApi.Repositories;

public sealed class QuoteRepository(
    QuotesDbContext db,
    ILogger<QuoteRepository> logger) : IQuoteRepository
{
    // The query filter in QuotesDbContext already leaves out deleted quotes.
    public Task<int> CountAsync(CancellationToken ct) => db.Quotes.CountAsync(ct);

    public async Task<IReadOnlyList<Quote>> GetPagedAsync(
        int page,
        int size,
        CancellationToken ct
    )
    {
        var safePage = Math.Max(1, page);
        // The endpoint caps the size (Paging:MaxPageSize); this only guards against nonsense from other callers.
        var safeSize = Math.Max(1, size);

        var quotes = await db.Quotes
            .AsNoTracking()
            .OrderBy(q => q.Id)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .ToListAsync(ct);

        logger.LogInformation(
            "Fetched {Count} quotes for page {Page} with size {Size}",
            quotes.Count,
            safePage,
            safeSize);

        return quotes;
    }

    public async Task<Quote?> GetByIdAsync(int id, CancellationToken ct)
    {
        return await db.Quotes
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == id, ct);
    }

    public async Task<IReadOnlyList<Quote>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
    {

        var quotes = await db.Quotes
            .AsNoTracking()
            .Where(q => ids.Contains(q.Id))
            .ToListAsync(ct);

        logger.LogInformation(
            "Fetched {Count} quotes for {RequestedCount} requested ids",
            quotes.Count,
            ids.Count);

        return quotes;
    }
    public async Task<Quote> AddAsync(Quote quote, CancellationToken ct)
    {
        db.Quotes.Add(quote);
        db.OutboxMessages.Add(new OutboxMessage { Quote = quote, CreatedAt = quote.CreatedAt });

        // One SaveChanges is one transaction: the quote and its outbox row are both saved, or neither is.
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Inserted quote {QuoteId} by {Author}", quote.Id, quote.Author);
        return quote;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        // The soft-delete query filter hides already-deleted quotes, so they return false here.
        var existing = await db.Quotes.FirstOrDefaultAsync(q => q.Id == id, ct);
        if (existing is null)
        {
            return false;
        }

        existing.Delete();
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Soft-deleted quote {QuoteId}", id);
        return true;
    }
}
