namespace PitayaPro.Core.Flowering;

public class FruitResult
{
    public long FruitResultId { get; set; }

    public long FloweringId { get; set; }

    public int? FruitSetCount { get; set; }

    public int? FruitAbortedCount { get; set; }

    public int? TotalHarvested { get; set; }

    public decimal? TotalWeightKg { get; set; }

    public decimal? AverageWeightG { get; set; }

    public string? FruitSize { get; set; }

    public string? FleshColour { get; set; }

    public string? SkinColour { get; set; }

    public decimal? Brix { get; set; }

    public string? TasteNotes { get; set; }

    public string? TextureNotes { get; set; }

    public string? ShelfLifeNotes { get; set; }

    public FloweringEvent FloweringEvent { get; set; } = null!;
}