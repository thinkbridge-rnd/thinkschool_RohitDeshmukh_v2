using Microsoft.AspNetCore.Mvc.Testing;

namespace VelocityHR.Tests;

public class HealthTests(WebApplicationFactory<Program> api) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task TheApp_Starts() =>
        (await api.CreateClient().GetStringAsync("/health")).Should().Be("Healthy");
}
