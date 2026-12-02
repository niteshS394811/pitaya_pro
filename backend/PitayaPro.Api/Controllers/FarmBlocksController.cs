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
/// Blocks have no direct owner column - ownership is "does the block's farm belong to me."
/// Every lookup here joins through the farm, so a block on someone else's farm is
/// indistinguishable from a block that doesn't exist (both are 404).
/// </summary>
[ApiController]
[Authorize]
// No token, or an expired one: the JWT handler answers 401 with an empty body and a WWW-Authenticate header.
[ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
[Route("api/farms/{farmId:long}/blocks")]
public class FarmBlocksController(PitayaProIdentityDbContext dbContext, ILogger<FarmBlocksController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<FarmBlockResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<FarmBlockResponse>>> GetBlocks(long farmId)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        var blocks = await dbContext.FarmBlocks
            .Where(b => b.FarmId == farmId)
            .OrderBy(b => b.BlockName)
            .ToListAsync();

        return Ok(blocks.Select(ToResponse).ToList());
    }

    [HttpGet("{blockId}")]
    [ProducesResponseType<FarmBlockResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FarmBlockResponse>> GetBlock(long farmId, long blockId)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        var block = await FindBlockInFarmAsync(farmId, blockId);
        return block is null ? BlockNotFoundProblem() : Ok(ToResponse(block));
    }

    [HttpPost]
    [ProducesResponseType<FarmBlockResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FarmBlockResponse>> CreateBlock(long farmId, [FromBody] UpsertFarmBlockRequest request)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        var blockName = request.BlockName.Trim();
        if (await dbContext.FarmBlocks.AnyAsync(b => b.FarmId == farmId && b.BlockName == blockName))
        {
            return DuplicateNameProblem();
        }

        var block = new FarmBlock
        {
            FarmId = farmId,
            BlockName = blockName,
            Area = request.Area,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            GrowingSystem = Normalize(request.GrowingSystem),
            TrellisSystem = Normalize(request.TrellisSystem),
            IrrigationSystem = Normalize(request.IrrigationSystem),
            SoilType = Normalize(request.SoilType),
            MulchingType = Normalize(request.MulchingType),
            Notes = Normalize(request.Notes),
            BoundaryGeoJson = request.Boundary?.ToJson()
        };

        dbContext.FarmBlocks.Add(block);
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

        logger.LogInformation("Created block {BlockId} under farm {FarmId}.", block.BlockId, farmId);
        return CreatedAtAction(nameof(GetBlock), new { farmId, blockId = block.BlockId }, ToResponse(block));
    }

    [HttpPut("{blockId}")]
    [ProducesResponseType<FarmBlockResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FarmBlockResponse>> UpdateBlock(long farmId, long blockId, [FromBody] UpsertFarmBlockRequest request)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        var block = await FindBlockInFarmAsync(farmId, blockId);
        if (block is null)
        {
            return BlockNotFoundProblem();
        }

        var blockName = request.BlockName.Trim();
        var nameTaken = await dbContext.FarmBlocks
            .AnyAsync(b => b.FarmId == farmId && b.BlockName == blockName && b.BlockId != blockId);
        if (nameTaken)
        {
            return DuplicateNameProblem();
        }

        block.BlockName = blockName;
        block.Area = request.Area;
        block.Latitude = request.Latitude;
        block.Longitude = request.Longitude;
        block.GrowingSystem = Normalize(request.GrowingSystem);
        block.TrellisSystem = Normalize(request.TrellisSystem);
        block.IrrigationSystem = Normalize(request.IrrigationSystem);
        block.SoilType = Normalize(request.SoilType);
        block.MulchingType = Normalize(request.MulchingType);
        block.Notes = Normalize(request.Notes);
        block.BoundaryGeoJson = request.Boundary?.ToJson();

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return DuplicateNameProblem();
        }

        logger.LogInformation("Updated block {BlockId} under farm {FarmId}.", blockId, farmId);
        return Ok(ToResponse(block));
    }

    [HttpDelete("{blockId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteBlock(long farmId, long blockId)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        var block = await FindBlockInFarmAsync(farmId, blockId);
        if (block is null)
        {
            return BlockNotFoundProblem();
        }

        dbContext.FarmBlocks.Remove(block);
        await dbContext.SaveChangesAsync();

        logger.LogInformation("Deleted block {BlockId} under farm {FarmId}.", blockId, farmId);
        return NoContent();
    }

    private async Task<bool> OwnsFarmAsync(long farmId)
    {
        var userId = User.GetUserId()!.Value;
        return await dbContext.Farms.AnyAsync(f => f.FarmId == farmId && f.UserId == userId);
    }

    private Task<FarmBlock?> FindBlockInFarmAsync(long farmId, long blockId) =>
        dbContext.FarmBlocks.FirstOrDefaultAsync(b => b.FarmId == farmId && b.BlockId == blockId);

    private ObjectResult FarmNotFoundProblem() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Farm not found", detail: "No farm exists with this id.");

    private ObjectResult BlockNotFoundProblem() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Block not found", detail: "No block exists with this id on this farm.");

    private ObjectResult DuplicateNameProblem() =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "Block name already in use",
            detail: "This farm already has a block with this name.");

    /// <summary>Trims an optional free-text field and turns a now-empty result into null, so
    /// " " isn't stored as a meaningfully different value from "not provided".</summary>
    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static FarmBlockResponse ToResponse(FarmBlock block) => new(
        block.BlockId, block.FarmId, block.BlockName, block.Area, block.Latitude, block.Longitude,
        block.GrowingSystem, block.TrellisSystem, block.IrrigationSystem, block.SoilType, block.MulchingType, block.Notes,
        GeoJsonPolygon.FromJson(block.BoundaryGeoJson));
}
