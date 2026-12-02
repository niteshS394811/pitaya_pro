namespace PitayaPro.Core.LabTests;

/// <summary>
/// One measured element or property of a test (N, P, K, ... pH). One row per analyte, so new elements or
/// labs need no schema change. "Not requested" elements simply have no row. Low/OK/High and the lab's
/// "% surplus" are calculated from Value and the range, not stored.
/// </summary>
public class TestResult
{
    public long ResultId { get; set; }

    public long TestId { get; set; }

    /// <summary>N, P, K, S, Ca, Mg, Na, Fe, Mn, Zn, Cu, Co, B, Mo, Cl, Se, pH_water, pH_CaCl2, EC, OrganicMatter, CEC.</summary>
    public string AnalyteCode { get; set; } = string.Empty;

    public decimal Value { get; set; }

    /// <summary>%, ppm, mg/kg, dS/m, pH.</summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>Lab desirable minimum; null when open-ended or "N.A.".</summary>
    public decimal? RangeMin { get; set; }

    /// <summary>Lab desirable maximum; null when open-ended or "N.A.".</summary>
    public decimal? RangeMax { get; set; }

    public TestRecord Test { get; set; } = null!;
}
