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
    public async Task Handle_ExistingQuote_StampsTheItemWithTheClockTimeAndSaves()
    {
        // Arrange
        var collection = Collection.Create("Favourites", "local|1");
        var collections = Substitute.For<ICollectionRepository>();
        collections.GetByIdAsync(collection.Id, Arg.Any<CancellationToken>()).Returns(collection);
        var quotes = Substitute.For<IQuoteRepository>();
        quotes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(Quote.Create("Ada", "Text", Now).Value);
        var handler = new AddQuoteToCollectionHandler(collections, quotes, new FakeClock(Now), NullLogger<AddQuoteToCollectionHandler>.Instance);

        // Act
        await handler.Handle(new AddQuoteToCollectionCommand(collection.Id, 5), CancellationToken.None);

        // Assert
        collection.Items.Should().ContainSingle().Which.Should().Be(new CollectionItem(5, Now.UtcDateTime));
        await collections.Received(1).UpdateAsync(collection, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownQuote_ThrowsQuoteNotFoundAndSavesNothing()
    {
        // Arrange
        var collection = Collection.Create("Favourites", "local|1");
        var collections = Substitute.For<ICollectionRepository>();
        collections.GetByIdAsync(collection.Id, Arg.Any<CancellationToken>()).Returns(collection);
        var quotes = Substitute.For<IQuoteRepository>();
        var handler = new AddQuoteToCollectionHandler(collections, quotes, new FakeClock(Now), NullLogger<AddQuoteToCollectionHandler>.Instance);

        // Act
        var act = () => handler.Handle(new AddQuoteToCollectionCommand(collection.Id, 99), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(DomainErrorCode.QuoteNotFound);
        collection.Items.Should().BeEmpty();
        await collections.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task Handle_UnknownCollection_ThrowsCollectionNotFound()
    {
        // Arrange
        var collections = Substitute.For<ICollectionRepository>();
        var quotes = Substitute.For<IQuoteRepository>();
        var handler = new AddQuoteToCollectionHandler(collections, quotes, new FakeClock(Now), NullLogger<AddQuoteToCollectionHandler>.Instance);

        // Act
        var act = () => handler.Handle(new AddQuoteToCollectionCommand(Guid.NewGuid(), 5), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(DomainErrorCode.CollectionNotFound);
    }

    [Fact]
    public async Task Handle_QuoteAlreadyInTheCollection_ThrowsDuplicateQuote()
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
        var act = () => handler.Handle(new AddQuoteToCollectionCommand(collection.Id, 5), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(DomainErrorCode.DuplicateQuote);
        await collections.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }
}
