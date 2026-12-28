using Microsoft.Extensions.Logging;
using QuotesApi.Infrastructure.BackgroundJobs;
using QuotesApi.Tests.Unit.Fakes;

namespace QuotesApi.Tests.Unit.Infrastructure;

public class QuoteWorkerTests
{
    [Fact]
    public async Task StopAsync_FinishesTheWaitingJobsFirst()
    {
        // Arrange
        var logs = new CapturingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(b => b.AddProvider(logs));
        var queue = new QuoteQueue();
        using var worker = new QuoteWorker(queue, loggerFactory.CreateLogger<QuoteWorker>());
        await worker.StartAsync(CancellationToken.None);
        foreach (var id in new[] { 1, 2, 3 }) await queue.AddAsync(id, CancellationToken.None);

        // Act
        await worker.StopAsync(CancellationToken.None);

        // Assert
        logs.Entries.Select(e => e.Message).Where(m => m.StartsWith("Email sent")).Should().Equal(
            "Email sent for quote 1", "Email sent for quote 2", "Email sent for quote 3");
    }

    [Fact]
    public async Task StopAsync_WhenTimeIsUp_StopsAndLogsWhatWasLost()
    {
        // Arrange
        var logs = new CapturingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(b => b.AddProvider(logs));
        var queue = new QuoteQueue();
        using var worker = new QuoteWorker(queue, loggerFactory.CreateLogger<QuoteWorker>());
        await worker.StartAsync(CancellationToken.None);
        foreach (var id in new[] { 1, 2, 3 }) await queue.AddAsync(id, CancellationToken.None);

        // Act: 2.5 seconds is enough for one job, not three
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(2.5));
        await worker.StopAsync(limit.Token);

        // Assert
        logs.Entries.Select(e => e.Message).Should().Contain("Time is up. Lost: the current job and 1 waiting");
    }
}
