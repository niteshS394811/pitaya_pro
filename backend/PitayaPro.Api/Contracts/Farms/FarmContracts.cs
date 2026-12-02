using System.ComponentModel.DataAnnotations;
using PitayaPro.Api.Contracts.Geo;

namespace PitayaPro.Api.Contracts.Farms;

public record FarmResponse(
    long FarmId,
    string FarmName,
    string? Address,
    decimal? Latitude,
    decimal? Longitude,
    string? Region,
    string? ClimateZone,
    DateTime CreatedAt,
    GeoJsonPolygon? Boundary);

public class UpsertFarmRequest
{
    [Required, MaxLength(200)]
    public required string FarmName { get; init; }

    [MaxLength(500)]
    public string? Address { get; init; }

    [Range(-90, 90)]
    public decimal? Latitude { get; init; }

    [Range(-180, 180)]
    public decimal? Longitude { get; init; }

    [MaxLength(100)]
    public string? Region { get; init; }

    [MaxLength(100)]
    public string? ClimateZone { get; init; }

    /// <summary>Outline drawn on the map (GeoJSON Polygon). Null clears it.</summary>
    public GeoJsonPolygon? Boundary { get; init; }
}
