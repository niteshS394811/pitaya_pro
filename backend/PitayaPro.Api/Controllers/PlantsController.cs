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
[Route("api/farms/{farmId:long}/blocks/{blockId:long}/plants")]
public class PlantsController(PitayaProIdentityDbContext dbContext, ILogger<PlantsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<PlantResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PlantResponse>>> GetPlants(long farmId, long blockId, [FromQuery] long? rowId)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        if (!await BlockIsInFarmAsync(farmId, blockId))
        {
            return BlockNotFoundProblem();
        }

        var query = dbContext.Plants.Where(p => p.BlockId == blockId);

        // "The plants in Row 3, post by post."
        if (rowId.HasValue)
        {
            query = query.Where(p => p.RowId == rowId.Value);
        }

        var plants = await query
            .OrderBy(p => p.PositionInRow)
            .ThenBy(p => p.PlantId)
            .Select(p => new PlantResponse(
                p.PlantId,
                p.BlockId,
                p.VarietyId,
                p.PlantingDate,
                p.Status,
                p.Notes,
                p.RowId,
                p.PositionInRow,
                p.Source
            ))
            .ToListAsync();

        return Ok(plants);
    }

    [HttpPost]
    [ProducesResponseType<PlantResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlantResponse>> CreatePlant(long farmId, long blockId, [FromBody] UpsertPlantRequest request)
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

        // Verify row exists if provided
        if (request.RowId.HasValue)
        {
            var rowExists = await dbContext.BlockRows.AnyAsync(r => r.RowId == request.RowId.Value && r.BlockId == blockId);
            if (!rowExists)
            {
                return InvalidReferenceProblem("Specified row does not exist in this block.");
            }
        }

        var plant = new Plant
        {
            BlockId = blockId,
            VarietyId = request.VarietyId,
            PlantingDate = request.PlantingDate,
            Status = Normalize(request.Status) ?? "Active",
            Notes = Normalize(request.Notes),
            RowId = request.RowId,
            PositionInRow = request.PositionInRow,
            Source = Normalize(request.Source)
        };

        dbContext.Plants.Add(plant);
        await dbContext.SaveChangesAsync();

        var response = new PlantResponse(
            plant.PlantId,
            plant.BlockId,
            plant.VarietyId,
            plant.PlantingDate,
            plant.Status,
            plant.Notes,
            plant.RowId,
            plant.PositionInRow,
            plant.Source
        );

        return CreatedAtAction(nameof(GetPlants), new { farmId, blockId }, response);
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