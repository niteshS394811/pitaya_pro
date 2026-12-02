using PitayaPro.Core.Farms;

namespace PitayaPro.Core.Flowering;

/// <summary>One flowering cycle for one plant: bud -> flower -> pollination -> harvest.</summary>
public class FloweringEvent
{
    public long FloweringId { get; set; }

    public long PlantId { get; set; }

    public long? VarietyId { get; set; }

    public long? BlockId { get; set; }

    public DateOnly? BuddingDate { get; set; }

    public DateOnly? FloweringDate { get; set; }

    public DateOnly? PollinationDate { get; set; }

    public DateOnly? FruitPickingDate { get; set; }

    public PollinationMethod? PollinationMethod { get; set; }

    /// <summary>Pollen donor variety, when cross/hand pollinated.</summary>
    public long? PollenVarietyId { get; set; }

    public string? WeatherNotes { get; set; }

    public string? Notes { get; set; }

    /// <summary>Moon phase on the flowering/pollination day (kept for the recommendation model).</summary>
    public string? MoonPhase { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Plant Plant { get; set; } = null!;

    public Variety? Variety { get; set; }

    public FarmBlock? Block { get; set; }

    public Variety? PollenVariety { get; set; }

    public ICollection<FruitResult> FruitResults { get; set; } = new List<FruitResult>();
}