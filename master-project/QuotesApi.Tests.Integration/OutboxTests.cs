using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using QuotesApi.Data;
using QuotesApi.Endpoints;
using QuotesApi.Infrastructure.Messaging;

namespace QuotesApi.Tests.Integration;

/// <summary>A quote and its outbox row are saved together or not at all, and the relay sends every row.</summary>
public class OutboxTests
{
    [Fact]
    public async Task PostQuote_SavesOneUnsentOutboxRow_ForThatQuote()
    {
        // Arrange
        using var factory = new QuotesApiFactory();
        using var client = await factory.NewAuthenticatedClientAsync();

        // Act
        var response = await client.PostAsJsonAsync("/api/quotes", new QuoteInputRequest("Ada", "Hello"));

        // Assert
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        using var scope = factory.Services.CreateScope();
        var row = await scope.ServiceProvider.GetRequiredService<QuotesDbContext>().OutboxMessages.SingleAsync();
        row.QuoteId.Should().Be(id);
        row.SentAt.Should().BeNull();
    }

    [Fact]
    public async Task PostQuote_OutboxRowCannotBeSaved_QuoteIsNotSavedEither()
    {
        // Arrange: without its table, the outbox insert must fail
        using var factory = new QuotesApiFactory();
        using var client = await factory.NewAuthenticatedClientAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();
        await db.Database.ExecuteSqlRawAsync("DROP TABLE OutboxMessages");

        // Act
        var response = await client.PostAsJsonAsync("/api/quotes", new QuoteInputRequest("Ada", "Hello"));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        (await db.Quotes.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Relay_SendsEachRowOnce_WithTheQuoteIdInItsMessageId()
    {
        // Arrange
        using var factory = new QuotesApiFactory();
        using var client = await factory.NewAuthenticatedClientAsync();
        var response = await client.PostAsJsonAsync("/api/quotes", new QuoteInputRequest("Ada", "Hello"));
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var relay = ActivatorUtilities.CreateInstance<OutboxRelay>(factory.Services);

        // Act: the second round must find nothing to do
        await relay.SendUnsentAsync(default);
        await relay.SendUnsentAsync(default);

        // Assert
        factory.Sender.ReceivedCalls().Should().ContainSingle();
        await factory.Sender.Received(1).SendMessageAsync(
            Arg.Is<ServiceBusMessage>(m =>
                m.MessageId == $"quote-created-{id}" && m.Body.ToString() == $"{{\"QuoteId\":{id}}}"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ServiceBusIsDown_RowStaysUnsent_AndIsSentWhenItIsBack()
    {
        // Arrange
        using var factory = new QuotesApiFactory();
        using var client = await factory.NewAuthenticatedClientAsync();
        var relay = ActivatorUtilities.CreateInstance<OutboxRelay>(factory.Services);
        using var scope = factory.Services.CreateScope();
        var unsent = scope.ServiceProvider.GetRequiredService<QuotesDbContext>().OutboxMessages.Where(o => o.SentAt == null);
        factory.Sender.SendMessageAsync(default!, default).ReturnsForAnyArgs(
            Task.FromException(new ServiceBusException("down", ServiceBusFailureReason.ServiceCommunicationProblem)),
            Task.CompletedTask);

        // Act + Assert: the user gets a success, and the message waits in the outbox
        var response = await client.PostAsJsonAsync("/api/quotes", new QuoteInputRequest("Ada", "Hello"));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        await FluentActions.Awaiting(() => relay.SendUnsentAsync(default)).Should().ThrowAsync<ServiceBusException>();
        (await unsent.CountAsync()).Should().Be(1);

        // Service Bus is back
        await relay.SendUnsentAsync(default);
        (await unsent.CountAsync()).Should().Be(0);
    }
}
