namespace PitayaPro.Core.Farms;

public class Plant
{
    public long PlantId { get; set; }

    public long BlockId { get; set; }

    public long? VarietyId { get; set; }

    public DateOnly? PlantingDate { get; set; }

    /// <summary>Active, Removed, ...</summary>
    public string Status { get; set; } = "Active";

    public string? Notes { get; set; }

    /// <summary>Row the plant is in (optional, so plants created before rows existed stay valid).</summary>
    public long? RowId { get; set; }

    /// <summary>Post number along the row: 1, 2, 3...</summary>
    public int? PositionInRow { get; set; }

    /// <summary>Where the plant came from (the bracket tags in the client's maps, e.g. Lees, Karon).</summary>
    public string? Source { get; set; }

    public FarmBlock Block { get; set; } = null!;

    public Variety? Variety { get; set; }

    public BlockRow? Row { get; set; }
}
