using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PitayaPro.Api.Contracts.Auth;
using PitayaPro.Api.Contracts.Farms;
using PitayaPro.Api.Contracts.Geo;
using Xunit;

namespace PitayaPro.Tests;

/// <summary>Farm and block outlines and row lines drawn on the web map.</summary>
public class MapGeometryFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Password = "Passw0rd!";
    private readonly WebApplicationFactory<Program> _app;

    public MapGeometryFlowTests(WebApplicationFactory<Program> factory)
    {
        _app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
    }

    private static GeoJsonPolygon Square(double lng, double lat, double size = 0.001) => new()
    {
        Type = "Polygon",
        Coordinates = [[[lng, lat], [lng + size, lat], [lng + size, lat + size], [lng, lat + size], [lng, lat]]]
    };

    private async Task<HttpClient> SignedInClientAsync()
    {
        var email = $"{Guid.NewGuid()}@example.com";
        var client = _app.CreateClient();
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email, Password = Password, ConfirmPassword = Password, FirstName = "Map", LastName = "Tester"
        });
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });
        var tokens = (await login.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return client;
    }

    private static async Task<T> CreatedAsync<T>(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    [Fact]
    public async Task Farm_boundary_round_trips_and_can_be_cleared()
    {
        var client = await SignedInClientAsync();
        var boundary = Square(130.84, -12.46);

        var farm = await CreatedAsync<FarmResponse>(await client.PostAsJsonAsync("/api/farms",
            new UpsertFarmRequest { FarmName = "Drawn farm", Boundary = boundary }));

        var fetched = (await client.GetFromJsonAsync<FarmResponse>($"/api/farms/{farm.FarmId}"))!;
        Assert.Equal(boundary.Coordinates[0], fetched.Boundary!.Coordinates[0]);
        Assert.Equal("Polygon", fetched.Boundary.Type);
        Assert.NotNull(Assert.Single((await client.GetFromJsonAsync<List<FarmResponse>>("/api/farms"))!).Boundary);

        var cleared = await client.PutAsJsonAsync($"/api/farms/{farm.FarmId}", new UpsertFarmRequest { FarmName = "Drawn farm" });
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Null((await cleared.Content.ReadFromJsonAsync<FarmResponse>())!.Boundary);
    }

    [Theory]
    [InlineData("""{ "type": "Polygon", "coordinates": [[[130.0, -12.0], [130.1, -12.0], [130.1, -12.1], [130.2, -12.2]]] }""")] // not closed
    [InlineData("""{ "type": "Polygon", "coordinates": [[[130.0, -12.0], [130.1, -12.0], [130.0, -12.0]]] }""")] // too few positions
    [InlineData("""{ "type": "Polygon", "coordinates": [[[200.0, -12.0], [130.1, -12.0], [130.1, -12.1], [200.0, -12.0]]] }""")] // longitude out of range
    [InlineData("""{ "type": "Point", "coordinates": [[[130.0, -12.0], [130.1, -12.0], [130.1, -12.1], [130.0, -12.0]]] }""")] // not a polygon
    public async Task Invalid_boundary_returns_400(string boundaryJson)
    {
        var client = await SignedInClientAsync();
        var body = $$"""{ "farmName": "Bad shape", "boundary": {{boundaryJson}} }""";

        var response = await client.PostAsync("/api/farms", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Block_boundary_round_trips_in_the_list()
    {
        var client = await SignedInClientAsync();
        var farm = await CreatedAsync<FarmResponse>(await client.PostAsJsonAsync("/api/farms", new UpsertFarmRequest { FarmName = "F" }));
        var boundary = Square(130.84, -12.46, 0.0005);

        await CreatedAsync<FarmBlockResponse>(await client.PostAsJsonAsync($"/api/farms/{farm.FarmId}/blocks",
            new UpsertFarmBlockRequest { BlockName = "Home", Boundary = boundary }));

        var block = Assert.Single((await client.GetFromJsonAsync<List<FarmBlockResponse>>($"/api/farms/{farm.FarmId}/blocks"))!);
        Assert.Equal(boundary.Coordinates[0], block.Boundary!.Coordinates[0]);
    }

    [Fact]
    public async Task Row_drawn_on_the_map_gets_its_length_and_bearing()
    {
        var client = await SignedInClientAsync();
        var farm = await CreatedAsync<FarmResponse>(await client.PostAsJsonAsync("/api/farms", new UpsertFarmRequest { FarmName = "F" }));
        var block = await CreatedAsync<FarmBlockResponse>(await client.PostAsJsonAsync($"/api/farms/{farm.FarmId}/blocks",
            new UpsertFarmBlockRequest { BlockName = "B" }));

        // Due east along the same latitude: ~108.9 m per 0.001° of longitude at 12°S.
        var row = await CreatedAsync<BlockRowResponse>(await client.PostAsJsonAsync($"/api/farms/{farm.FarmId}/blocks/{block.BlockId}/rows",
            new UpsertBlockRowRequest
            {
                RowLabel = "Row 1", StartLatitude = -12m, StartLongitude = 130m, EndLatitude = -12m, EndLongitude = 130.001m
            }));

        Assert.InRange(row.LengthM!.Value, 108m, 110m);
        Assert.InRange(row.OrientationDegrees!.Value, 89.9m, 90.1m);
        Assert.Equal(130.001m, row.EndLongitude);
    }

    [Fact]
    public async Task Entered_length_wins_over_the_drawn_line()
    {
        var client = await SignedInClientAsync();
        var farm = await CreatedAsync<FarmResponse>(await client.PostAsJsonAsync("/api/farms", new UpsertFarmRequest { FarmName = "F" }));
        var block = await CreatedAsync<FarmBlockResponse>(await client.PostAsJsonAsync($"/api/farms/{farm.FarmId}/blocks",
            new UpsertFarmBlockRequest { BlockName = "B" }));

        var row = await CreatedAsync<BlockRowResponse>(await client.PostAsJsonAsync($"/api/farms/{farm.FarmId}/blocks/{block.BlockId}/rows",
            new UpsertBlockRowRequest
            {
                RowLabel = "Row 1", LengthM = 84.5m, StartLatitude = -12m, StartLongitude = 130m, EndLatitude = -12.001m, EndLongitude = 130m
            }));

        Assert.Equal(84.5m, row.LengthM);
        Assert.InRange(row.OrientationDegrees!.Value, 179.9m, 180.1m);
    }

    [Fact]
    public async Task Half_a_row_line_returns_400()
    {
        var client = await SignedInClientAsync();
        var farm = await CreatedAsync<FarmResponse>(await client.PostAsJsonAsync("/api/farms", new UpsertFarmRequest { FarmName = "F" }));
        var block = await CreatedAsync<FarmBlockResponse>(await client.PostAsJsonAsync($"/api/farms/{farm.FarmId}/blocks",
            new UpsertFarmBlockRequest { BlockName = "B" }));

        var response = await client.PostAsJsonAsync($"/api/farms/{farm.FarmId}/blocks/{block.BlockId}/rows",
            new UpsertBlockRowRequest { RowLabel = "Row 1", StartLatitude = -12m, StartLongitude = 130m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
