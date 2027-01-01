using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using QuotesApi.Infrastructure.Messaging;

namespace QuotesApi.Tests;

public static class ServiceBusTestSupport
{
    /// <summary>A fake sender, no workers and no relay, so tests need no running Service Bus.</summary>
    public static void UseFakeServiceBus(this IServiceCollection services, ServiceBusSender? sender = null)
    {
        services.AddSingleton(sender ?? Substitute.For<ServiceBusSender>());

        var workers = services.Where(s => s.ImplementationType == typeof(OutboxRelay)
            || typeof(QuoteCreatedWorker).IsAssignableFrom(s.ImplementationType)).ToList();
        workers.ForEach(w => services.Remove(w));
    }
}
