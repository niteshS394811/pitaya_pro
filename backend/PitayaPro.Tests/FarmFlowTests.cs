using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PitayaPro.Api.Contracts.Auth;
using PitayaPro.Api.Contracts.Farms;
using Xunit;

namespace PitayaPro.Tests;

/// <summary>
/// Covers PP's Farms and FarmBlocks tickets: both are scoped to the caller, both return 404
/// (never 403) for anything that exists but belongs to someone else, and both require a token.
/// </summary>
public class FarmFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Password = "Passw0rd!";
    private readonly WebApplicationFactory<Program> _app;
    private readonly HttpClient _anonymousClient;

    public FarmFlowTests(WebApplicationFactory<Program> factory)
    {
        _app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        _anonymousClient = _app.CreateClient();
    }

    private static string NewEmail() => $"{Guid.NewGuid()}@example.com";

    private static UpsertFarmRequest FarmBody(string name = "Sunrise Farm") => new()
    {
        FarmName = name, Address = "123 Dragon Fruit Rd", Latitude = 10.5m, Longitude = 106.7m,
        Region = "Mekong Delta", ClimateZone = "Tropical"
    };

    private static UpsertFarmBlockRequest BlockBody(string name = "Block A") => new()
    {
        BlockName = name, Area = 500m, Latitude = 10.5m, Longitude = 106.7m,
        GrowingSystem = "Trellis", SoilType = "Loam"
    };

    /// <summary>Registers a brand-new user and returns an HttpClient carrying their bearer token.</summary>
    private async Task<HttpClient> NewAuthenticatedClientAsync()
    {
        var email = NewEmail();
        var client = _app.CreateClient();

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email, Password = Password, ConfirmPassword = Password, FirstName = "Ada", LastName = "Lovelace"
        });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });
        var tokens = (await loginResponse.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return client;
    }

    private static Task<HttpResponseMessage> CreateFarmAsync(HttpClient client, UpsertFarmRequest? body = null) =>
        client.PostAsJsonAsync("/api/farms", body ?? FarmBody());

    private static async Task<FarmResponse> CreateAndReadFarmAsync(HttpClient client, UpsertFarmRequest? body = null)
    {
        var response = await CreateFarmAsync(client, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<FarmResponse>())!;
    }

    private static Task<HttpResponseMessage> CreateBlockAsync(HttpClient client, long farmId, UpsertFarmBlockRequest? body = null) =>
        client.PostAsJsonAsync($"/api/farms/{farmId}/blocks", body ?? BlockBody());

    // ---------- Farms: auth ----------

    [Fact]
    public async Task GetFarms_without_a_token_returns_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymousClient.GetAsync("/api/farms")).StatusCode);
    }

    [Fact]
    public async Task CreateFarm_without_a_token_returns_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await CreateFarmAsync(_anonymousClient)).StatusCode);
    }

    // ---------- Farms: CRUD ----------

    [Fact]
    public async Task Create_then_get_farm_round_trips_the_same_data()
    {
        var client = await NewAuthenticatedClientAsync();

        var created = await CreateAndReadFarmAsync(client);

        var getResponse = await client.GetAsync($"/api/farms/{created.FarmId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<FarmResponse>();
        Assert.Equal(created.FarmId, fetched!.FarmId);
        Assert.Equal("Sunrise Farm", fetched.FarmName);
    }

    [Fact]
    public async Task List_farms_only_returns_the_caller_s_own_farms()
    {
        var owner = await NewAuthenticatedClientAsync();
        var stranger = await NewAuthenticatedClientAsync();
        await CreateAndReadFarmAsync(owner);

        var strangerList = await (await stranger.GetAsync("/api/farms")).Content.ReadFromJsonAsync<List<FarmResponse>>();

        Assert.Empty(strangerList!);
    }

    [Fact]
    public async Task Create_farm_with_a_duplicate_name_returns_409()
    {
        var client = await NewAuthenticatedClientAsync();
        await CreateAndReadFarmAsync(client);

        var second = await CreateFarmAsync(client);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Create_farm_with_invalid_latitude_returns_400()
    {
        var client = await NewAuthenticatedClientAsync();

        var response = await CreateFarmAsync(client, new UpsertFarmRequest { FarmName = "Bad Farm", Latitude = 999m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_farm_name_is_trimmed_before_the_duplicate_check()
    {
        var client = await NewAuthenticatedClientAsync();
        await CreateAndReadFarmAsync(client, FarmBody("Trimmed Farm"));

        // A client that doesn't trim before sending (e.g. a direct API call bypassing the app)
        // still gets caught by the same duplicate-name rule.
        var withPadding = await CreateFarmAsync(client, FarmBody("  Trimmed Farm  "));

        Assert.Equal(HttpStatusCode.Conflict, withPadding.StatusCode);
    }

    [Fact]
    public async Task Update_farm_persists_the_new_values()
    {
        var client = await NewAuthenticatedClientAsync();
        var created = await CreateAndReadFarmAsync(client);

        var updateResponse = await client.PutAsJsonAsync($"/api/farms/{created.FarmId}", FarmBody("Renamed Farm"));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var fetched = await (await client.GetAsync($"/api/farms/{created.FarmId}")).Content.ReadFromJsonAsync<FarmResponse>();
        Assert.Equal("Renamed Farm", fetched!.FarmName);
    }

    [Fact]
    public async Task Delete_farm_removes_it()
    {
        var client = await NewAuthenticatedClientAsync();
        var created = await CreateAndReadFarmAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/farms/{created.FarmId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/farms/{created.FarmId}")).StatusCode);
    }

    // ---------- Farms: cross-user isolation (404, never 403) ----------

    [Fact]
    public async Task Getting_another_user_s_farm_returns_404_not_403()
    {
        var owner = await NewAuthenticatedClientAsync();
        var stranger = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(owner);

        var response = await stranger.GetAsync($"/api/farms/{farm.FarmId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Updating_another_user_s_farm_returns_404()
    {
        var owner = await NewAuthenticatedClientAsync();
        var stranger = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(owner);

        var response = await stranger.PutAsJsonAsync($"/api/farms/{farm.FarmId}", FarmBody("Hijacked"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Deleting_another_user_s_farm_returns_404_and_leaves_it_intact()
    {
        var owner = await NewAuthenticatedClientAsync();
        var stranger = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(owner);

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"/api/farms/{farm.FarmId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/farms/{farm.FarmId}")).StatusCode);
    }

    // ---------- Blocks: auth ----------

    [Fact]
    public async Task GetBlocks_without_a_token_returns_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _anonymousClient.GetAsync("/api/farms/1/blocks")).StatusCode);
    }

    // ---------- Blocks: CRUD, scoped to the parent farm ----------

    [Fact]
    public async Task Create_then_get_block_round_trips_the_same_data()
    {
        var client = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(client);

        var createResponse = await CreateBlockAsync(client, farm.FarmId);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = (await createResponse.Content.ReadFromJsonAsync<FarmBlockResponse>())!;

        var fetched = await (await client.GetAsync($"/api/farms/{farm.FarmId}/blocks/{created.BlockId}")).Content
            .ReadFromJsonAsync<FarmBlockResponse>();
        Assert.Equal("Block A", fetched!.BlockName);
    }

    [Fact]
    public async Task Create_block_with_a_duplicate_name_on_the_same_farm_returns_409()
    {
        var client = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(client);
        await CreateBlockAsync(client, farm.FarmId);

        var second = await CreateBlockAsync(client, farm.FarmId);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Create_block_name_is_trimmed_before_the_duplicate_check()
    {
        var client = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(client);
        await CreateBlockAsync(client, farm.FarmId, BlockBody("Trimmed Block"));

        var withPadding = await CreateBlockAsync(client, farm.FarmId, BlockBody("  Trimmed Block  "));

        Assert.Equal(HttpStatusCode.Conflict, withPadding.StatusCode);
    }

    [Fact]
    public async Task Create_block_with_an_area_too_large_for_the_database_column_returns_400()
    {
        var client = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(client);

        var response = await CreateBlockAsync(client, farm.FarmId, new UpsertFarmBlockRequest
        {
            BlockName = "Huge Block", Area = 100_000_000m
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_block_on_a_farm_that_does_not_exist_returns_404()
    {
        var client = await NewAuthenticatedClientAsync();

        var response = await CreateBlockAsync(client, farmId: 999_999);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_block_persists_the_new_values()
    {
        var client = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(client);
        var created = (await (await CreateBlockAsync(client, farm.FarmId)).Content.ReadFromJsonAsync<FarmBlockResponse>())!;

        var updateResponse = await client.PutAsJsonAsync($"/api/farms/{farm.FarmId}/blocks/{created.BlockId}", BlockBody("Block B"));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var fetched = await (await client.GetAsync($"/api/farms/{farm.FarmId}/blocks/{created.BlockId}")).Content
            .ReadFromJsonAsync<FarmBlockResponse>();
        Assert.Equal("Block B", fetched!.BlockName);
    }

    [Fact]
    public async Task Delete_block_removes_it()
    {
        var client = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(client);
        var created = (await (await CreateBlockAsync(client, farm.FarmId)).Content.ReadFromJsonAsync<FarmBlockResponse>())!;

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/farms/{farm.FarmId}/blocks/{created.BlockId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/farms/{farm.FarmId}/blocks/{created.BlockId}")).StatusCode);
    }

    // ---------- Blocks: cross-user isolation (404, never 403) ----------

    [Fact]
    public async Task Blocks_on_another_user_s_farm_return_404_for_the_whole_list()
    {
        var owner = await NewAuthenticatedClientAsync();
        var stranger = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(owner);
        await CreateBlockAsync(owner, farm.FarmId);

        var response = await stranger.GetAsync($"/api/farms/{farm.FarmId}/blocks");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_single_block_on_another_user_s_farm_returns_404()
    {
        var owner = await NewAuthenticatedClientAsync();
        var stranger = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(owner);
        var block = (await (await CreateBlockAsync(owner, farm.FarmId)).Content.ReadFromJsonAsync<FarmBlockResponse>())!;

        var response = await stranger.GetAsync($"/api/farms/{farm.FarmId}/blocks/{block.BlockId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Creating_a_block_on_another_user_s_farm_returns_404()
    {
        var owner = await NewAuthenticatedClientAsync();
        var stranger = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(owner);

        var response = await CreateBlockAsync(stranger, farm.FarmId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Updating_another_user_s_block_returns_404_and_leaves_it_intact()
    {
        var owner = await NewAuthenticatedClientAsync();
        var stranger = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(owner);
        var block = (await (await CreateBlockAsync(owner, farm.FarmId)).Content.ReadFromJsonAsync<FarmBlockResponse>())!;
        var strangerFarm = await CreateAndReadFarmAsync(stranger);

        // Both routes in: the owner's farm id, and the stranger's own farm id paired with the owner's block.
        var viaOwnerFarm = await stranger.PutAsJsonAsync($"/api/farms/{farm.FarmId}/blocks/{block.BlockId}", BlockBody("Hijacked"));
        var viaOwnFarm = await stranger.PutAsJsonAsync($"/api/farms/{strangerFarm.FarmId}/blocks/{block.BlockId}", BlockBody("Hijacked"));

        Assert.Equal(HttpStatusCode.NotFound, viaOwnerFarm.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, viaOwnFarm.StatusCode);
        var fetched = await (await owner.GetAsync($"/api/farms/{farm.FarmId}/blocks/{block.BlockId}")).Content
            .ReadFromJsonAsync<FarmBlockResponse>();
        Assert.Equal("Block A", fetched!.BlockName);
    }

    [Fact]
    public async Task Deleting_another_user_s_block_returns_404_and_leaves_it_intact()
    {
        var owner = await NewAuthenticatedClientAsync();
        var stranger = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(owner);
        var block = (await (await CreateBlockAsync(owner, farm.FarmId)).Content.ReadFromJsonAsync<FarmBlockResponse>())!;
        var strangerFarm = await CreateAndReadFarmAsync(stranger);

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"/api/farms/{farm.FarmId}/blocks/{block.BlockId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"/api/farms/{strangerFarm.FarmId}/blocks/{block.BlockId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/farms/{farm.FarmId}/blocks/{block.BlockId}")).StatusCode);
    }

    [Fact]
    public async Task Update_block_to_a_name_already_used_on_the_same_farm_returns_409()
    {
        var client = await NewAuthenticatedClientAsync();
        var farm = await CreateAndReadFarmAsync(client);
        await CreateBlockAsync(client, farm.FarmId, BlockBody("Block A"));
        var second = (await (await CreateBlockAsync(client, farm.FarmId, BlockBody("Block B"))).Content.ReadFromJsonAsync<FarmBlockResponse>())!;

        var response = await client.PutAsJsonAsync($"/api/farms/{farm.FarmId}/blocks/{second.BlockId}", BlockBody("  Block A  "));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var fetched = await (await client.GetAsync($"/api/farms/{farm.FarmId}/blocks/{second.BlockId}")).Content
            .ReadFromJsonAsync<FarmBlockResponse>();
        Assert.Equal("Block B", fetched!.BlockName);
    }
}
