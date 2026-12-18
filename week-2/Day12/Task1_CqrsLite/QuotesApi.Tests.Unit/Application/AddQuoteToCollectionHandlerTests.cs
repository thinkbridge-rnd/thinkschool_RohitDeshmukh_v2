using Microsoft.Extensions.Logging.Abstractions;
using QuotesApi.Application.Collections.Commands;
using QuotesApi.Domain;
using QuotesApi.Domain.Collections;
using QuotesApi.Domain.Quotes;
using QuotesApi.Repositories;
using QuotesApi.Tests.Unit.Fakes;

namespace QuotesApi.Tests.Unit.Application;

public class AddQuoteToCollectionHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HandleAsync_ExistingQuote_StampsTheItemWithTheClockTimeAndSaves()
    {
        // Arrange
        var collection = Collection.Create("Favourites", "local|1");
        var collections = Substitute.For<ICollectionRepository>();
        collections.GetByIdAsync(collection.Id, Arg.Any<CancellationToken>()).Returns(collection);
        var quotes = Substitute.For<IQuoteRepository>();
        quotes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(Quote.Create("Ada", "Text", Now).Value);
        var handler = new AddQuoteToCollectionHandler(collections, quotes, new FakeClock(Now), NullLogger<AddQuoteToCollectionHandler>.Instance);

        // Act
        var updated = await handler.HandleAsync(new AddQuoteToCollectionCommand(collection.Id, 5), CancellationToken.None);

        // Assert
        updated.Items.Should().ContainSingle().Which.Should().Be(new CollectionItem(5, Now.UtcDateTime));
        await collections.Received(1).UpdateAsync(collection, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_UnknownQuote_ThrowsQuoteNotFoundAndSavesNothing()
    {
        // Arrange
        var collection = Collection.Create("Favourites", "local|1");
        var collections = Substitute.For<ICollectionRepository>();
        collections.GetByIdAsync(collection.Id, Arg.Any<CancellationToken>()).Returns(collection);
        var quotes = Substitute.For<IQuoteRepository>();
        var handler = new AddQuoteToCollectionHandler(collections, quotes, new FakeClock(Now), NullLogger<AddQuoteToCollectionHandler>.Instance);

        // Act
        var act = () => handler.HandleAsync(new AddQuoteToCollectionCommand(collection.Id, 99), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(DomainErrorCode.QuoteNotFound);
        collection.Items.Should().BeEmpty();
        await collections.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task HandleAsync_UnknownCollection_ThrowsCollectionNotFound()
    {
        // Arrange
        var collections = Substitute.For<ICollectionRepository>();
        var quotes = Substitute.For<IQuoteRepository>();
        var handler = new AddQuoteToCollectionHandler(collections, quotes, new FakeClock(Now), NullLogger<AddQuoteToCollectionHandler>.Instance);

        // Act
        var act = () => handler.HandleAsync(new AddQuoteToCollectionCommand(Guid.NewGuid(), 5), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(DomainErrorCode.CollectionNotFound);
    }

    [Fact]
    public async Task HandleAsync_QuoteAlreadyInTheCollection_ThrowsDuplicateQuote()
    {
        // Arrange
        var collection = Collection.Create("Favourites", "local|1");
        collection.AddItem(5, Now.UtcDateTime);
        var collections = Substitute.For<ICollectionRepository>();
        collections.GetByIdAsync(collection.Id, Arg.Any<CancellationToken>()).Returns(collection);
        var quotes = Substitute.For<IQuoteRepository>();
        quotes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(Quote.Create("Ada", "Text", Now).Value);
        var handler = new AddQuoteToCollectionHandler(collections, quotes, new FakeClock(Now), NullLogger<AddQuoteToCollectionHandler>.Instance);

        // Act
        var act = () => handler.HandleAsync(new AddQuoteToCollectionCommand(collection.Id, 5), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(DomainErrorCode.DuplicateQuote);
        await collections.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }
}
