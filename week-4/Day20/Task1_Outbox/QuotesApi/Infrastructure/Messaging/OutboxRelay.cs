using Microsoft.EntityFrameworkCore;
using QuotesApi.Application;
using QuotesApi.Data;

namespace QuotesApi.Infrastructure.Messaging;

/// <summary>Looks in the outbox every few seconds and sends the rows that are not sent yet, oldest first.</summary>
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
                // Nothing is lost: the rows are still unsent, so the next round tries them again.
                logger.LogError(ex, "Outbox relay failed, will try again");
            }
        }
    }

    public async Task SendUnsentAsync(CancellationToken ct)
    {
        // The relay lives as long as the app, but a DbContext must be short-lived: a new one for each round.
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();

        var rows = await db.OutboxMessages.Where(o => o.SentAt == null).OrderBy(o => o.Id).Take(50).ToListAsync(ct);
        foreach (var row in rows)
        {
            await publisher.PublishAsync(new QuoteCreated(row.QuoteId), ct);

            // Marked only after the send. A crash between these two lines sends the message again after a restart,
            // and the consumers skip the second copy. Not ct: it is already sent, so save that even while closing.
            row.SentAt = clock.UtcNow.UtcDateTime;
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }
}
