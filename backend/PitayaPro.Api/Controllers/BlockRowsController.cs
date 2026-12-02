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
/// Planting rows in a block. The client numbers both the row and the post: the row is this resource, the post
/// number is <c>positionInRow</c> on each plant. Most rows are single posts; short trellis rows are planned.
/// </summary>
[ApiController]
[Authorize]
// No token, or an expired one: the JWT handler answers 401 with an empty body and a WWW-Authenticate header.
[ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
[Route("api/farms/{farmId:long}/blocks/{blockId:long}/rows")]
public class BlockRowsController(PitayaProIdentityDbContext dbContext, ILogger<BlockRowsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<BlockRowResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<BlockRowResponse>>> GetRows(long farmId, long blockId)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var rows = await dbContext.BlockRows
            .Where(r => r.BlockId == blockId)
            .OrderBy(r => r.SortOrder)
            .ThenBy(r => r.RowLabel)
            .Select(r => ToResponse(r))
            .ToListAsync();

        return Ok(rows);
    }

    [HttpGet("{rowId:long}")]
    [ProducesResponseType<BlockRowResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BlockRowResponse>> GetRow(long farmId, long blockId, long rowId)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var row = await FindRowAsync(blockId, rowId);
        return row is null ? RowNotFoundProblem() : Ok(ToResponse(row));
    }

    [HttpPost]
    [ProducesResponseType<BlockRowResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BlockRowResponse>> CreateRow(long farmId, long blockId, [FromBody] UpsertBlockRowRequest request)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var rowLabel = request.RowLabel.Trim();
        if (await dbContext.BlockRows.AnyAsync(r => r.BlockId == blockId && r.RowLabel == rowLabel))
        {
            return DuplicateLabelProblem();
        }

        var row = new BlockRow { BlockId = blockId };
        Apply(row, rowLabel, request);
        dbContext.BlockRows.Add(row);

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Lost a race with a near-simultaneous request; the unique index is the real guard.
            return DuplicateLabelProblem();
        }

        logger.LogInformation("Created row {RowId} in block {BlockId}.", row.RowId, blockId);
        return CreatedAtAction(nameof(GetRow), new { farmId, blockId, rowId = row.RowId }, ToResponse(row));
    }

    [HttpPut("{rowId:long}")]
    [ProducesResponseType<BlockRowResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BlockRowResponse>> UpdateRow(long farmId, long blockId, long rowId, [FromBody] UpsertBlockRowRequest request)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var row = await FindRowAsync(blockId, rowId);
        if (row is null)
        {
            return RowNotFoundProblem();
        }

        var rowLabel = request.RowLabel.Trim();
        if (await dbContext.BlockRows.AnyAsync(r => r.BlockId == blockId && r.RowLabel == rowLabel && r.RowId != rowId))
        {
            return DuplicateLabelProblem();
        }

        Apply(row, rowLabel, request);

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return DuplicateLabelProblem();
        }

        logger.LogInformation("Updated row {RowId} in block {BlockId}.", rowId, blockId);
        return Ok(ToResponse(row));
    }

    /// <summary>Plants, pest observations and tests in the row are kept; they just lose their row.</summary>
    [HttpDelete("{rowId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRow(long farmId, long blockId, long rowId)
    {
        if (await CheckBlockAsync(farmId, blockId) is { } notFound)
        {
            return notFound;
        }

        var row = await FindRowAsync(blockId, rowId);
        if (row is null)
        {
            return RowNotFoundProblem();
        }

        // Postgres clears row_id itself (ON DELETE SET NULL). Loading the dependants lets EF do the same
        // on the in-memory database used in dev and tests, so both behave alike.
        await dbContext.Plants.Where(p => p.RowId == rowId).LoadAsync();
        await dbContext.PestObservations.Where(p => p.RowId == rowId).LoadAsync();
        await dbContext.TestRecords.Where(t => t.RowId == rowId).LoadAsync();

        dbContext.BlockRows.Remove(row);
        await dbContext.SaveChangesAsync();

        logger.LogInformation("Deleted row {RowId} in block {BlockId}.", rowId, blockId);
        return NoContent();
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

    private Task<BlockRow?> FindRowAsync(long blockId, long rowId) =>
        dbContext.BlockRows.FirstOrDefaultAsync(r => r.BlockId == blockId && r.RowId == rowId);

    private ObjectResult RowNotFoundProblem() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Row not found", detail: "No row exists with this id in this block.");

    private ObjectResult DuplicateLabelProblem() =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "Row label already in use",
            detail: "This block already has a row with this label.");

    private static void Apply(BlockRow row, string rowLabel, UpsertBlockRowRequest request)
    {
        row.RowLabel = rowLabel;
        row.SortOrder = request.SortOrder ?? 0;
        row.SupportType = request.SupportType ?? RowSupportTypes.SinglePost;
        row.OrientationDegrees = request.OrientationDegrees;
        row.LengthM = request.LengthM;
        row.StartLatitude = request.StartLatitude;
        row.StartLongitude = request.StartLongitude;
        row.EndLatitude = request.EndLatitude;
        row.EndLongitude = request.EndLongitude;

        // A row drawn on the map gives its length and bearing for free, unless the grower entered their own.
        if (request.HasLine)
        {
            double lat1 = (double)request.StartLatitude!.Value, lng1 = (double)request.StartLongitude!.Value;
            double lat2 = (double)request.EndLatitude!.Value, lng2 = (double)request.EndLongitude!.Value;
            row.LengthM ??= Math.Min(999_999.99m, Math.Round((decimal)GeoMath.DistanceM(lat1, lng1, lat2, lng2), 2));
            row.OrientationDegrees ??= Math.Round((decimal)GeoMath.BearingDegrees(lat1, lng1, lat2, lng2), 2) % 360;
        }
        row.PostSpacingM = request.PostSpacingM;
        row.RowSpacingM = request.RowSpacingM;
        row.Notes = Normalize(request.Notes);
    }

    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static BlockRowResponse ToResponse(BlockRow r) => new(
        r.RowId, r.BlockId, r.RowLabel, r.SortOrder, r.SupportType, r.OrientationDegrees, r.LengthM,
        r.PostSpacingM, r.RowSpacingM, r.Notes, r.StartLatitude, r.StartLongitude, r.EndLatitude, r.EndLongitude);
}
