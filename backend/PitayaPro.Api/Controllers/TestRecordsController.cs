using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PitayaPro.Api.Auth;
using PitayaPro.Api.Contracts.LabTests;
using PitayaPro.Core.LabTests;
using PitayaPro.Infrastructure.Data;

namespace PitayaPro.Api.Controllers;

/// <summary>
/// Soil and leaf tests: a lab report (e.g. the client's Eurofins APAL leaf test) or the client's own pH checks
/// row by row. The client says every result matters because they work together (calcium and micronutrients
/// included), so every analyte sent is stored and returned; nothing is filtered out.
/// </summary>
[ApiController]
[Authorize]
// No token, or an expired one: the JWT handler answers 401 with an empty body and a WWW-Authenticate header.
[ProducesResponseType(typeof(void), StatusCodes.Status401Unauthorized)]
[Route("api/farms/{farmId:long}/tests")]
public class TestRecordsController(PitayaProIdentityDbContext dbContext, ILogger<TestRecordsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<TestRecordResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<TestRecordResponse>>> GetTests(
        long farmId,
        [FromQuery] string? testType,
        [FromQuery] long? blockId,
        [FromQuery] long? rowId)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        var query = dbContext.TestRecords.Include(t => t.Results).Where(t => t.FarmId == farmId);

        if (!string.IsNullOrWhiteSpace(testType))
        {
            var type = testType.Trim().ToUpperInvariant();
            query = query.Where(t => t.TestType == type);
        }

        if (blockId.HasValue)
        {
            query = query.Where(t => t.BlockId == blockId.Value);
        }

        if (rowId.HasValue)
        {
            query = query.Where(t => t.RowId == rowId.Value);
        }

        var tests = await query
            .OrderByDescending(t => t.SampleDate ?? t.ResultDate)
            .ThenByDescending(t => t.TestId)
            .ToListAsync();

        return Ok(tests.Select(ToResponse).ToList());
    }

    [HttpGet("{testId:long}")]
    [ProducesResponseType<TestRecordResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TestRecordResponse>> GetTest(long farmId, long testId)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        var test = await dbContext.TestRecords.Include(t => t.Results)
            .FirstOrDefaultAsync(t => t.FarmId == farmId && t.TestId == testId);
        return test is null ? TestNotFoundProblem() : Ok(ToResponse(test));
    }

    /// <summary>Saves the report header and all its results in one go.</summary>
    [HttpPost]
    [ProducesResponseType<TestRecordResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TestRecordResponse>> CreateTest(long farmId, [FromBody] CreateTestRecordRequest request)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        var results = request.Results.Select(r => new TestResult
        {
            AnalyteCode = r.AnalyteCode.Trim(),
            Value = r.Value!.Value, // [Required] guarantees this.
            Unit = r.Unit.Trim(),
            RangeMin = r.RangeMin,
            RangeMax = r.RangeMax
        }).ToList();

        var duplicate = results.GroupBy(r => r.AnalyteCode, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            return InvalidRequestProblem($"Analyte '{duplicate.Key}' appears more than once.");
        }

        var badRange = results.FirstOrDefault(r => r.RangeMin > r.RangeMax);
        if (badRange is not null)
        {
            return InvalidRequestProblem($"Analyte '{badRange.AnalyteCode}' has rangeMin greater than rangeMax.");
        }

        var blockId = request.BlockId;

        if (blockId.HasValue && !await dbContext.FarmBlocks.AnyAsync(b => b.BlockId == blockId.Value && b.FarmId == farmId))
        {
            return InvalidRequestProblem("Specified block does not exist on this farm.");
        }

        if (request.RowId.HasValue)
        {
            var rowBlockId = await dbContext.BlockRows
                .Where(r => r.RowId == request.RowId.Value && r.Block.FarmId == farmId)
                .Select(r => (long?)r.BlockId)
                .FirstOrDefaultAsync();
            if (rowBlockId is null || (blockId.HasValue && rowBlockId != blockId))
            {
                return InvalidRequestProblem(blockId.HasValue
                    ? "Specified row does not exist in this block."
                    : "Specified row does not exist on this farm.");
            }

            blockId = rowBlockId;
        }

        if (request.PlantId.HasValue)
        {
            var plantBlockId = await dbContext.Plants
                .Where(p => p.PlantId == request.PlantId.Value && p.Block.FarmId == farmId)
                .Select(p => (long?)p.BlockId)
                .FirstOrDefaultAsync();
            if (plantBlockId is null || (blockId.HasValue && plantBlockId != blockId))
            {
                return InvalidRequestProblem(blockId.HasValue
                    ? "Specified plant does not exist in this block."
                    : "Specified plant does not exist on this farm.");
            }

            blockId = plantBlockId;
        }

        if (request.VarietyId.HasValue && !await dbContext.Varieties.AnyAsync(v => v.VarietyId == request.VarietyId.Value))
        {
            return InvalidRequestProblem("Specified variety does not exist.");
        }

        var test = new TestRecord
        {
            FarmId = farmId,
            BlockId = blockId,
            RowId = request.RowId,
            VarietyId = request.VarietyId,
            PlantId = request.PlantId,
            TestType = request.TestType,
            SampleLabel = Normalize(request.SampleLabel),
            PlantPart = Normalize(request.PlantPart),
            LabName = Normalize(request.LabName),
            LabFileNo = Normalize(request.LabFileNo),
            AnalysisPackage = Normalize(request.AnalysisPackage),
            SampleDate = request.SampleDate,
            DateReceived = request.DateReceived,
            ResultDate = request.ResultDate,
            CropStage = Normalize(request.CropStage),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            ReportUrl = Normalize(request.ReportUrl),
            Notes = Normalize(request.Notes),
            Results = results
        };

        dbContext.TestRecords.Add(test);
        await dbContext.SaveChangesAsync();

        logger.LogInformation("Created {TestType} test {TestId} with {ResultCount} results on farm {FarmId}.",
            test.TestType, test.TestId, results.Count, farmId);
        return CreatedAtAction(nameof(GetTest), new { farmId, testId = test.TestId }, ToResponse(test));
    }

    [HttpDelete("{testId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTest(long farmId, long testId)
    {
        if (!await OwnsFarmAsync(farmId))
        {
            return FarmNotFoundProblem();
        }

        // Results are loaded so EF removes them on the in-memory database too (Postgres cascades on its own).
        var test = await dbContext.TestRecords.Include(t => t.Results)
            .FirstOrDefaultAsync(t => t.FarmId == farmId && t.TestId == testId);
        if (test is null)
        {
            return TestNotFoundProblem();
        }

        dbContext.TestRecords.Remove(test);
        await dbContext.SaveChangesAsync();

        logger.LogInformation("Deleted test {TestId} on farm {FarmId}.", testId, farmId);
        return NoContent();
    }

    /// <summary>Low / OK / High against the lab's desirable range; null when the result has no range at all.</summary>
    internal static string? StatusOf(TestResult r)
    {
        if (r.RangeMin is null && r.RangeMax is null)
        {
            return null;
        }

        if (r.RangeMin is { } min && r.Value < min)
        {
            return "Low";
        }

        if (r.RangeMax is { } max && r.Value > max)
        {
            return "High";
        }

        return "OK";
    }

    private async Task<bool> OwnsFarmAsync(long farmId)
    {
        var userId = User.GetUserId();
        return userId is not null && await dbContext.Farms.AnyAsync(f => f.FarmId == farmId && f.UserId == userId);
    }

    private ObjectResult FarmNotFoundProblem() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Farm not found", detail: "No farm exists with this id.");

    private ObjectResult TestNotFoundProblem() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Test not found", detail: "No test exists with this id on this farm.");

    private ObjectResult InvalidRequestProblem(string detail) =>
        Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid request", detail: detail);

    private static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static TestRecordResponse ToResponse(TestRecord t) => new(
        t.TestId, t.FarmId, t.BlockId, t.RowId, t.VarietyId, t.PlantId, t.TestType, t.SampleLabel, t.PlantPart,
        t.LabName, t.LabFileNo, t.AnalysisPackage, t.SampleDate, t.DateReceived, t.ResultDate, t.CropStage,
        t.Latitude, t.Longitude, t.ReportUrl, t.Notes,
        t.Results
            .OrderBy(r => r.ResultId)
            .Select(r => new TestResultResponse(r.ResultId, r.AnalyteCode, r.Value, r.Unit, r.RangeMin, r.RangeMax, StatusOf(r)))
            .ToList());
}
