using System.ComponentModel.DataAnnotations;
using PitayaPro.Core.LabTests;

namespace PitayaPro.Api.Contracts.LabTests;

public record TestRecordResponse(
    long TestId,
    long FarmId,
    long? BlockId,
    long? RowId,
    long? VarietyId,
    long? PlantId,
    string TestType,
    string? SampleLabel,
    string? PlantPart,
    string? LabName,
    string? LabFileNo,
    string? AnalysisPackage,
    DateOnly? SampleDate,
    DateOnly? DateReceived,
    DateOnly? ResultDate,
    string? CropStage,
    decimal? Latitude,
    decimal? Longitude,
    string? ReportUrl,
    string? Notes,
    List<TestResultResponse> Results);

/// <param name="Status">Low, OK or High against the lab's range; null when the result has no range.</param>
public record TestResultResponse(
    long ResultId,
    string AnalyteCode,
    decimal Value,
    string Unit,
    decimal? RangeMin,
    decimal? RangeMax,
    string? Status);

public class CreateTestRecordRequest
{
    /// <summary>SOIL or LEAF.</summary>
    [Required, AllowedValues(TestTypes.Soil, TestTypes.Leaf)]
    public required string TestType { get; init; }

    /// <summary>Must be a block on this farm.</summary>
    public long? BlockId { get; init; }

    /// <summary>Must be a row on this farm (and in blockId, if given). blockId is filled in from the row when left out.</summary>
    public long? RowId { get; init; }

    public long? VarietyId { get; init; }

    /// <summary>Must be a plant on this farm (and in blockId, if given).</summary>
    public long? PlantId { get; init; }

    // Lengths match the test_records columns.
    [MaxLength(200)]
    public string? SampleLabel { get; init; }

    [MaxLength(50)]
    public string? PlantPart { get; init; }

    [MaxLength(200)]
    public string? LabName { get; init; }

    [MaxLength(50)]
    public string? LabFileNo { get; init; }

    [MaxLength(50)]
    public string? AnalysisPackage { get; init; }

    public DateOnly? SampleDate { get; init; }

    public DateOnly? DateReceived { get; init; }

    public DateOnly? ResultDate { get; init; }

    [MaxLength(50)]
    public string? CropStage { get; init; }

    [Range(-90, 90)]
    public decimal? Latitude { get; init; }

    [Range(-180, 180)]
    public decimal? Longitude { get; init; }

    public string? ReportUrl { get; init; }

    public string? Notes { get; init; }

    /// <summary>Every analyte on the report (macro, calcium, micronutrients, pH...), one entry each. At least one.</summary>
    [Required, MinLength(1)]
    public required List<CreateTestResultRequest> Results { get; init; }
}

public class CreateTestResultRequest
{
    /// <summary>N, P, K, S, Ca, Mg, Na, Fe, Mn, Zn, Cu, Co, B, Mo, Cl, Se, pH_water, pH_CaCl2, EC, OrganicMatter, CEC, ...</summary>
    [Required, MaxLength(20)]
    public required string AnalyteCode { get; init; }

    // NUMERIC(12,4).
    [Required, Range(-99_999_999.9999, 99_999_999.9999)]
    public decimal? Value { get; init; }

    /// <summary>%, ppm, mg/kg, dS/m, pH.</summary>
    [Required, MaxLength(15)]
    public required string Unit { get; init; }

    [Range(-99_999_999.9999, 99_999_999.9999)]
    public decimal? RangeMin { get; init; }

    [Range(-99_999_999.9999, 99_999_999.9999)]
    public decimal? RangeMax { get; init; }
}
