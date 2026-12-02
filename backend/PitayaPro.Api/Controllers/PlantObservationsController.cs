using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PitayaPro.Api.Contracts.Farms;
using PitayaPro.Core.Farms;
using PitayaPro.Infrastructure.Data;
using System.Security.Claims;

namespace PitayaPro.Api.Controllers;

[ApiController]
[Authorize]
// No token, or an expired one: the JWT handler answers 401 with an empty body and a WWW-Authenticate header.
[ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
[Route("api/farms/{farmId:long}/blocks/{blockId:long}/observations")]
public class PlantObservationsController(PitayaProIdentityDbContext dbContext, ILogger<PlantObservationsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<PlantObservationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PlantObservationResponse>>> GetObservations(
        long farmId, 
        long blockId, 
        [FromQuery] long? plantId, 
        [FromQuery] long? varietyId)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        if (!await BlockIsInFarmAsync(farmId, blockId))
        {
            return BlockNotFoundProblem();
        }

        var query = dbContext.PlantObservations.Where(o => o.BlockId == blockId);

        if (plantId.HasValue)
        {
            query = query.Where(o => o.PlantId == plantId.Value);
        }

        if (varietyId.HasValue)
        {
            query = query.Where(o => o.VarietyId == varietyId.Value);
        }

        var observations = await query
            .OrderByDescending(o => o.ObservationDate)
            .ThenByDescending(o => o.CreatedAt)
            .Select(o => new PlantObservationResponse(
                o.ObservationId,
                o.BlockId,
                o.VarietyId,
                o.PlantId,
                o.ObservationDate,
                o.Stage,
                o.Growth,
                o.BudCount,
                o.FlowerCount,
                o.FruitCount,
                o.Notes,
                o.CreatedAt
            ))
            .ToListAsync();

        return Ok(observations);
    }

    [HttpPost]
    [ProducesResponseType<PlantObservationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlantObservationResponse>> CreateObservation(
        long farmId, 
        long blockId, 
        [FromBody] CreatePlantObservationRequest request)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        if (!await BlockIsInFarmAsync(farmId, blockId))
        {
            return BlockNotFoundProblem();
        }

        // Verify variety exists if provided
        if (request.VarietyId.HasValue)
        {
            var varietyExists = await dbContext.Varieties.AnyAsync(v => v.VarietyId == request.VarietyId.Value);
            if (!varietyExists)
            {
                return InvalidReferenceProblem("Specified variety does not exist.");
            }
        }

        // Verify plant exists and belongs to this block if provided
        if (request.PlantId.HasValue)
        {
            var plantExists = await dbContext.Plants.AnyAsync(p => p.PlantId == request.PlantId.Value && p.BlockId == blockId);
            if (!plantExists)
            {
                return InvalidReferenceProblem("Specified plant does not exist in this block.");
            }
        }

        var observation = new PlantObservation
        {
            BlockId = blockId,
            VarietyId = request.VarietyId,
            PlantId = request.PlantId,
            ObservationDate = request.ObservationDate!.Value, // [Required] guarantees this.
            Stage = request.Stage,
            Growth = request.Growth,
            BudCount = request.BudCount,
            FlowerCount = request.FlowerCount,
            FruitCount = request.FruitCount,
            Notes = Normalize(request.Notes),
            CreatedAt = DateTime.UtcNow
        };

        dbContext.PlantObservations.Add(observation);
        await dbContext.SaveChangesAsync();

        var response = new PlantObservationResponse(
            observation.ObservationId,
            observation.BlockId,
            observation.VarietyId,
            observation.PlantId,
            observation.ObservationDate,
            observation.Stage,
            observation.Growth,
            observation.BudCount,
            observation.FlowerCount,
            observation.FruitCount,
            observation.Notes,
            observation.CreatedAt
        );

        return CreatedAtAction(nameof(GetObservations), new { farmId, blockId }, response);
    }

    // Owning the farm isn't enough: the block id in the URL must belong to that farm too,
    // otherwise a caller could reach another user's block through their own farm id.
    private Task<bool> BlockIsInFarmAsync(long farmId, long blockId) =>
        dbContext.FarmBlocks.AnyAsync(b => b.BlockId == blockId && b.FarmId == farmId);

    private ObjectResult FarmNotFoundProblem() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Farm not found", detail: "No farm exists with this id.");

    private ObjectResult BlockNotFoundProblem() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Block not found", detail: "No block exists with this id on this farm.");

    private ObjectResult InvalidReferenceProblem(string detail) =>
        Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: detail);

    private async Task<bool> OwnsFarmAsync(long farmId)
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
        {
            return false;
        }

        return await dbContext.Farms.AnyAsync(f => f.FarmId == farmId && f.UserId == userId);
    }

    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}