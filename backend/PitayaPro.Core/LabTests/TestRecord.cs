using PitayaPro.Core.Farms;

namespace PitayaPro.Core.LabTests;

/// <summary>Header of one lab report (soil or leaf). Fields follow the Eurofins APAL leaf report.</summary>
public class TestRecord
{
    public long TestId { get; set; }

    public long FarmId { get; set; }

    public long? BlockId { get; set; }

    /// <summary>Row sampled, for tests done row by row (e.g. the client's own pH checks for variance between rows).</summary>
    public long? RowId { get; set; }

    /// <summary>The report's "Sample ID" was a variety name (e.g. "Jungle Jim").</summary>
    public long? VarietyId { get; set; }

    /// <summary>Only when one specific plant was sampled.</summary>
    public long? PlantId { get; set; }

    /// <summary>SOIL or LEAF (see <see cref="TestTypes"/>).</summary>
    public string TestType { get; set; } = string.Empty;

    /// <summary>Lab "Sample ID" exactly as written on the report.</summary>
    public string? SampleLabel { get; set; }

    /// <summary>Leaves, etc. (leaf tests).</summary>
    public string? PlantPart { get; set; }

    public string? LabName { get; set; }

    public string? LabFileNo { get; set; }

    /// <summary>e.g. "Full (PT-1)".</summary>
    public string? AnalysisPackage { get; set; }

    public DateOnly? SampleDate { get; set; }

    public DateOnly? DateReceived { get; set; }

    /// <summary>Date the report was issued.</summary>
    public DateOnly? ResultDate { get; set; }

    /// <summary>Vegetative, Flowering, Fruiting.</summary>
    public string? CropStage { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    /// <summary>Link to the stored PDF (Azure Blob Storage).</summary>
    public string? ReportUrl { get; set; }

    public string? Notes { get; set; }

    public Farm Farm { get; set; } = null!;

    public FarmBlock? Block { get; set; }

    public BlockRow? Row { get; set; }

    public Variety? Variety { get; set; }

    public Plant? Plant { get; set; }

    public ICollection<TestResult> Results { get; set; } = new List<TestResult>();
}


/// <summary>Allowed values of <see cref="TestRecord.TestType"/> (matches ck_test_records_type).</summary>
public static class TestTypes
{
    public const string Soil = "SOIL";
    public const string Leaf = "LEAF";

    public static readonly string[] All = [Soil, Leaf];
}
