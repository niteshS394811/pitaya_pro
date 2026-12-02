using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using PitayaPro.Api.Contracts.Auth;
using PitayaPro.Api.Contracts.Farms;
using PitayaPro.Api.Contracts.LabTests;
using PitayaPro.Api.Contracts.PestsDisease;
using Xunit;

namespace PitayaPro.Tests;

/// <summary>
/// The client's answers (Sprint 6): numbered rows and posts (single posts now, short trellises later),
/// pest and disease tracking (Present / Concern / Infestation plus treatment), and leaf tests and row-by-row
/// pH tests where every result is kept.
/// </summary>
public class RowsPestsAndTestsFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Password = "Passw0rd!";
    private static readonly DateOnly Today = new(2026, 11, 27);
    private readonly WebApplicationFactory<Program> _app;

    public RowsPestsAndTestsFlowTests(WebApplicationFactory<Program> factory)
    {
        _app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
    }

    private sealed record Grower(HttpClient Client, long FarmId, long BlockId)
    {
        public string BlockUrl => $"/api/farms/{FarmId}/blocks/{BlockId}";
        public string RowsUrl => $"{BlockUrl}/rows";
        public string PlantsUrl => $"{BlockUrl}/plants";
        public string PestsUrl => $"{BlockUrl}/pest-observations";
        public string TestsUrl => $"/api/farms/{FarmId}/tests";
    }

    private async Task<Grower> NewGrowerAsync()
    {
        var email = $"{Guid.NewGuid()}@example.com";
        var client = _app.CreateClient();

        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email, Password = Password, ConfirmPassword = Password, FirstName = "Yana", LastName = "Grower"
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });
        var tokens = (await login.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var farm = await PostAsync<FarmResponse>(client, "/api/farms", new UpsertFarmRequest { FarmName = "Pitaya Farm" });
        var block = await PostAsync<FarmBlockResponse>(client, $"/api/farms/{farm.FarmId}/blocks",
            new UpsertFarmBlockRequest { BlockName = "Home" });

        return new Grower(client, farm.FarmId, block.BlockId);
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private static Task<BlockRowResponse> AddRowAsync(Grower g, string label, int sortOrder = 0, string? supportType = null) =>
        PostAsync<BlockRowResponse>(g.Client, g.RowsUrl,
            new UpsertBlockRowRequest { RowLabel = label, SortOrder = sortOrder, SupportType = supportType });

    private static Task<PlantResponse> AddPlantAsync(Grower g, long? rowId, int post) =>
        PostAsync<PlantResponse>(g.Client, g.PlantsUrl, new UpsertPlantRequest(null, Today, null, null, rowId, post, null));

    private static UpsertPestObservationRequest Pest(
        string severity = "Present", long? rowId = null, long? plantId = null, string? treatment = null) => new()
    {
        ObservationDate = Today, PestName = "Stink bug", Severity = severity, RowId = rowId, PlantId = plantId, Treatment = treatment
    };

    private static CreateTestRecordRequest PhTest(long? rowId, decimal ph) => new()
    {
        TestType = "SOIL",
        RowId = rowId,
        SampleDate = Today,
        Results = [new() { AnalyteCode = "pH_water", Value = ph, Unit = "pH" }]
    };

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string title)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(title, problem!.Title);
    }

    // ---------- Auth and ownership ----------

    [Theory]
    [InlineData("/api/farms/1/blocks/1/rows")]
    [InlineData("/api/farms/1/blocks/1/pest-observations")]
    [InlineData("/api/farms/1/tests")]
    public async Task Listing_without_a_token_returns_401(string url)
    {
        var response = await _app.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("rows")]
    [InlineData("pest-observations")]
    public async Task Another_user_s_block_returns_404(string resource)
    {
        var owner = await NewGrowerAsync();
        var stranger = await NewGrowerAsync();

        var viaTheirFarm = await stranger.Client.GetAsync($"{owner.BlockUrl}/{resource}");
        var viaOwnFarm = await stranger.Client.GetAsync($"/api/farms/{stranger.FarmId}/blocks/{owner.BlockId}/{resource}");

        await AssertProblemAsync(viaTheirFarm, HttpStatusCode.NotFound, "Farm not found");
        await AssertProblemAsync(viaOwnFarm, HttpStatusCode.NotFound, "Block not found");
    }

    [Fact]
    public async Task Another_user_s_tests_return_404()
    {
        var owner = await NewGrowerAsync();
        var stranger = await NewGrowerAsync();
        var test = await PostAsync<TestRecordResponse>(owner.Client, owner.TestsUrl, PhTest(null, 6.5m));

        var list = await stranger.Client.GetAsync(owner.TestsUrl);
        var one = await stranger.Client.GetAsync($"/api/farms/{stranger.FarmId}/tests/{test.TestId}");

        await AssertProblemAsync(list, HttpStatusCode.NotFound, "Farm not found");
        await AssertProblemAsync(one, HttpStatusCode.NotFound, "Test not found");
    }

    // ---------- Rows and posts ----------

    [Fact]
    public async Task Rows_default_to_single_post_and_list_in_sort_order()
    {
        var g = await NewGrowerAsync();
        await AddRowAsync(g, "Row 2", sortOrder: 2);
        var row1 = await AddRowAsync(g, "Row 1", sortOrder: 1);
        await AddRowAsync(g, "Trellis A", sortOrder: 3, supportType: "Trellis");

        var rows = (await g.Client.GetFromJsonAsync<List<BlockRowResponse>>(g.RowsUrl))!;

        Assert.Equal(["Row 1", "Row 2", "Trellis A"], rows.Select(r => r.RowLabel));
        Assert.Equal(["SinglePost", "SinglePost", "Trellis"], rows.Select(r => r.SupportType));
        var fetched = await g.Client.GetFromJsonAsync<BlockRowResponse>($"{g.RowsUrl}/{row1.RowId}");
        Assert.Equal(row1, fetched);
    }

    [Fact]
    public async Task Unknown_support_type_returns_400()
    {
        var g = await NewGrowerAsync();

        var response = await g.Client.PostAsJsonAsync(g.RowsUrl, new { rowLabel = "Row 1", supportType = "Wire" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Duplicate_row_label_in_a_block_returns_409()
    {
        var g = await NewGrowerAsync();
        await AddRowAsync(g, "Row 1");
        var row2 = await AddRowAsync(g, "Row 2");

        var create = await g.Client.PostAsJsonAsync(g.RowsUrl, new UpsertBlockRowRequest { RowLabel = " Row 1 " });
        var rename = await g.Client.PutAsJsonAsync($"{g.RowsUrl}/{row2.RowId}", new UpsertBlockRowRequest { RowLabel = "Row 1" });

        await AssertProblemAsync(create, HttpStatusCode.Conflict, "Row label already in use");
        await AssertProblemAsync(rename, HttpStatusCode.Conflict, "Row label already in use");
    }

    [Fact]
    public async Task Updating_a_row_saves_the_new_values()
    {
        var g = await NewGrowerAsync();
        var row = await AddRowAsync(g, "Row 1");

        var response = await g.Client.PutAsJsonAsync($"{g.RowsUrl}/{row.RowId}", new UpsertBlockRowRequest
        {
            RowLabel = "Row 1", SortOrder = 1, SupportType = "Trellis", LengthM = 84.5m, PostSpacingM = 2.5m, Notes = "  Longest row  "
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<BlockRowResponse>())!;
        Assert.Equal("Trellis", updated.SupportType);
        Assert.Equal(84.5m, updated.LengthM);
        Assert.Equal("Longest row", updated.Notes);
    }

    [Fact]
    public async Task Plants_can_be_listed_for_one_row_by_post_number()
    {
        var g = await NewGrowerAsync();
        var row1 = await AddRowAsync(g, "Row 1");
        var row2 = await AddRowAsync(g, "Row 2");
        await AddPlantAsync(g, row1.RowId, post: 2);
        await AddPlantAsync(g, row1.RowId, post: 1);
        await AddPlantAsync(g, row2.RowId, post: 1);

        var plants = (await g.Client.GetFromJsonAsync<List<PlantResponse>>($"{g.PlantsUrl}?rowId={row1.RowId}"))!;

        Assert.Equal([1, 2], plants.Select(p => p.PositionInRow));
        Assert.All(plants, p => Assert.Equal(row1.RowId, p.RowId));
    }

    [Fact]
    public async Task Deleting_a_row_keeps_its_plants_without_a_row()
    {
        var g = await NewGrowerAsync();
        var row = await AddRowAsync(g, "Row 1");
        var plant = await AddPlantAsync(g, row.RowId, post: 1);

        var delete = await g.Client.DeleteAsync($"{g.RowsUrl}/{row.RowId}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        var gone = await g.Client.GetAsync($"{g.RowsUrl}/{row.RowId}");
        await AssertProblemAsync(gone, HttpStatusCode.NotFound, "Row not found");
        var kept = Assert.Single((await g.Client.GetFromJsonAsync<List<PlantResponse>>(g.PlantsUrl))!);
        Assert.Equal(plant.PlantId, kept.PlantId);
        Assert.Null(kept.RowId);
    }

    // ---------- Pests and disease ----------

    [Fact]
    public async Task Pest_on_a_plant_records_the_plant_s_row_and_filters_by_row_and_severity()
    {
        var g = await NewGrowerAsync();
        var row1 = await AddRowAsync(g, "Row 1");
        var row2 = await AddRowAsync(g, "Row 2");
        var plant = await AddPlantAsync(g, row1.RowId, post: 4);

        var created = await PostAsync<PestObservationResponse>(g.Client, g.PestsUrl, Pest("Infestation", plantId: plant.PlantId));
        await PostAsync<PestObservationResponse>(g.Client, g.PestsUrl, Pest("Concern", rowId: row2.RowId));

        Assert.Equal(row1.RowId, created.RowId);
        var inRow1 = (await g.Client.GetFromJsonAsync<List<PestObservationResponse>>($"{g.PestsUrl}?rowId={row1.RowId}"))!;
        Assert.Equal(created.PestObservationId, Assert.Single(inRow1).PestObservationId);
        var concerns = (await g.Client.GetFromJsonAsync<List<PestObservationResponse>>($"{g.PestsUrl}?severity=Concern"))!;
        Assert.Equal(row2.RowId, Assert.Single(concerns).RowId);
    }

    [Fact]
    public async Task Treatment_can_be_added_later_and_observation_deleted()
    {
        var g = await NewGrowerAsync();
        var created = await PostAsync<PestObservationResponse>(g.Client, g.PestsUrl, Pest());
        var url = $"{g.PestsUrl}/{created.PestObservationId}";

        var body = Pest("Concern", treatment: "  Neem oil spray  ");
        var update = await g.Client.PutAsJsonAsync(url, body);

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = (await g.Client.GetFromJsonAsync<PestObservationResponse>(url))!;
        Assert.Equal("Concern", updated.Severity);
        Assert.Equal("Neem oil spray", updated.Treatment);

        Assert.Equal(HttpStatusCode.NoContent, (await g.Client.DeleteAsync(url)).StatusCode);
        await AssertProblemAsync(await g.Client.GetAsync(url), HttpStatusCode.NotFound, "Pest observation not found");
    }

    [Theory]
    [InlineData("""{ "observationDate": "2026-11-27", "pestName": "Cochineal", "severity": "Bad" }""")]
    [InlineData("""{ "observationDate": "2026-11-27", "pestName": "Cochineal" }""")]
    [InlineData("""{ "pestName": "Cochineal", "severity": "Present" }""")]
    [InlineData("""{ "observationDate": "2026-11-27", "severity": "Present" }""")]
    public async Task Invalid_pest_observation_returns_400(string json)
    {
        var g = await NewGrowerAsync();

        var response = await g.Client.PostAsync(g.PestsUrl, new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Pest_with_a_row_or_plant_from_elsewhere_returns_400()
    {
        var g = await NewGrowerAsync();
        var other = await NewGrowerAsync();
        var otherRow = await AddRowAsync(other, "Row 1");
        var row1 = await AddRowAsync(g, "Row 1");
        var row2 = await AddRowAsync(g, "Row 2");
        var plantInRow1 = await AddPlantAsync(g, row1.RowId, post: 1);

        var foreignRow = await g.Client.PostAsJsonAsync(g.PestsUrl, Pest(rowId: otherRow.RowId));
        var wrongRow = await g.Client.PostAsJsonAsync(g.PestsUrl, Pest(rowId: row2.RowId, plantId: plantInRow1.PlantId));

        await AssertProblemAsync(foreignRow, HttpStatusCode.BadRequest, "Invalid request");
        await AssertProblemAsync(wrongRow, HttpStatusCode.BadRequest, "Invalid request");
        Assert.Empty((await g.Client.GetFromJsonAsync<List<PestObservationResponse>>(g.PestsUrl))!);
    }

    // ---------- Leaf and soil tests ----------

    [Fact]
    public async Task Leaf_test_keeps_every_result_and_flags_low_ok_high()
    {
        var g = await NewGrowerAsync();
        var request = new CreateTestRecordRequest
        {
            TestType = "LEAF",
            BlockId = g.BlockId,
            SampleLabel = "Jungle Jim",
            PlantPart = "Leaves",
            LabName = "Eurofins APAL",
            SampleDate = Today,
            Results =
            [
                new() { AnalyteCode = "N", Value = 1.2m, Unit = "%", RangeMin = 1.5m, RangeMax = 2.5m },
                new() { AnalyteCode = "Ca", Value = 2.0m, Unit = "%", RangeMin = 1.0m, RangeMax = 3.0m },
                new() { AnalyteCode = "Zn", Value = 80m, Unit = "mg/kg", RangeMin = 20m, RangeMax = 60m },
                new() { AnalyteCode = "B", Value = 30m, Unit = "mg/kg", RangeMin = 25m },
                new() { AnalyteCode = "Na", Value = 0.05m, Unit = "%" }
            ]
        };

        var created = await PostAsync<TestRecordResponse>(g.Client, g.TestsUrl, request);
        var fetched = (await g.Client.GetFromJsonAsync<TestRecordResponse>($"{g.TestsUrl}/{created.TestId}"))!;

        Assert.Equal(["N", "Ca", "Zn", "B", "Na"], fetched.Results.Select(r => r.AnalyteCode));
        Assert.Equal(["Low", "OK", "High", "OK", null], fetched.Results.Select(r => r.Status));
        Assert.Equal("Eurofins APAL", fetched.LabName);
    }

    [Fact]
    public async Task Ph_tests_per_row_fill_in_the_block_and_filter_by_row_and_type()
    {
        var g = await NewGrowerAsync();
        var row1 = await AddRowAsync(g, "Row 1");
        var row2 = await AddRowAsync(g, "Row 2");
        await PostAsync<TestRecordResponse>(g.Client, g.TestsUrl, PhTest(row1.RowId, 6.2m));
        await PostAsync<TestRecordResponse>(g.Client, g.TestsUrl, PhTest(row2.RowId, 5.4m));
        await PostAsync<TestRecordResponse>(g.Client, g.TestsUrl, new CreateTestRecordRequest
        {
            TestType = "LEAF", Results = [new() { AnalyteCode = "N", Value = 2m, Unit = "%" }]
        });

        var row2Tests = (await g.Client.GetFromJsonAsync<List<TestRecordResponse>>($"{g.TestsUrl}?rowId={row2.RowId}"))!;
        var soilTests = (await g.Client.GetFromJsonAsync<List<TestRecordResponse>>($"{g.TestsUrl}?testType=soil"))!;

        var row2Test = Assert.Single(row2Tests);
        Assert.Equal(g.BlockId, row2Test.BlockId);
        Assert.Equal(5.4m, Assert.Single(row2Test.Results).Value);
        Assert.Equal(2, soilTests.Count);
    }

    [Fact]
    public async Task Invalid_tests_return_400()
    {
        var g = await NewGrowerAsync();
        var other = await NewGrowerAsync();
        var otherRow = await AddRowAsync(other, "Row 1");

        var badType = await g.Client.PostAsJsonAsync(g.TestsUrl,
            new { testType = "WATER", results = new[] { new { analyteCode = "pH_water", value = 6.5, unit = "pH" } } });
        var noResults = await g.Client.PostAsJsonAsync(g.TestsUrl, new { testType = "SOIL", results = Array.Empty<object>() });
        var duplicate = await g.Client.PostAsJsonAsync(g.TestsUrl, new CreateTestRecordRequest
        {
            TestType = "LEAF",
            Results = [new() { AnalyteCode = "Ca", Value = 1m, Unit = "%" }, new() { AnalyteCode = "ca", Value = 2m, Unit = "%" }]
        });
        var badRange = await g.Client.PostAsJsonAsync(g.TestsUrl, new CreateTestRecordRequest
        {
            TestType = "LEAF", Results = [new() { AnalyteCode = "K", Value = 1m, Unit = "%", RangeMin = 3m, RangeMax = 2m }]
        });
        var foreignRow = await g.Client.PostAsJsonAsync(g.TestsUrl, PhTest(otherRow.RowId, 6m));

        Assert.Equal(HttpStatusCode.BadRequest, badType.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noResults.StatusCode);
        await AssertProblemAsync(duplicate, HttpStatusCode.BadRequest, "Invalid request");
        await AssertProblemAsync(badRange, HttpStatusCode.BadRequest, "Invalid request");
        await AssertProblemAsync(foreignRow, HttpStatusCode.BadRequest, "Invalid request");
        Assert.Empty((await g.Client.GetFromJsonAsync<List<TestRecordResponse>>(g.TestsUrl))!);
    }

    [Fact]
    public async Task Deleting_a_test_removes_it()
    {
        var g = await NewGrowerAsync();
        var test = await PostAsync<TestRecordResponse>(g.Client, g.TestsUrl, PhTest(null, 6.8m));

        var delete = await g.Client.DeleteAsync($"{g.TestsUrl}/{test.TestId}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Empty((await g.Client.GetFromJsonAsync<List<TestRecordResponse>>(g.TestsUrl))!);
    }
}
