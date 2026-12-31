using Azure.Messaging.ServiceBus;

namespace QuotesApi.Infrastructure.Messaging;

/// <summary>Sends a pretend email for each new quote: 2 seconds of waiting stands in for a slow mail server.</summary>
public sealed class EmailWorker(ServiceBusClient client, IServiceScopeFactory scopes, ILogger<EmailWorker> logger)
    : QuoteCreatedWorker(client, "email", scopes, logger)
{
    protected override async Task HandleAsync(QuoteCreated created)
    {
        await Task.Delay(TimeSpan.FromSeconds(2));
        logger.LogInformation("Email sent for quote {QuoteId}", created.QuoteId);
    }
}
