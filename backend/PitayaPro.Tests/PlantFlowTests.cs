using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using PitayaPro.Api.Contracts.Auth;
using PitayaPro.Api.Contracts.Farms;
using Microsoft.Extensions.DependencyInjection;
using PitayaPro.Core.Farms;
using PitayaPro.Infrastructure.Data;
using Xunit;

namespace PitayaPro.Tests;

/// <summary>
/// PP-096: the plants and plant observation endpoints. They work for the owner, return 404
/// (never 403) for anything belonging to someone else, and reject bad input with 400.
/// </summary>
public class PlantFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Password = "Passw0rd!";
    private static readonly DateOnly Today = new(2026, 11, 26);
    private readonly WebApplicationFactory<Program> _app;

    public PlantFlowTests(WebApplicationFactory<Program> factory)
    {
        _app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
    }

    /// <summary>A signed-in user with one farm and one block.</summary>
    private sealed record Grower(HttpClient Client, long FarmId, long BlockId)
    {
        public string PlantsUrl => $"/api/farms/{FarmId}/blocks/{BlockId}/plants";
        public string ObservationsUrl => $"/api/farms/{FarmId}/blocks/{BlockId}/observations";
    }

    private async Task<Grower> NewGrowerAsync()
    {
        var email = $"{Guid.NewGuid()}@example.com";
        var client = _app.CreateClient();

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email, Password = Password, ConfirmPassword = Password, FirstName = "Ada", LastName = "Lovelace"
        });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });
        var tokens = (await loginResponse.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var farmResponse = await client.PostAsJsonAsync("/api/farms", new UpsertFarmRequest { FarmName = "Sunrise Farm" });
        Assert.Equal(HttpStatusCode.Created, farmResponse.StatusCode);
        var farm = (await farmResponse.Content.ReadFromJsonAsync<FarmResponse>())!;

        var blockResponse = await client.PostAsJsonAsync($"/api/farms/{farm.FarmId}/blocks",
            new UpsertFarmBlockRequest { BlockName = "Block A" });
        Assert.Equal(HttpStatusCode.Created, blockResponse.StatusCode);
        var block = (await blockResponse.Content.ReadFromJsonAsync<FarmBlockResponse>())!;

        return new Grower(client, farm.FarmId, block.BlockId);
    }

    private static UpsertPlantRequest PlantBody(
        long? varietyId = null, string? status = "Active", long? rowId = null, int? position = 1, string? source = "Cutting") =>
        new(varietyId, Today, status, null, rowId, position, source);

    private static CreatePlantObservationRequest ObservationBody(long? varietyId = null, long? plantId = null) =>
        new(varietyId, plantId, Today, ObservationStage.Flower, GrowthLevel.Normal, 3, 2, 0, "Looking good");

    private static async Task<PlantResponse> CreateAndReadPlantAsync(Grower grower)
    {
        var response = await grower.Client.PostAsJsonAsync(grower.PlantsUrl, PlantBody());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlantResponse>())!;
    }

    // There is no API for varieties or rows yet, so tests insert them straight into the
    // test host's in-memory database (test data only - nothing is seeded in the app).
    private async Task<long> AddVarietyAsync()
    {
        using var scope = _app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PitayaProIdentityDbContext>();
        var variety = new Variety { VarietyName = $"Test variety {Guid.NewGuid()}" };
        db.Varieties.Add(variety);
        await db.SaveChangesAsync();
        return variety.VarietyId;
    }

    private async Task<long> AddRowAsync(long blockId)
    {
        using var scope = _app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PitayaProIdentityDbContext>();
        var row = new BlockRow { BlockId = blockId, RowLabel = "Row 1" };
        db.BlockRows.Add(row);
        await db.SaveChangesAsync();
        return row.RowId;
    }

    private static async Task<List<T>> ReadListAsync<T>(Grower grower, string url) =>
        (await grower.Client.GetFromJsonAsync<List<T>>(url))!;

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string title)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(title, problem!.Title);
    }

    // ---------- Auth ----------

    [Theory]
    [InlineData("/api/farms/1/blocks/1/plants")]
    [InlineData("/api/farms/1/blocks/1/observations")]
    public async Task Listing_without_a_token_returns_401(string url)
    {
        var response = await _app.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Owner ----------

    [Fact]
    public async Task Create_then_list_plant_round_trips_the_same_data()
    {
        var grower = await NewGrowerAsync();

        var created = await CreateAndReadPlantAsync(grower);

        var plant = Assert.Single(await ReadListAsync<PlantResponse>(grower, grower.PlantsUrl));
        Assert.Equal(created.PlantId, plant.PlantId);
        Assert.Equal(grower.BlockId, plant.BlockId);
        Assert.Equal(Today, plant.PlantingDate);
        Assert.Equal("Cutting", plant.Source);
        Assert.Null(plant.VarietyId);
    }

    [Fact]
    public async Task Plant_text_is_trimmed_and_a_blank_status_becomes_Active()
    {
        var grower = await NewGrowerAsync();

        var response = await grower.Client.PostAsJsonAsync(grower.PlantsUrl, PlantBody(status: "   ", source: "  Cutting  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var plant = (await response.Content.ReadFromJsonAsync<PlantResponse>())!;
        Assert.Equal("Active", plant.Status);
        Assert.Equal("Cutting", plant.Source);
    }

    [Fact]
    public async Task Create_then_list_observation_round_trips_the_same_data()
    {
        var grower = await NewGrowerAsync();
        var plant = await CreateAndReadPlantAsync(grower);

        var response = await grower.Client.PostAsJsonAsync(grower.ObservationsUrl, ObservationBody(plantId: plant.PlantId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var observation = Assert.Single(
            await ReadListAsync<PlantObservationResponse>(grower, grower.ObservationsUrl));
        Assert.Equal(plant.PlantId, observation.PlantId);
        Assert.Equal(Today, observation.ObservationDate);
        Assert.Equal(ObservationStage.Flower, observation.Stage);
        Assert.Equal(GrowthLevel.Normal, observation.Growth);
        Assert.Equal(3, observation.BudCount);
    }

    [Fact]
    public async Task Observations_can_be_filtered_by_plant()
    {
        var grower = await NewGrowerAsync();
        var plant = await CreateAndReadPlantAsync(grower);
        await grower.Client.PostAsJsonAsync(grower.ObservationsUrl, ObservationBody());
        await grower.Client.PostAsJsonAsync(grower.ObservationsUrl, ObservationBody(plantId: plant.PlantId));

        var filtered = await ReadListAsync<PlantObservationResponse>(grower, $"{grower.ObservationsUrl}?plantId={plant.PlantId}");

        Assert.Equal(plant.PlantId, Assert.Single(filtered).PlantId);
    }

    [Fact]
    public async Task Observations_can_be_filtered_by_variety()
    {
        var grower = await NewGrowerAsync();
        var wanted = await AddVarietyAsync();
        var other = await AddVarietyAsync();
        await grower.Client.PostAsJsonAsync(grower.ObservationsUrl, ObservationBody());
        await grower.Client.PostAsJsonAsync(grower.ObservationsUrl, ObservationBody(varietyId: other));
        var created = await grower.Client.PostAsJsonAsync(grower.ObservationsUrl, ObservationBody(varietyId: wanted));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var filtered = await ReadListAsync<PlantObservationResponse>(grower, $"{grower.ObservationsUrl}?varietyId={wanted}");

        Assert.Equal(wanted, Assert.Single(filtered).VarietyId);
    }

    [Fact]
    public async Task Plant_with_a_real_variety_and_row_is_created()
    {
        var grower = await NewGrowerAsync();
        var varietyId = await AddVarietyAsync();
        var rowId = await AddRowAsync(grower.BlockId);

        var response = await grower.Client.PostAsJsonAsync(grower.PlantsUrl, PlantBody(varietyId: varietyId, rowId: rowId, position: 3));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var plant = Assert.Single(await ReadListAsync<PlantResponse>(grower, grower.PlantsUrl));
        Assert.Equal(varietyId, plant.VarietyId);
        Assert.Equal(rowId, plant.RowId);
        Assert.Equal(3, plant.PositionInRow);
    }

    // ---------- Cross-user isolation (404, never 403) ----------

    [Theory]
    [InlineData("plants")]
    [InlineData("observations")]
    public async Task Listing_on_another_user_s_farm_returns_404(string resource)
    {
        var owner = await NewGrowerAsync();
        var stranger = await NewGrowerAsync();

        var response = await stranger.Client.GetAsync($"/api/farms/{owner.FarmId}/blocks/{owner.BlockId}/{resource}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Farm not found");
    }

    [Theory]
    [InlineData("plants")]
    [InlineData("observations")]
    public async Task Listing_another_user_s_block_through_your_own_farm_returns_404(string resource)
    {
        var owner = await NewGrowerAsync();
        var stranger = await NewGrowerAsync();
        await CreateAndReadPlantAsync(owner);
        await owner.Client.PostAsJsonAsync(owner.ObservationsUrl, ObservationBody());

        var response = await stranger.Client.GetAsync($"/api/farms/{stranger.FarmId}/blocks/{owner.BlockId}/{resource}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Block not found");
    }

    [Fact]
    public async Task Creating_a_plant_in_another_user_s_block_returns_404_and_adds_nothing()
    {
        var owner = await NewGrowerAsync();
        var stranger = await NewGrowerAsync();

        var response = await stranger.Client.PostAsJsonAsync(
            $"/api/farms/{stranger.FarmId}/blocks/{owner.BlockId}/plants", PlantBody());

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Block not found");
        Assert.Empty(await ReadListAsync<PlantResponse>(owner, owner.PlantsUrl));
    }

    [Fact]
    public async Task Creating_an_observation_in_another_user_s_block_returns_404_and_adds_nothing()
    {
        var owner = await NewGrowerAsync();
        var stranger = await NewGrowerAsync();

        var response = await stranger.Client.PostAsJsonAsync(
            $"/api/farms/{stranger.FarmId}/blocks/{owner.BlockId}/observations", ObservationBody());

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Block not found");
        Assert.Empty(await ReadListAsync<PlantObservationResponse>(owner, owner.ObservationsUrl));
    }

    [Fact]
    public async Task Creating_on_another_user_s_farm_returns_404_and_adds_nothing()
    {
        var owner = await NewGrowerAsync();
        var stranger = await NewGrowerAsync();

        var plant = await stranger.Client.PostAsJsonAsync(owner.PlantsUrl, PlantBody());
        var observation = await stranger.Client.PostAsJsonAsync(owner.ObservationsUrl, ObservationBody());

        await AssertProblemAsync(plant, HttpStatusCode.NotFound, "Farm not found");
        await AssertProblemAsync(observation, HttpStatusCode.NotFound, "Farm not found");
        Assert.Empty(await ReadListAsync<PlantResponse>(owner, owner.PlantsUrl));
        Assert.Empty(await ReadListAsync<PlantObservationResponse>(owner, owner.ObservationsUrl));
    }

    [Fact]
    public async Task Observation_for_another_user_s_plant_returns_400()
    {
        var owner = await NewGrowerAsync();
        var stranger = await NewGrowerAsync();
        var plant = await CreateAndReadPlantAsync(owner);

        var response = await stranger.Client.PostAsJsonAsync(stranger.ObservationsUrl, ObservationBody(plantId: plant.PlantId));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Invalid request");
    }

    // ---------- Bad input ----------

    [Fact]
    public async Task Plant_with_an_unknown_variety_or_row_returns_400()
    {
        var grower = await NewGrowerAsync();

        var variety = await grower.Client.PostAsJsonAsync(grower.PlantsUrl, PlantBody(varietyId: 999_999));
        var row = await grower.Client.PostAsJsonAsync(grower.PlantsUrl, PlantBody(rowId: 999_999));

        await AssertProblemAsync(variety, HttpStatusCode.BadRequest, "Invalid request");
        await AssertProblemAsync(row, HttpStatusCode.BadRequest, "Invalid request");
    }

    [Fact]
    public async Task Observation_with_an_unknown_variety_returns_400()
    {
        var grower = await NewGrowerAsync();

        var response = await grower.Client.PostAsJsonAsync(grower.ObservationsUrl, ObservationBody(varietyId: 999_999));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Invalid request");
    }

    // The in-memory database doesn't enforce column lengths or check constraints, so these
    // prove the API itself rejects values that PostgreSQL would refuse.
    public static TheoryData<UpsertPlantRequest> InvalidPlants => new()
    {
        PlantBody(status: new string('x', 51)),
        PlantBody(source: new string('x', 101)),
        PlantBody(position: 0),
        PlantBody(position: -1)
    };

    [Theory]
    [MemberData(nameof(InvalidPlants))]
    public async Task Invalid_plant_returns_400(UpsertPlantRequest body)
    {
        var grower = await NewGrowerAsync();

        var response = await grower.Client.PostAsJsonAsync(grower.PlantsUrl, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("""{ "stage": 0 }""")] // no observationDate
    [InlineData("""{ "observationDate": "2026-11-26", "stage": 99 }""")]
    [InlineData("""{ "observationDate": "2026-11-26", "growth": -1 }""")]
    [InlineData("""{ "observationDate": "2026-11-26", "budCount": -1 }""")]
    [InlineData("""{ "observationDate": "2026-11-26", "flowerCount": -1 }""")]
    [InlineData("""{ "observationDate": "2026-11-26", "fruitCount": -1 }""")]
    public async Task Invalid_observation_returns_400(string json)
    {
        var grower = await NewGrowerAsync();

        var response = await grower.Client.PostAsync(grower.ObservationsUrl,
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
