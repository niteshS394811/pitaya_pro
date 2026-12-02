namespace PitayaPro.Core.Farms;

public class FarmBlock
{
    public long BlockId { get; set; }

    public long FarmId { get; set; }

    public string BlockName { get; set; } = string.Empty;

    public decimal? Area { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    /// <summary>Open field, greenhouse, shade structure.</summary>
    public string? GrowingSystem { get; set; }

    /// <summary>Concrete posts, timber posts, tyre, T-bar, potted, other.</summary>
    public string? TrellisSystem { get; set; }

    /// <summary>Drip, spray, flood, manual, automated.</summary>
    public string? IrrigationSystem { get; set; }

    /// <summary>Sandy, loam, clay, improved.</summary>
    public string? SoilType { get; set; }

    /// <summary>Organic, plastic, none.</summary>
    public string? MulchingType { get; set; }

    public string? Notes { get; set; }

    /// <summary>Overall bearing of the block in degrees, 0 = north (0 to under 360). Optional.</summary>
    public decimal? OrientationDegrees { get; set; }

    /// <summary>Outline drawn on the map: a GeoJSON Polygon ({"type":"Polygon","coordinates":[[[lng,lat],...]]}), stored as jsonb.</summary>
    public string? BoundaryGeoJson { get; set; }

    public Farm Farm { get; set; } = null!;
}
