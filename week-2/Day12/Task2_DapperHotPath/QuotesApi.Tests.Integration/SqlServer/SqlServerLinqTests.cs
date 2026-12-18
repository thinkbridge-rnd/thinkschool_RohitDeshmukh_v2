using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QuotesApi.Endpoints;

namespace QuotesApi.Tests.Integration.SqlServer;

/// <summary>The LINQ read queries translated by the SQL Server provider (GROUP BY / HAVING / LEFT JOIN / COUNT DISTINCT / paging).</summary>
[Collection(SqlServerCollection.Name)]
public class SqlServerLinqTests(SqlServerFixture server)
{
    private static async Task<int> QuoteAsync(HttpClient client, string author) =>
        (await (await client.PostAsJsonAsync("/api/quotes", new QuoteInputRequest(author, $"{author} says hi")))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

    private static async Task<Guid> CollectionAsync(HttpClient client, string name) =>
        (await (await client.PostAsJsonAsync("/api/collections", new CreateCollectionRequest(name)))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    [Fact]
    public async Task MyCollections_OnSqlServer_CountsDistinctAuthorsPagesAndHandlesEmpty()
    {
        // Arrange
        using var factory = new SqlServerApiFactory(server);
        using var client = await factory.NewAuthenticatedClientAsync();
        var ada1 = await QuoteAsync(client, "Ada");
        var ada2 = await QuoteAsync(client, "Ada");
        var alan = await QuoteAsync(client, "Alan");
        var alpha = await CollectionAsync(client, "Alpha");
        await CollectionAsync(client, "Beta");
        foreach (var id in new[] { ada1, ada2, alan })
            (await client.PostAsJsonAsync($"/api/collections/{alpha}/items", new AddCollectionItemRequest(id))).StatusCode.Should().Be(HttpStatusCode.OK);

        // Act
        var first = await client.GetFromJsonAsync<JsonElement>("/api/collections?page=1&size=1");
        var second = await client.GetFromJsonAsync<JsonElement>("/api/collections?page=2&size=1");

        // Assert
        first.GetProperty("total").GetInt32().Should().Be(2);
        var alphaRow = first.GetProperty("items").EnumerateArray().Single();
        alphaRow.GetProperty("name").GetString().Should().Be("Alpha");
        alphaRow.GetProperty("quoteCount").GetInt32().Should().Be(3);
        alphaRow.GetProperty("authorCount").GetInt32().Should().Be(2);
        var betaRow = second.GetProperty("items").EnumerateArray().Single();
        betaRow.GetProperty("name").GetString().Should().Be("Beta");
        betaRow.GetProperty("lastAddedAt").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task AuthorLeaderboard_OnSqlServer_GroupsFiltersWithHavingAndLeftJoins()
    {
        // Arrange: Ada 3 quotes (2 in one collection), Alan 2 (none in a collection), Grace 1.
        using var factory = new SqlServerApiFactory(server);
        using var client = await factory.NewAuthenticatedClientAsync();
        var ada1 = await QuoteAsync(client, "Ada");
        var ada2 = await QuoteAsync(client, "Ada");
        await QuoteAsync(client, "Ada");
        await QuoteAsync(client, "Alan");
        await QuoteAsync(client, "Alan");
        await QuoteAsync(client, "Grace");
        var collection = await CollectionAsync(client, "Pioneers");
        foreach (var id in new[] { ada1, ada2 })
            await client.PostAsJsonAsync($"/api/collections/{collection}/items", new AddCollectionItemRequest(id));

        // Act
        var rows = (await client.GetFromJsonAsync<JsonElement>("/api/authors/leaderboard?min=2&top=10")).EnumerateArray().ToList();

        // Assert
        rows.Select(r => r.GetProperty("author").GetString()).Should().Equal("Ada", "Alan");
        rows[0].GetProperty("collections").GetInt32().Should().Be(1);
        rows[1].GetProperty("collections").GetInt32().Should().Be(0);
    }
}
