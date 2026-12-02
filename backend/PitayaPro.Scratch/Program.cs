// Pitaya Pro scratch: acts like a real user, end to end.
//
//   1. POST /api/auth/register   -> creates the user in AspNetUsers (same table the app logs in against)
//   2. POST /api/auth/login      -> gets real access + refresh tokens (row in refresh_tokens)
//   3. POST /api/farms, /blocks  -> through the real API with the bearer token, like the mobile app
//   4. Everything the API has no endpoint for yet (rows, plants, weather, flowering, fertiliser, pruning,
//      lab tests ...) is written straight to the database, owned by that same user's farm
//   5. Prints a row count for every table so you can see all of them have data
//
//   dotnet run --project PitayaPro.Scratch                   run the simulation
//   dotnet run --project PitayaPro.Scratch -- --password-reset  also request a password-reset code
//   dotnet run --project PitayaPro.Scratch -- --cleanup         delete every scratch user and its data
//
// Needs: the API running and pointed at the SAME database as ConnectionStrings__DefaultConnection.

using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PitayaPro.Core.Farms;
using PitayaPro.Core.Flowering;
using PitayaPro.Core.Inputs;
using PitayaPro.Core.LabTests;
using PitayaPro.Infrastructure.Data;

const string ScratchEmailPrefix = "scratch.";
const string ScratchEmailSuffix = "@example.com";   // example.com is reserved: mail to it can never reach a real person
const string ScratchPassword = "Scratch123Pass!";    // fake account, fake password

var apiBase = Environment.GetEnvironmentVariable("API_BASE_URL") ?? "http://localhost:8080";
var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                       ?? Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING");

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Set ConnectionStrings__DefaultConnection to your Neon connection string first (see README).");
    return 1;
}

var dbOptions = new DbContextOptionsBuilder<PitayaProIdentityDbContext>().UseNpgsql(connectionString).Options;
await using var db = new PitayaProIdentityDbContext(dbOptions);

try
{
    if (args.Contains("--cleanup"))
    {
        await CleanupAsync(db);
        return 0;
    }

    var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
    var email = $"{ScratchEmailPrefix}{stamp}{ScratchEmailSuffix}";
    using var api = new ApiSession(apiBase);

    Console.WriteLine($"API:      {apiBase}");
    Console.WriteLine($"Database: {DescribeDatabase(connectionString)}");
    Console.WriteLine();

    // ---- 1. Register (real API) -------------------------------------------------------------
    Step("1. Register a new user through the API");
    var registered = await api.PostAsync<RegisterResult>("/api/auth/register", new
    {
        email,
        password = ScratchPassword,
        confirmPassword = ScratchPassword,
        firstName = "Scratch",
        lastName = "Farmer",
        phoneNumber = "+61400000000"
    });
    Console.WriteLine($"   registered {registered.Email} (user id {registered.UserId})");

    // Safety net: prove the API and this tool are talking to the same database.
    if (!await db.Users.AnyAsync(u => u.Id == registered.UserId))
    {
        throw new InvalidOperationException(
            "The API created the user, but it is not in the database this tool is connected to. " +
            "The API is using a different database (local Postgres? in-memory?). Start the API with the same " +
            "Neon connection string (README step 2) and run again.");
    }
    Console.WriteLine("   confirmed: the user row is in the same database this tool uses");

    // ---- 2. Log in (real API) ---------------------------------------------------------------
    Step("2. Log in with that email and password");
    var tokens = await api.PostAsync<LoginResult>("/api/auth/login", new { email, password = ScratchPassword });
    api.SetToken(tokens.AccessToken);
    Console.WriteLine($"   logged in; access token expires {tokens.AccessTokenExpiresAtUtc:u}");

    // ---- 3. Farm + blocks (real API, bearer token) --------------------------------------------
    Step("3. Create a farm through the API");
    var farm = await api.PostAsync<FarmDto>("/api/farms", new
    {
        farmName = "Scratch Dragon Farm",
        address = "Fictional address, Darwin NT",
        latitude = -12.4634,
        longitude = 130.8456,
        region = "Northern Territory",
        climateZone = "Tropical"
    });
    Console.WriteLine($"   farm {farm.FarmId}: {farm.FarmName}");

    Step("4. Create blocks through the API");
    var blockSpecs = new[]
    {
        (Name: "Block A", Area: 5000m, Lat: -12.4630m, Lon: 130.8450m, Soil: "Sandy loam"),
        (Name: "Block B", Area: 3200m, Lat: -12.4638m, Lon: 130.8462m, Soil: "Red loam"),
        (Name: "Block C", Area: 1800m, Lat: -12.4641m, Lon: 130.8470m, Soil: "Sandy loam")
    };
    var blocks = new List<BlockDto>();
    foreach (var spec in blockSpecs)
    {
        var block = await api.PostAsync<BlockDto>($"/api/farms/{farm.FarmId}/blocks", new
        {
            blockName = spec.Name,
            area = spec.Area,
            latitude = spec.Lat,
            longitude = spec.Lon,
            growingSystem = "Open field",
            trellisSystem = "T-bar trellis",
            irrigationSystem = "Drip irrigation",
            soilType = spec.Soil,
            mulchingType = "Organic mulch",
            notes = "Scratch test block (fake data)"
        });
        blocks.Add(block);
        Console.WriteLine($"   block {block.BlockId}: {block.BlockName} ({block.Area} m2)");
    }

    var myFarms = await api.GetAsync<List<FarmDto>>("/api/farms");
    Console.WriteLine($"   GET /api/farms as this user now returns {myFarms.Count} farm(s)");

    // ---- 5. Everything the API cannot do yet: straight to the database ------------------------------
    Step("5. Fill the remaining tables (no API endpoints for these yet - written directly to the database)");
    await ScratchData.FillAsync(db, registered.UserId, farm, blocks);

    // ---- 6. Optional: password reset -----------------------------------------------------------------
    if (args.Contains("--password-reset"))
    {
        Step("6. Ask for a password-reset code");
        try
        {
            await api.PostAsync("/api/auth/forgot-password", new { email });
            Console.WriteLine("   requested. With no email configured the code is printed in the API log.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"   not created ({ex.Message.Split('\n')[0]})");
        }
    }

    // ---- 7. Log out (real API) ------------------------------------------------------------------
    Step("7. Log out");
    await api.PostAsync("/api/auth/logout", new { refreshToken = tokens.RefreshToken });
    Console.WriteLine("   refresh token revoked");

    // ---- 8. Row counts -------------------------------------------------------------------------
    Step("8. Row count in every table (whole database, not only this user)");
    var counts = new (string Table, int Rows, bool Optional)[]
    {
        ("AspNetUsers", await db.Users.CountAsync(), false),
        ("refresh_tokens", await db.RefreshTokens.CountAsync(), false),
        ("password_reset_codes", await db.PasswordResetCodes.CountAsync(), true),
        ("farms", await db.Farms.CountAsync(), false),
        ("farm_blocks", await db.FarmBlocks.CountAsync(), false),
        ("block_rows", await db.BlockRows.CountAsync(), false),
        ("varieties", await db.Varieties.CountAsync(), false),
        ("plants", await db.Plants.CountAsync(), false),
        ("plant_observations", await db.PlantObservations.CountAsync(), false),
        ("weather_records", await db.WeatherRecords.CountAsync(), false),
        ("weather_remarks", await db.WeatherRemarks.CountAsync(), false),
        ("fertiliser_products", await db.FertiliserProducts.CountAsync(), false),
        ("fertiliser_applications", await db.FertiliserApplications.CountAsync(), false),
        ("pruning_records", await db.PruningRecords.CountAsync(), false),
        ("flowering_events", await db.FloweringEvents.CountAsync(), false),
        ("fruit_results", await db.FruitResults.CountAsync(), false),
        ("test_records", await db.TestRecords.CountAsync(), false),
        ("test_results", await db.TestResults.CountAsync(), false)
    };
    foreach (var (table, rows, optional) in counts)
    {
        var mark = rows > 0 ? "ok   " : optional ? "(opt)" : "EMPTY";
        Console.WriteLine($"   {mark} {table,-24} {rows}");
    }

    Console.WriteLine();
    Console.WriteLine("Done. Log in to the app with:");
    Console.WriteLine($"   email:    {email}");
    Console.WriteLine($"   password: {ScratchPassword}");
    Console.WriteLine("Remove all scratch data later with:  dotnet run --project PitayaPro.Scratch -- --cleanup");
    return 0;
}
catch (HttpRequestException ex) when (ex.StatusCode is null)
{
    Console.Error.WriteLine($"Could not reach the API at {apiBase}. Start it first (README step 2). {ex.Message}");
    return 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"FAILED: {ex.Message}");
    if (ex.InnerException is not null)
    {
        Console.Error.WriteLine($"  caused by: {ex.InnerException.Message}");
    }
    return 1;
}

// ------------------------------------------------------------------------------------------------------

static void Step(string title)
{
    Console.WriteLine();
    Console.WriteLine(title);
}

// Never print the password - only host and database name.
static string DescribeDatabase(string connectionString)
{
    string Pick(string key) => connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries)
        .Select(p => p.Split('=', 2))
        .Where(p => p.Length == 2 && p[0].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
        .Select(p => p[1].Trim())
        .FirstOrDefault() ?? "?";
    return $"{Pick("Host")} / {Pick("Database")}";
}

// Removes every user whose email looks like scratch.<digits>@example.com, plus the data they own.
static async Task CleanupAsync(PitayaProIdentityDbContext db)
{
    var users = await db.Users
        .Where(u => u.Email != null && u.Email.StartsWith("scratch.") && u.Email.EndsWith("@example.com"))
        .Select(u => new { u.Id, u.Email })
        .ToListAsync();

    if (users.Count == 0)
    {
        Console.WriteLine("No scratch users found. Nothing to clean up.");
        return;
    }

    var userIds = users.Select(u => u.Id).ToList();
    var farmIds = await db.Farms.Where(f => userIds.Contains(f.UserId)).Select(f => f.FarmId).ToListAsync();
    var blockIds = await db.FarmBlocks.Where(b => farmIds.Contains(b.FarmId)).Select(b => b.BlockId).ToListAsync();

    Console.WriteLine($"Deleting {users.Count} scratch user(s), {farmIds.Count} farm(s) and everything under them...");

    // pruning_records only link to a block/plant with SET NULL, so a farm delete would leave them orphaned.
    var pruning = await db.PruningRecords
        .Where(p => p.BlockId != null && blockIds.Contains(p.BlockId.Value))
        .ExecuteDeleteAsync();
    Console.WriteLine($"   pruning_records removed: {pruning}");

    // Farms cascade to blocks, rows, plants, observations, weather, remarks, fertiliser applications,
    // flowering events, fruit results and lab tests.
    var farmsDeleted = await db.Farms.Where(f => farmIds.Contains(f.FarmId)).ExecuteDeleteAsync();
    Console.WriteLine($"   farms removed (and everything under them): {farmsDeleted}");

    // Fertiliser products created by the scratch run (applications are already gone).
    var products = await db.FertiliserProducts.Where(p => p.ProductName.StartsWith("Scratch ")).ExecuteDeleteAsync();
    Console.WriteLine($"   fertiliser_products removed: {products}");

    await db.RefreshTokens.Where(t => userIds.Contains(t.UserId)).ExecuteDeleteAsync();
    await db.PasswordResetCodes.Where(c => userIds.Contains(c.UserId)).ExecuteDeleteAsync();
    var usersDeleted = await db.Users.Where(u => userIds.Contains(u.Id)).ExecuteDeleteAsync();
    Console.WriteLine($"   users removed: {usersDeleted}");
    Console.WriteLine("Varieties are shared lookup data and were left in place.");
}

// ---- tiny typed wrappers around the API's JSON ---------------------------------------------------------

record RegisterResult(Guid UserId, string Email, string FirstName, string LastName);
record LoginResult(string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, string RefreshToken, DateTimeOffset RefreshTokenExpiresAtUtc);
record FarmDto(long FarmId, string FarmName, string? Region);
record BlockDto(long BlockId, long FarmId, string BlockName, decimal? Area);

/// <summary>An HTTP session against the API that behaves like the mobile app: JSON in/out, bearer token after login.</summary>
sealed class ApiSession : IDisposable
{
    private readonly HttpClient _http;

    public ApiSession(string baseUrl)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(30) };
    }

    public void SetToken(string? token) =>
        _http.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);

    public async Task<T> PostAsync<T>(string path, object body)
    {
        using var response = await _http.PostAsJsonAsync(path, body);
        await EnsureSuccessAsync(response, $"POST {path}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public async Task PostAsync(string path, object body)
    {
        using var response = await _http.PostAsJsonAsync(path, body);
        await EnsureSuccessAsync(response, $"POST {path}");
    }

    public async Task<T> GetAsync<T>(string path)
    {
        using var response = await _http.GetAsync(path);
        await EnsureSuccessAsync(response, $"GET {path}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    // Shows the API's own error text (ProblemDetails) instead of just a status code.
    private static async Task EnsureSuccessAsync(HttpResponseMessage response, string what)
    {
        if (response.IsSuccessStatusCode) return;
        var text = await response.Content.ReadAsStringAsync();
        throw new InvalidOperationException($"{what} failed with {(int)response.StatusCode} {response.ReasonPhrase}: {text}");
    }

    public void Dispose() => _http.Dispose();
}
