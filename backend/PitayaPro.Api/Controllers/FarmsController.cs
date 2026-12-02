using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PitayaPro.Api.Auth;
using PitayaPro.Api.Contracts.Farms;
using PitayaPro.Api.Contracts.Geo;
using PitayaPro.Core.Farms;
using PitayaPro.Infrastructure.Data;

namespace PitayaPro.Api.Controllers;

/// <summary>
/// Every endpoint here is scoped to the caller's own farms. A farm that exists but belongs
/// to someone else returns 404, the same as a farm that doesn't exist at all - so a caller
/// can never tell the two apart.
/// </summary>
[ApiController]
[Authorize]
// No token, or an expired one: the JWT handler answers 401 with an empty body and a WWW-Authenticate header.
[ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
[Route("api/farms")]
public class FarmsController(PitayaProIdentityDbContext dbContext, ILogger<FarmsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<FarmResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<FarmResponse>>> GetFarms()
    {
        var userId = User.GetUserId()!.Value; // [Authorize] + a valid JWT guarantees this is set.

        var farms = await dbContext.Farms
            .Where(f => f.UserId == userId)
            .OrderBy(f => f.FarmName)
            .Select(f => ToResponse(f))
            .ToListAsync();

        return Ok(farms);
    }

    [HttpGet("{id}")]
    [ProducesResponseType<FarmResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FarmResponse>> GetFarm(long id)
    {
        var farm = await FindOwnedFarmAsync(id);
        return farm is null ? NotFoundProblem() : Ok(ToResponse(farm));
    }

    [HttpPost]
    [ProducesResponseType<FarmResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FarmResponse>> CreateFarm([FromBody] UpsertFarmRequest request)
    {
        var userId = User.GetUserId()!.Value;
        var farmName = request.FarmName.Trim();

        if (await dbContext.Farms.AnyAsync(f => f.UserId == userId && f.FarmName == farmName))
        {
            return DuplicateNameProblem();
        }

        var farm = new Farm
        {
            UserId = userId,
            FarmName = farmName,
            Address = Normalize(request.Address),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Region = Normalize(request.Region),
            ClimateZone = Normalize(request.ClimateZone),
            BoundaryGeoJson = request.Boundary?.ToJson()
        };

        dbContext.Farms.Add(farm);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Two near-simultaneous requests both passed the AnyAsync check above before either
            // committed - the database's own unique index is the real guard against that race.
            return DuplicateNameProblem();
        }

        logger.LogInformation("User {UserId} created farm {FarmId}.", userId, farm.FarmId);
        return CreatedAtAction(nameof(GetFarm), new { id = farm.FarmId }, ToResponse(farm));
    }

    [HttpPut("{id}")]
    [ProducesResponseType<FarmResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FarmResponse>> UpdateFarm(long id, [FromBody] UpsertFarmRequest request)
    {
        var farm = await FindOwnedFarmAsync(id);
        if (farm is null)
        {
            return NotFoundProblem();
        }

        var farmName = request.FarmName.Trim();
        var nameTaken = await dbContext.Farms
            .AnyAsync(f => f.UserId == farm.UserId && f.FarmName == farmName && f.FarmId != id);
        if (nameTaken)
        {
            return DuplicateNameProblem();
        }

        farm.FarmName = farmName;
        farm.Address = Normalize(request.Address);
        farm.Latitude = request.Latitude;
        farm.Longitude = request.Longitude;
        farm.Region = Normalize(request.Region);
        farm.ClimateZone = Normalize(request.ClimateZone);
        farm.BoundaryGeoJson = request.Boundary?.ToJson();

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return DuplicateNameProblem();
        }

        logger.LogInformation("User {UserId} updated farm {FarmId}.", farm.UserId, farm.FarmId);
        return Ok(ToResponse(farm));
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteFarm(long id)
    {
        var farm = await FindOwnedFarmAsync(id);
        if (farm is null)
        {
            return NotFoundProblem();
        }

        dbContext.Farms.Remove(farm);
        await dbContext.SaveChangesAsync();

        logger.LogInformation("User {UserId} deleted farm {FarmId}.", farm.UserId, farm.FarmId);
        return NoContent();
    }

    /// <summary>Null if the farm doesn't exist OR belongs to someone else - callers treat both as 404.</summary>
    private async Task<Farm?> FindOwnedFarmAsync(long farmId)
    {
        var userId = User.GetUserId()!.Value;
        return await dbContext.Farms.FirstOrDefaultAsync(f => f.FarmId == farmId && f.UserId == userId);
    }

    private ObjectResult NotFoundProblem() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Farm not found",
            detail: "No farm exists with this id.");

    private ObjectResult DuplicateNameProblem() =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "Farm name already in use",
            detail: "You already have a farm with this name.");

    /// <summary>Trims an optional free-text field and turns a now-empty result into null, so
    /// " " isn't stored as a meaningfully different value from "not provided".</summary>
    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static FarmResponse ToResponse(Farm farm) =>
        new(farm.FarmId, farm.FarmName, farm.Address, farm.Latitude, farm.Longitude, farm.Region, farm.ClimateZone, farm.CreatedAt,
            GeoJsonPolygon.FromJson(farm.BoundaryGeoJson));
}
