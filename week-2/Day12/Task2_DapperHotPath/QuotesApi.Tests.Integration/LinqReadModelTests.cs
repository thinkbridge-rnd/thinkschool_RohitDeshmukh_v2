using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QuotesApi.Endpoints;

namespace QuotesApi.Tests.Integration;

/// <summary>The LINQ read side: summaries, paging, grouping, HAVING and the left join, all computed by the database.</summary>
public class LinqReadModelTests
{
    private static async Task<int> QuoteAsync(HttpClient client, string author)
    {
        var response = await client.PostAsJsonAsync("/api/quotes", new QuoteInputRequest(author, $"{author} says hi"));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private static async Task<Guid> CollectionAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/collections", new CreateCollectionRequest(name));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task AddAsync(HttpClient client, Guid collectionId, int quoteId) =>
        (await client.PostAsJsonAsync($"/api/collections/{collectionId}/items", new AddCollectionItemRequest(quoteId)))
            .StatusCode.Should().Be(HttpStatusCode.OK);

    [Fact]
    public async Task MyCollections_ReturnsCountsDistinctAuthorsAndLastAdded_AndAnEmptyCollectionHasNullLastAdded()
    {
        // Arrange: "Alpha" holds Ada, Ada, Alan and a quote that is deleted afterwards; "Beta" is empty.
        using var factory = new QuotesApiFactory();
        using var client = await factory.NewAuthenticatedClientAsync();
        var ada1 = await QuoteAsync(client, "Ada");
        var ada2 = await QuoteAsync(client, "Ada");
        var alan = await QuoteAsync(client, "Alan");
        var gone = await QuoteAsync(client, "Grace");
        var alpha = await CollectionAsync(client, "Alpha");
        await CollectionAsync(client, "Beta");
        var hour = 1;
        foreach (var id in new[] { ada1, ada2, alan, gone })
        {
            factory.Clock.UtcNow = factory.StartTime.AddHours(hour++);
            await AddAsync(client, alpha, id);
        }
        (await client.DeleteAsync($"/api/quotes/{gone}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Act
        var page = await client.GetFromJsonAsync<JsonElement>("/api/collections?page=1&size=10");

        // Assert
        page.GetProperty("total").GetInt32().Should().Be(2);
        var items = page.GetProperty("items").EnumerateArray().ToList();
        items.Select(i => i.GetProperty("name").GetString()).Should().Equal("Alpha", "Beta"); // ORDER BY Name
        items[0].GetProperty("quoteCount").GetInt32().Should().Be(3);   // the deleted quote is not counted
        items[0].GetProperty("authorCount").GetInt32().Should().Be(2);  // Ada + Alan, Ada only once
        items[0].GetProperty("lastAddedAt").GetDateTime().Should().Be(factory.StartTime.AddHours(3).UtcDateTime); // the deleted quote (hour 4) does not count
        items[1].GetProperty("quoteCount").GetInt32().Should().Be(0);
        items[1].GetProperty("lastAddedAt").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task MyCollections_PagesWithSkipAndTake_AndReportsTheTotal()
    {
        // Arrange
        using var factory = new QuotesApiFactory();
        using var client = await factory.NewAuthenticatedClientAsync();
        foreach (var name in new[] { "Delta", "Alpha", "Charlie", "Bravo" }) await CollectionAsync(client, name);

        // Act
        var second = await client.GetFromJsonAsync<JsonElement>("/api/collections?page=2&size=3");

        // Assert: sorted Alpha, Bravo, Charlie | Delta
        second.GetProperty("total").GetInt32().Should().Be(4);
        second.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("name").GetString()).Should().Equal("Delta");
    }

    [Fact]
    public async Task MyCollections_NoToken_Returns401()
    {
        using var factory = new QuotesApiFactory();
        using var client = factory.NewClient();

        (await client.GetAsync("/api/collections")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AuthorLeaderboard_GroupsHavingAndLeftJoin_RankByQuotes_AndCountEachCollectionOnce()
    {
        // Arrange: Ada 3 quotes (2 in the collection), Alan 2 quotes (none in a collection), Grace 1 quote.
        using var factory = new QuotesApiFactory();
        using var client = await factory.NewAuthenticatedClientAsync();
        var ada1 = await QuoteAsync(client, "Ada");
        var ada2 = await QuoteAsync(client, "Ada");
        await QuoteAsync(client, "Ada");
        await QuoteAsync(client, "Alan");
        await QuoteAsync(client, "Alan");
        await QuoteAsync(client, "Grace");
        var collection = await CollectionAsync(client, "Pioneers");
        await AddAsync(client, collection, ada1);
        await AddAsync(client, collection, ada2);

        // Act
        var rows = (await client.GetFromJsonAsync<JsonElement>("/api/authors/leaderboard?min=2&top=10")).EnumerateArray().ToList();

        // Assert: HAVING drops Grace; the left join keeps Alan with 0 collections; Ada's two quotes are ONE collection.
        rows.Select(r => r.GetProperty("author").GetString()).Should().Equal("Ada", "Alan");
        rows[0].GetProperty("quotes").GetInt32().Should().Be(3);
        rows[0].GetProperty("collections").GetInt32().Should().Be(1);
        rows[1].GetProperty("quotes").GetInt32().Should().Be(2);
        rows[1].GetProperty("collections").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task AuthorLeaderboard_TopLimitsTheRows()
    {
        // Arrange
        using var factory = new QuotesApiFactory();
        using var client = await factory.NewAuthenticatedClientAsync();
        foreach (var author in new[] { "Ada", "Ada", "Alan", "Alan", "Grace", "Grace" }) await QuoteAsync(client, author);

        // Act
        var rows = (await client.GetFromJsonAsync<JsonElement>("/api/authors/leaderboard?min=1&top=2")).EnumerateArray().ToList();

        // Assert: ties broken by Author, so Ada and Alan
        rows.Select(r => r.GetProperty("author").GetString()).Should().Equal("Ada", "Alan");
    }
}
