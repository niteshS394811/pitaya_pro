using System.ComponentModel.DataAnnotations;
using PitayaPro.Api.Contracts.Geo;

namespace PitayaPro.Api.Contracts.Farms;

public record FarmBlockResponse(
    long BlockId,
    long FarmId,
    string BlockName,
    decimal? Area,
    decimal? Latitude,
    decimal? Longitude,
    string? GrowingSystem,
    string? TrellisSystem,
    string? IrrigationSystem,
    string? SoilType,
    string? MulchingType,
    string? Notes,
    GeoJsonPolygon? Boundary);

public class UpsertFarmBlockRequest
{
    [Required, MaxLength(100)]
    public required string BlockName { get; init; }

    // Matches farm_blocks.area's DB precision (NUMERIC(10,2)) - the largest
    // value that column can actually store, so an out-of-range value is a
    // clean 400 here instead of a database overflow error.
    [Range(0, 99_999_999.99)]
    public decimal? Area { get; init; }

    [Range(-90, 90)]
    public decimal? Latitude { get; init; }

    [Range(-180, 180)]
    public decimal? Longitude { get; init; }

    [MaxLength(100)]
    public string? GrowingSystem { get; init; }

    [MaxLength(100)]
    public string? TrellisSystem { get; init; }

    [MaxLength(100)]
    public string? IrrigationSystem { get; init; }

    [MaxLength(100)]
    public string? SoilType { get; init; }

    [MaxLength(100)]
    public string? MulchingType { get; init; }

    public string? Notes { get; init; }

    /// <summary>Outline drawn on the map (GeoJSON Polygon). Null clears it.</summary>
    public GeoJsonPolygon? Boundary { get; init; }
}
