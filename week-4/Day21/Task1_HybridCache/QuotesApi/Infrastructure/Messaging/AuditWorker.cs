using Azure.Messaging.ServiceBus;

namespace QuotesApi.Infrastructure.Messaging;

/// <summary>Writes one log line for each new quote.</summary>
public sealed class AuditWorker(ServiceBusClient client, IServiceScopeFactory scopes, ILogger<AuditWorker> logger)
    : QuoteCreatedWorker(client, "audit", scopes, logger)
{
    protected override Task HandleAsync(QuoteCreated created)
    {
        logger.LogInformation("Audit: quote {QuoteId} was created", created.QuoteId);
        return Task.CompletedTask;
    }
}
