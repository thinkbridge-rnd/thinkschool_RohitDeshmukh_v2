using Azure.Messaging.ServiceBus;

namespace QuotesApi.Infrastructure.Messaging;

/// <summary>The news we send: "a quote was created". Only the id; a consumer can load the rest itself.</summary>
public sealed record QuoteCreated(int QuoteId);

/// <summary>Sends the news to the "quote-created" topic. It does not know who listens.</summary>
public sealed class QuotePublisher(ServiceBusSender sender, ILogger<QuotePublisher> logger)
{
    public const string Topic = "quote-created";

    public async Task PublishAsync(QuoteCreated created)
    {
        var message = new ServiceBusMessage(BinaryData.FromObjectAsJson(created))
        {
            // The same quote always gets the same id, so a consumer can see that it already handled it.
            MessageId = $"quote-created-{created.QuoteId}",
        };

        // Service Bus retries on its own, but the user is waiting for our reply, so give up after 3 seconds.
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            // WaitAsync makes the limit strict: a slow login to Azure ignores the token.
            await sender.SendMessageAsync(message, limit.Token).WaitAsync(limit.Token);
            logger.LogInformation("Published {MessageId}", message.MessageId);
        }
        catch (Exception ex)
        {
            // The quote is already saved, so the user must not get an error. But this message is lost.
            logger.LogError(ex, "Could not publish {MessageId}", message.MessageId);
        }
    }
}
