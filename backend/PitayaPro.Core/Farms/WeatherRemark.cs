using PitayaPro.Core.Identity;

namespace PitayaPro.Core.Farms;

/// <summary>
/// The client's own weather remarks. Kept apart from <see cref="WeatherRecord"/> so weather-API refreshes
/// never overwrite them; several can exist per day and a remark can apply to a single block.
/// </summary>
public class WeatherRemark
{
    public long RemarkId { get; set; }

    public long FarmId { get; set; }

    /// <summary>Block the remark applies to; null = the whole farm.</summary>
    public long? BlockId { get; set; }

    /// <summary>The day the remark is about.</summary>
    public DateOnly RemarkDate { get; set; }

    public long? WeatherRecordId { get; set; }

    /// <summary>Rain, Storm, Cyclone, Heat stress, Dry/stressed, Frost, Hail, Strong wind, Flood, Other.</summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>Light, Moderate or Severe (optional).</summary>
    public string? Severity { get; set; }

    public string Remark { get; set; } = string.Empty;

    public Guid CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Soft delete (needed so deletions can reach offline devices).</summary>
    public DateTime? DeletedAt { get; set; }

    public Farm Farm { get; set; } = null!;

    public FarmBlock? Block { get; set; }

    public WeatherRecord? WeatherRecord { get; set; }

    public AppUser Author { get; set; } = null!;
}
