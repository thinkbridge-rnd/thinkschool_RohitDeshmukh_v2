using Microsoft.EntityFrameworkCore;
using QuotesApi.Application;
using QuotesApi.Data;

namespace QuotesApi.Infrastructure.Messaging;

/// <summary>Every 5 seconds: sends the outbox rows that are not sent yet, oldest first.</summary>
public sealed class OutboxRelay(IServiceScopeFactory scopes, QuotePublisher publisher, ILogger<OutboxRelay> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SendUnsentAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Nothing is lost: the next round tries the same rows again.
                logger.LogError(ex, "Outbox relay failed, will try again");
            }
        }
    }

    public async Task SendUnsentAsync(CancellationToken ct)
    {
        // A DbContext must be short-lived, so each round gets a new one.
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();

        var rows = await db.OutboxMessages.Where(o => o.SentAt == null).OrderBy(o => o.Id).Take(50).ToListAsync(ct);
        foreach (var row in rows)
        {
            await publisher.PublishAsync(new QuoteCreated(row.QuoteId), ct);

            // Marked after the send. A crash in between sends it twice, and the worker skips the second copy.
            // No ct: it is sent, so save that even while the app is closing.
            row.SentAt = clock.UtcNow.UtcDateTime;
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }
}
