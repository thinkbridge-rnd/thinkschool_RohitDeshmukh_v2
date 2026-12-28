namespace QuotesApi.Infrastructure.BackgroundJobs;

/// <summary>
/// Runs for as long as the app runs. Takes one quote id at a time from the queue and does the slow job for it,
/// so the user who added the quote does not wait.
/// </summary>
public sealed class QuoteWorker(QuoteQueue queue, ILogger<QuoteWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var quoteId in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendEmailAsync(quoteId, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // One bad job must not stop the worker. Without this catch, the error would stop the whole app.
                logger.LogError(ex, "Job for quote {QuoteId} failed", quoteId);
            }
        }
    }

    // .NET calls this when the app is closing. ct is cancelled when the time limit (30 seconds) is over.
    public override async Task StopAsync(CancellationToken ct)
    {
        logger.LogInformation("Stopping. Jobs still waiting: {Count}", queue.Count);
        queue.Close();

        // Let ExecuteAsync finish the waiting jobs, but only until the time limit.
        var work = ExecuteTask ?? Task.CompletedTask;
        await Task.WhenAny(work, Task.Delay(Timeout.Infinite, ct));

        if (!work.IsCompleted)
            logger.LogWarning("Time is up. Lost: the current job and {Count} waiting", queue.Count);

        // Only now is stoppingToken cancelled, so a job is cut off only when the time is over.
        await base.StopAsync(ct);
    }

    // Pretend email: 2 seconds of waiting stands in for a slow mail server.
    private async Task SendEmailAsync(int quoteId, CancellationToken ct)
    {
        logger.LogInformation("Sending email for quote {QuoteId}", quoteId);
        await Task.Delay(TimeSpan.FromSeconds(2), ct);
        logger.LogInformation("Email sent for quote {QuoteId}", quoteId);
    }
}
