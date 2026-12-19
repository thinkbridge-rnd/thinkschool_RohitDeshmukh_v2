using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QuotesApi.Endpoints;

namespace QuotesApi.Tests.Integration.SqlServer;

/// <summary>The Dapper hot read must return exactly what the EF read returns, or the speed-up is worthless.</summary>
[Collection(SqlServerCollection.Name)]
public class SqlServerDapperTests(SqlServerFixture server)
{
    private static async Task<int> QuoteAsync(HttpClient client, string author) =>
        (await (await client.PostAsJsonAsync("/api/quotes", new QuoteInputRequest(author, $"{author} says hi")))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

    private static async Task<Guid> CollectionAsync(HttpClient client, string name) =>
        (await (await client.PostAsJsonAsync("/api/collections", new CreateCollectionRequest(name)))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    [Fact]
    public async Task DapperAndEf_ReturnTheSameJson_InTheSameOrder_WithoutDeletedQuotes()
    {
        // Arrange: three quotes added out of id order at different times, then one of them soft-deleted.
        using var factory = new SqlServerApiFactory(server);
        using var client = await factory.NewAuthenticatedClientAsync();
        var first = await QuoteAsync(client, "Ada");
        var gone = await QuoteAsync(client, "Grace");
        var last = await QuoteAsync(client, "Alan");
        var collection = await CollectionAsync(client, "Hot path");
        foreach (var (quoteId, hour) in new[] { (last, 1), (gone, 2), (first, 3) })
        {
            factory.Clock.UtcNow = factory.StartTime.AddHours(hour);
            await client.PostAsJsonAsync($"/api/collections/{collection}/items", new AddCollectionItemRequest(quoteId));
        }
        (await client.DeleteAsync($"/api/quotes/{gone}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Act
        var ef = await client.GetStringAsync($"/api/collections/{collection}/quotes");
        var dapper = await client.GetStringAsync($"/api/collections/{collection}/quotes-dapper");

        // Assert
        dapper.Should().Be(ef);
        var ids = JsonDocument.Parse(dapper).RootElement.EnumerateArray().Select(r => r.GetProperty("id").GetInt32());
        ids.Should().Equal(last, first); // ordered by AddedAt, the deleted quote is gone
    }

    [Fact]
    public async Task Dapper_EmptyCollection_ReturnsAnEmptyList_AndAnUnknownCollectionIs404()
    {
        // Arrange
        using var factory = new SqlServerApiFactory(server);
        using var client = await factory.NewAuthenticatedClientAsync();
        var empty = await CollectionAsync(client, "Nothing yet");

        // Act
        var emptyResponse = await client.GetAsync($"/api/collections/{empty}/quotes-dapper");
        var unknown = await client.GetAsync($"/api/collections/{Guid.NewGuid()}/quotes-dapper");

        // Assert
        emptyResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await emptyResponse.Content.ReadAsStringAsync()).Should().Be("[]");
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
