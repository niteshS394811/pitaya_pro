using PitayaPro.Core.Farms;

namespace PitayaPro.Core.Inputs;

public class PruningRecord
{
    public long PruningId { get; set; }

    public long? PlantId { get; set; }

    public long? BlockId { get; set; }

    public DateOnly PruningDate { get; set; }

    public string? PruningType { get; set; }

    public decimal? AmountRemovedKg { get; set; }

    /// <summary>Removed, Composted, Mulched.</summary>
    public string? WasteMethod { get; set; }

    public string? Reason { get; set; }

    public string? RegrowthObservation { get; set; }

    public string? FloweringResponse { get; set; }

    public string? Notes { get; set; }

    public Plant? Plant { get; set; }

    public FarmBlock? Block { get; set; }
}
