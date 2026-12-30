using Azure.Messaging.ServiceBus;

namespace QuotesApi.Infrastructure.Messaging;

/// <summary>The news we send: "a quote was created". Only the id; a consumer can load the rest itself.</summary>
public sealed record QuoteCreated(int QuoteId);

/// <summary>Sends the news to the "quote-created" topic. It does not know who listens.</summary>
public sealed class QuotePublisher(ServiceBusSender sender, ILogger<QuotePublisher> logger)
{
    public const string Topic = "quote-created";

    /// <summary>If Service Bus does not accept the message, this throws and the outbox row stays unsent.</summary>
    public async Task PublishAsync(QuoteCreated created, CancellationToken ct)
    {
        var message = new ServiceBusMessage(BinaryData.FromObjectAsJson(created))
        {
            // The same quote always gets the same id, so a consumer can see that it already handled it.
            MessageId = $"quote-created-{created.QuoteId}",
        };

        await sender.SendMessageAsync(message, ct);
        logger.LogInformation("Published {MessageId}", message.MessageId);
    }
}
