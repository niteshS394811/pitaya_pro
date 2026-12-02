namespace PitayaPro.Core.Farms;

/// <summary>Dropdown values from the professor's dragon_fruit_tracker.xlsx (Stage column).</summary>
public enum ObservationStage
{
    Bud,
    Flower,
    Fruit,
    Harvested,
    None
}

/// <summary>Dropdown values from the professor's dragon_fruit_tracker.xlsx (Growth column).</summary>
public enum GrowthLevel
{
    Min,
    Normal,
    Excessive
}

/// <summary>
/// One row of the professor's tracker Log: on a date, at a location (block), for a variety, the current
/// stage/growth and bud/flower/fruit counts. The tracker records counts per variety per location, not per
/// individual plant, so PlantId is optional and VarietyId is optional (the handwritten calendar records daily
/// flower totals with no variety).
/// </summary>
public class PlantObservation
{
    public long ObservationId { get; set; }

    /// <summary>The tracker's "Location" (Home / Work) = one of the user's blocks.</summary>
    public long BlockId { get; set; }

    public long? VarietyId { get; set; }

    public long? PlantId { get; set; }

    public DateOnly ObservationDate { get; set; }

    public ObservationStage? Stage { get; set; }

    public GrowthLevel? Growth { get; set; }

    public int? BudCount { get; set; }

    public int? FlowerCount { get; set; }

    public int? FruitCount { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public FarmBlock Block { get; set; } = null!;

    public Variety? Variety { get; set; }

    public Plant? Plant { get; set; }
}
