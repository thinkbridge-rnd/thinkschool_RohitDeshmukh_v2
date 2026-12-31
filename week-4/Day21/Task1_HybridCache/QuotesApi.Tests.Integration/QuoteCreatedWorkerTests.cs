using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using QuotesApi.Infrastructure.Messaging;

namespace QuotesApi.Tests.Integration;

/// <summary>The duplicate check, with a real database and no Service Bus.</summary>
public class QuoteCreatedWorkerTests
{
    /// <summary>Counts its calls instead of sending an email.</summary>
    private sealed class CountingWorker(QuotesApiFactory factory, string subscription) : QuoteCreatedWorker(
        Substitute.For<ServiceBusClient>(), subscription,
        factory.Services.GetRequiredService<IServiceScopeFactory>(), NullLogger.Instance)
    {
        public int Calls { get; private set; }
        public bool Fail { get; set; }

        protected override Task HandleAsync(QuoteCreated created)
        {
            Calls++;
            return Fail ? throw new InvalidOperationException("mail server down") : Task.CompletedTask;
        }
    }

    private static ServiceBusReceivedMessage Message(int quoteId) => ServiceBusModelFactory.ServiceBusReceivedMessage(
        BinaryData.FromObjectAsJson(new QuoteCreated(quoteId)), messageId: $"quote-created-{quoteId}");

    [Fact]
    public async Task SameMessageTwice_IsHandledOnce()
    {
        using var factory = new QuotesApiFactory();
        var worker = new CountingWorker(factory, "email");

        await worker.ProcessAsync(Message(1));
        await worker.ProcessAsync(Message(1));
        await worker.ProcessAsync(Message(2));

        worker.Calls.Should().Be(2); // quote 1 once, quote 2 once
    }

    [Fact]
    public async Task SameMessageInTwoSubscriptions_IsHandledByBoth()
    {
        using var factory = new QuotesApiFactory();
        var email = new CountingWorker(factory, "email");
        var audit = new CountingWorker(factory, "audit");

        await email.ProcessAsync(Message(1));
        await audit.ProcessAsync(Message(1));

        email.Calls.Should().Be(1);
        audit.Calls.Should().Be(1);
    }

    [Fact]
    public async Task FailedMessage_IsNotMarkedAsDone_SoItIsTriedAgain()
    {
        using var factory = new QuotesApiFactory();
        var worker = new CountingWorker(factory, "email") { Fail = true };
        await FluentActions.Awaiting(() => worker.ProcessAsync(Message(1))).Should().ThrowAsync<InvalidOperationException>();

        worker.Fail = false;
        await worker.ProcessAsync(Message(1));

        worker.Calls.Should().Be(2);
    }
}
