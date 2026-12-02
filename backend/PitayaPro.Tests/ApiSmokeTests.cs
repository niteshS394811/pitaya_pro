using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace PitayaPro.Tests;

public class ApiSmokeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiSmokeTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
    }

    [Fact]
    public void Placeholder_test_passes()
    {
        // PP-008 acceptance criterion 3: CI needs one green test before real coverage exists.
        Assert.True(true);
    }

    [Fact]
    public async Task Health_endpoint_returns_200()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Index_rejects_anonymous_requests()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/index");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
