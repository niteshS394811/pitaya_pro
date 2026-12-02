namespace PitayaPro.Core.Farms;

public class Farm
{
    public long FarmId { get; set; }

    /// <summary>FK to AspNetUsers.Id (text). The ERD's old "users" table is now ASP.NET Identity.</summary>
    public Guid UserId { get; set; }

    public string FarmName { get; set; } = string.Empty;

    public string? Address { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public string? Region { get; set; }

    public string? ClimateZone { get; set; }

    /// <summary>Outline drawn on the map: a GeoJSON Polygon ({"type":"Polygon","coordinates":[[[lng,lat],...]]}), stored as jsonb.</summary>
    public string? BoundaryGeoJson { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<FarmBlock> Blocks { get; set; } = new List<FarmBlock>();
}
