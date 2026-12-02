using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace PitayaPro.Api.Contracts.Geo;

/// <summary>
/// An outline drawn on the map, as a GeoJSON Polygon: <c>{"type":"Polygon","coordinates":[[[lng,lat],...]]}</c>.
/// One outer ring only (no holes). Positions are [longitude, latitude], the ring is closed (last = first),
/// and it has 4 to 2,000 positions.
/// </summary>
public sealed class GeoJsonPolygon : IValidatableObject
{
    public const int MaxPositions = 2000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Always "Polygon".</summary>
    [Required, AllowedValues("Polygon")]
    public required string Type { get; init; }

    /// <summary>One ring of [longitude, latitude] positions.</summary>
    [Required]
    public required double[][][] Coordinates { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Coordinates is not { Length: 1 } || Coordinates[0] is not { } ring)
        {
            yield return new ValidationResult("A boundary must have exactly one ring (holes aren't supported).", [nameof(Coordinates)]);
            yield break;
        }

        if (ring.Length is < 4 or > MaxPositions)
        {
            yield return new ValidationResult($"A boundary ring must have between 4 and {MaxPositions} positions.", [nameof(Coordinates)]);
            yield break;
        }

        foreach (var position in ring)
        {
            if (position is not { Length: 2 } || position[0] is < -180 or > 180 || position[1] is < -90 or > 90
                || !double.IsFinite(position[0]) || !double.IsFinite(position[1]))
            {
                yield return new ValidationResult(
                    "Each position must be [longitude, latitude] with longitude -180..180 and latitude -90..90.", [nameof(Coordinates)]);
                yield break;
            }
        }

        if (ring[0][0] != ring[^1][0] || ring[0][1] != ring[^1][1])
        {
            yield return new ValidationResult("A boundary ring must be closed (last position equal to the first).", [nameof(Coordinates)]);
        }
    }

    public string ToJson() => JsonSerializer.Serialize(new { type = "Polygon", coordinates = Coordinates }, Json);

    public static GeoJsonPolygon? FromJson(string? json) =>
        string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<GeoJsonPolygon>(json, Json);
}

/// <summary>Distance and bearing between two points, for rows drawn on the map.</summary>
public static class GeoMath
{
    private const double EarthRadiusM = 6_371_008.8;

    private static double Rad(double degrees) => degrees * Math.PI / 180;

    /// <summary>Great-circle (haversine) distance in metres.</summary>
    public static double DistanceM(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = Rad(lat2 - lat1);
        var dLng = Rad(lng2 - lng1);
        var a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(dLng / 2), 2);
        return 2 * EarthRadiusM * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    /// <summary>Initial bearing from point 1 to point 2, in degrees from north, 0 to under 360.</summary>
    public static double BearingDegrees(double lat1, double lng1, double lat2, double lng2)
    {
        var dLng = Rad(lng2 - lng1);
        var y = Math.Sin(dLng) * Math.Cos(Rad(lat2));
        var x = Math.Cos(Rad(lat1)) * Math.Sin(Rad(lat2)) - Math.Sin(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Cos(dLng);
        var bearing = (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360;
        return bearing >= 359.995 ? 0 : bearing;
    }
}
