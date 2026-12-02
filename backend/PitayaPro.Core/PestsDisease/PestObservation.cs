using PitayaPro.Core.Farms;

namespace PitayaPro.Core.PestsDisease;

/// <summary>
/// One sighting of a pest or disease: what was seen, how bad it is, where (block, and optionally the row or the
/// plant on a numbered post) and the treatment used. Levels come from the client (Yana): Present, Concern,
/// Infestation.
/// </summary>
public class PestObservation
{
    public long PestObservationId { get; set; }

    public long BlockId { get; set; }

    public long? RowId { get; set; }

    public long? PlantId { get; set; }

    public DateOnly ObservationDate { get; set; }

    /// <summary>
    /// Free text so new pests or diseases need no schema change. The client's known ones are in
    /// <see cref="KnownPests.All"/> (stink bug, mango flower beetle, sugar cane grub, birds and bats, cochineal).
    /// </summary>
    public string PestName { get; set; } = string.Empty;

    /// <summary>One of <see cref="PestSeverities.All"/>.</summary>
    public string Severity { get; set; } = PestSeverities.Present;

    /// <summary>Treatment used (product, method, dose), if any.</summary>
    public string? Treatment { get; set; }

    public DateOnly? TreatmentDate { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public FarmBlock Block { get; set; } = null!;

    public BlockRow? Row { get; set; }

    public Plant? Plant { get; set; }
}

/// <summary>Allowed values of <see cref="PestObservation.Severity"/> (matches ck_pest_observations_severity).</summary>
public static class PestSeverities
{
    public const string Present = "Present";
    public const string Concern = "Concern";
    public const string Infestation = "Infestation";

    public static readonly string[] All = [Present, Concern, Infestation];
}

/// <summary>
/// The pests the client deals with (from her blog posts). Suggestions for the app's picker, not a closed list:
/// <see cref="PestObservation.PestName"/> accepts any text.
/// </summary>
public static class KnownPests
{
    public static readonly string[] All =
    [
        "Stink bug",
        "Mango flower beetle",
        "Sugar cane grub",
        "Birds and bats",
        "Cochineal"
    ];
}
