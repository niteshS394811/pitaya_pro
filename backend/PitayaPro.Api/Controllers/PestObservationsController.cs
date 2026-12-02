using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PitayaPro.Api.Auth;
using PitayaPro.Api.Contracts.PestsDisease;
using PitayaPro.Core.PestsDisease;
using PitayaPro.Infrastructure.Data;

namespace PitayaPro.Api.Controllers;

/// <summary>
/// Pest and disease sightings in a block, with the client's levels (Present, Concern, Infestation) and the
/// treatment used. Treatment is often added after the sighting, so observations can be updated.
/// </summary>
[ApiController]
[Authorize]
// No token, or an expired one: the JWT handler answers 401 with an empty body and a WWW-Authenticate header.
[ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
[Route("api/farms/{farmId:long}/blocks/{blockId:long}/pest-observations")]
public class PestObservationsController(PitayaProIdentityDbContext dbContext, ILogger<PestObservationsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<PestObservationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PestObservationResponse>>> GetPestObservations(
        long farmId,
        long blockId,
        [FromQuery] long? rowId,
        [FromQuery] long? plantId,
        [FromQuery] string? severity)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var query = dbContext.PestObservations.Where(o => o.BlockId == blockId);

        if (rowId.HasValue)
        {
            query = query.Where(o => o.RowId == rowId.Value);
        }

        if (plantId.HasValue)
        {
            query = query.Where(o => o.PlantId == plantId.Value);
        }

        if (!string.IsNullOrWhiteSpace(severity))
        {
            query = query.Where(o => o.Severity == severity);
        }

        var observations = await query
            .OrderByDescending(o => o.ObservationDate)
            .ThenByDescending(o => o.CreatedAt)
            .Select(o => ToResponse(o))
            .ToListAsync();

        return Ok(observations);
    }

    [HttpGet("{pestObservationId:long}")]
    [ProducesResponseType<PestObservationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PestObservationResponse>> GetPestObservation(long farmId, long blockId, long pestObservationId)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var observation = await FindAsync(blockId, pestObservationId);
        return observation is null ? ObservationNotFoundProblem() : Ok(ToResponse(observation));
    }

    [HttpPost]
    [ProducesResponseType<PestObservationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PestObservationResponse>> CreatePestObservation(
        long farmId, long blockId, [FromBody] UpsertPestObservationRequest request)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var observation = new PestObservation { BlockId = blockId, CreatedAt = DateTime.UtcNow };
        if (await ApplyAsync(observation, blockId, request) is { } invalid)
        {
            return invalid;
        }

        dbContext.PestObservations.Add(observation);
        await dbContext.SaveChangesAsync();

        logger.LogInformation("Created pest observation {PestObservationId} in block {BlockId}.", observation.PestObservationId, blockId);
        return CreatedAtAction(nameof(GetPestObservation),
            new { farmId, blockId, pestObservationId = observation.PestObservationId }, ToResponse(observation));
    }

    [HttpPut("{pestObservationId:long}")]
    [ProducesResponseType<PestObservationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PestObservationResponse>> UpdatePestObservation(
        long farmId, long blockId, long pestObservationId, [FromBody] UpsertPestObservationRequest request)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var observation = await FindAsync(blockId, pestObservationId);
        if (observation is null)
        {
            return ObservationNotFoundProblem();
        }

        if (await ApplyAsync(observation, blockId, request) is { } invalid)
        {
            return invalid;
        }

        await dbContext.SaveChangesAsync();

        logger.LogInformation("Updated pest observation {PestObservationId} in block {BlockId}.", pestObservationId, blockId);
        return Ok(ToResponse(observation));
    }

    [HttpDelete("{pestObservationId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePestObservation(long farmId, long blockId, long pestObservationId)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var observation = await FindAsync(blockId, pestObservationId);
        if (observation is null)
        {
            return ObservationNotFoundProblem();
        }

        dbContext.PestObservations.Remove(observation);
        await dbContext.SaveChangesAsync();

        logger.LogInformation("Deleted pest observation {PestObservationId} in block {BlockId}.", pestObservationId, blockId);
        return NoContent();
    }

    /// <summary>Checks the row and plant belong to the block, then copies the request onto the entity.
    /// Returns a 400 problem if a reference is wrong (and leaves the entity untouched).</summary>
    private async Task<ObjectResult?> ApplyAsync(PestObservation observation, long blockId, UpsertPestObservationRequest request)
    {
        var rowId = request.RowId;

        if (rowId.HasValue && !await dbContext.BlockRows.AnyAsync(r => r.RowId == rowId.Value && r.BlockId == blockId))
        {
            return InvalidReferenceProblem("Specified row does not exist in this block.");
        }

        if (request.PlantId.HasValue)
        {
            var plant = await dbContext.Plants
                .Where(p => p.PlantId == request.PlantId.Value && p.BlockId == blockId)
                .Select(p => new { p.RowId })
                .FirstOrDefaultAsync();
            if (plant is null)
            {
                return InvalidReferenceProblem("Specified plant does not exist in this block.");
            }

            if (rowId.HasValue && plant.RowId.HasValue && plant.RowId != rowId)
            {
                return InvalidReferenceProblem("Specified plant is in a different row.");
            }

            // Sighting on a plant: record its row too, so per-row filters find it.
            rowId ??= plant.RowId;
        }

        observation.RowId = rowId;
        observation.PlantId = request.PlantId;
        observation.ObservationDate = request.ObservationDate!.Value; // [Required] guarantees this.
        observation.PestName = request.PestName.Trim();
        observation.Severity = request.Severity;
        observation.Treatment = Normalize(request.Treatment);
        observation.TreatmentDate = request.TreatmentDate;
        observation.Notes = Normalize(request.Notes);
        return null;
    }

    /// <summary>404 problem if the farm isn't the caller's or the block isn't in it; otherwise null.</summary>
    private async Task<ObjectResult?> CheckBlockAsync(long farmId, long blockId)
    {
        var userId = User.GetUserId();
        if (userId is null || !await dbContext.Farms.AnyAsync(f => f.FarmId == farmId && f.UserId == userId))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Farm not found", detail: "No farm exists with this id.");
        }

        if (!await dbContext.FarmBlocks.AnyAsync(b => b.BlockId == blockId && b.FarmId == farmId))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Block not found", detail: "No block exists with this id on this farm.");
        }

        return null;
    }

    private Task<PestObservation?> FindAsync(long blockId, long pestObservationId) =>
        dbContext.PestObservations.FirstOrDefaultAsync(o => o.BlockId == blockId && o.PestObservationId == pestObservationId);

    private ObjectResult ObservationNotFoundProblem() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Pest observation not found",
            detail: "No pest observation exists with this id in this block.");

    private ObjectResult InvalidReferenceProblem(string detail) =>
        Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: detail);

    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static PestObservationResponse ToResponse(PestObservation o) => new(
        o.PestObservationId, o.BlockId, o.RowId, o.PlantId, o.ObservationDate, o.PestName, o.Severity,
        o.Treatment, o.TreatmentDate, o.Notes, o.CreatedAt);
}
