using Microsoft.Extensions.Logging.Abstractions;
using QuotesApi.Application.Collections.Commands;
using QuotesApi.Domain;
using QuotesApi.Domain.Collections;
using QuotesApi.Repositories;

namespace QuotesApi.Tests.Unit.Application;

/// <summary>The other write-side handlers: create, remove a quote, delete. (Add has its own test class.)</summary>
public class CollectionCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Create_ValidInput_SavesTheNewCollectionAndReturnsItsId()
    {
        // Arrange
        var collections = Substitute.For<ICollectionRepository>();
        var handler = new CreateCollectionHandler(collections, NullLogger<CreateCollectionHandler>.Instance);

        // Act
        var id = await handler.Handle(new CreateCollectionCommand("  Favourites  ", "local|1"), CancellationToken.None);

        // Assert
        await collections.Received(1).AddAsync(
            Arg.Is<Collection>(c => c.Id == id && c.Name == "Favourites" && c.OwnerId == "local|1"),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("  ")]
    public async Task Create_NameTooShort_ThrowsInvalidNameAndSavesNothing(string name)
    {
        // Arrange
        var collections = Substitute.For<ICollectionRepository>();
        var handler = new CreateCollectionHandler(collections, NullLogger<CreateCollectionHandler>.Instance);

        // Act
        var act = () => handler.Handle(new CreateCollectionCommand(name, "local|1"), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(DomainErrorCode.InvalidName);
        await collections.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task RemoveQuote_ItemPresent_RemovesItAndSaves()
    {
        // Arrange
        var collection = Collection.Create("Favourites", "local|1");
        collection.AddItem(5, Now.UtcDateTime);
        var collections = Substitute.For<ICollectionRepository>();
        collections.GetByIdAsync(collection.Id, Arg.Any<CancellationToken>()).Returns(collection);
        var handler = new RemoveQuoteFromCollectionHandler(collections, NullLogger<RemoveQuoteFromCollectionHandler>.Instance);

        // Act
        await handler.Handle(new RemoveQuoteFromCollectionCommand(collection.Id, 5), CancellationToken.None);

        // Assert
        collection.Items.Should().BeEmpty();
        await collections.Received(1).UpdateAsync(collection, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RemoveQuote_ItemMissing_ThrowsItemNotFound()
    {
        // Arrange
        var collection = Collection.Create("Favourites", "local|1");
        var collections = Substitute.For<ICollectionRepository>();
        collections.GetByIdAsync(collection.Id, Arg.Any<CancellationToken>()).Returns(collection);
        var handler = new RemoveQuoteFromCollectionHandler(collections, NullLogger<RemoveQuoteFromCollectionHandler>.Instance);

        // Act
        var act = () => handler.Handle(new RemoveQuoteFromCollectionCommand(collection.Id, 5), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(DomainErrorCode.ItemNotFound);
    }

    [Fact]
    public async Task RemoveQuote_UnknownCollection_ThrowsCollectionNotFound()
    {
        // Arrange
        var handler = new RemoveQuoteFromCollectionHandler(
            Substitute.For<ICollectionRepository>(), NullLogger<RemoveQuoteFromCollectionHandler>.Instance);

        // Act
        var act = () => handler.Handle(new RemoveQuoteFromCollectionCommand(Guid.NewGuid(), 5), CancellationToken.None);

        // Assert
        (await act.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be(DomainErrorCode.CollectionNotFound);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_ReturnsWhetherTheCollectionExisted(bool existed)
    {
        // Arrange
        var id = Guid.NewGuid();
        var collections = Substitute.For<ICollectionRepository>();
        collections.DeleteAsync(id, Arg.Any<CancellationToken>()).Returns(existed);
        var handler = new DeleteCollectionHandler(collections);

        // Act
        var deleted = await handler.Handle(new DeleteCollectionCommand(id), CancellationToken.None);

        // Assert
        deleted.Should().Be(existed);
    }
}
