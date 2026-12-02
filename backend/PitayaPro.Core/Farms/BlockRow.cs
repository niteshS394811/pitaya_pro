namespace PitayaPro.Core.Farms;

/// <summary>
/// A planting row inside a block ("Row 1", "Front Fence Row 2", "Back Row 1").
/// Row names repeat across blocks, so a row only makes sense inside its block.
/// Drill-down: Farm -> Block -> Row -> Plant (position in row).
/// </summary>
public class BlockRow
{
    public long RowId { get; set; }

    public long BlockId { get; set; }

    /// <summary>Free text exactly as the client writes it.</summary>
    public string RowLabel { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    /// <summary>Row bearing in degrees, 0 = north (0 to under 360). Sun exposure is derived from this.</summary>
    public decimal? OrientationDegrees { get; set; }

    public decimal? LengthM { get; set; }

    public decimal? PostSpacingM { get; set; }

    public decimal? RowSpacingM { get; set; }

    public string? Notes { get; set; }

    /// <summary>
    /// What holds the plants up along this row: <see cref="RowSupportTypes.SinglePost"/> (one plant group per
    /// numbered post, the client's usual setup) or <see cref="RowSupportTypes.Trellis"/> (short trellis runs the
    /// client plans to add).
    /// </summary>
    public string SupportType { get; set; } = RowSupportTypes.SinglePost;

    /// <summary>Row line drawn on the map: start (post 1 end) and end points. All four set, or none.</summary>
    public decimal? StartLatitude { get; set; }

    public decimal? StartLongitude { get; set; }

    public decimal? EndLatitude { get; set; }

    public decimal? EndLongitude { get; set; }

    public FarmBlock Block { get; set; } = null!;
}


/// <summary>Allowed values of <see cref="BlockRow.SupportType"/> (matches ck_block_rows_support_type).</summary>
public static class RowSupportTypes
{
    public const string SinglePost = "SinglePost";
    public const string Trellis = "Trellis";

    public static readonly string[] All = [SinglePost, Trellis];
}
