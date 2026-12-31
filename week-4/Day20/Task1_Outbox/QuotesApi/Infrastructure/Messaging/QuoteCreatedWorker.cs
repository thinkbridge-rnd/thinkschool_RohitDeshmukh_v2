using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Application;
using QuotesApi.Data;

namespace QuotesApi.Infrastructure.Messaging;

/// <summary>
/// Reads "quote created" messages from one subscription and handles them one at a time.
/// If the app runs twice, both copies read the same subscription and Service Bus shares the messages between them
/// (competing consumers).
/// </summary>
public abstract class QuoteCreatedWorker(
    ServiceBusClient client, string subscription, IServiceScopeFactory scopes, ILogger logger) : IHostedService
{
    private readonly ServiceBusProcessor _processor = client.CreateProcessor(QuotePublisher.Topic, subscription);

    protected abstract Task HandleAsync(QuoteCreated created);

    public async Task StartAsync(CancellationToken ct)
    {
        _processor.ProcessMessageAsync += OnMessageAsync;
        _processor.ProcessErrorAsync += OnErrorAsync;
        await _processor.StartProcessingAsync(ct);
    }

    // Takes no new messages and waits for the current one. The rest stay safe in Service Bus.
    public Task StopAsync(CancellationToken ct) => _processor.StopProcessingAsync(ct);

    // No error: Service Bus deletes the message. Error: it comes back, and after 3 tries it goes to the dead-letter queue.
    private Task OnMessageAsync(ProcessMessageEventArgs args) => ProcessAsync(args.Message);

    public async Task ProcessAsync(ServiceBusReceivedMessage message)
    {
        logger.LogInformation("Got {MessageId}, try {Try}", message.MessageId, message.DeliveryCount);

        // The worker lives as long as the app, but a DbContext must be short-lived: a new one for each message.
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();

        // Service Bus can deliver the same message twice. If we already finished it, do nothing.
        if (await db.ProcessedMessages.AnyAsync(p => p.Subscription == subscription && p.MessageId == message.MessageId))
        {
            logger.LogInformation("Skipped {MessageId}, already done", message.MessageId);
            return;
        }

        await HandleAsync(message.Body.ToObjectFromJson<QuoteCreated>()!);

        // Saved only after the work is done, so a failed message is tried again.
        db.ProcessedMessages.Add(new ProcessedMessage
        {
            Subscription = subscription,
            MessageId = message.MessageId,
            ProcessedAt = scope.ServiceProvider.GetRequiredService<IClock>().UtcNow.UtcDateTime,
        });
        await db.SaveChangesAsync();
    }

    private Task OnErrorAsync(ProcessErrorEventArgs args)
    {
        logger.LogError(args.Exception, "Service Bus error in {Subscription}", subscription);
        return Task.CompletedTask;
    }
}
