namespace PitayaPro.Core.Farms;

/// <summary>Shared reference data: a dragon-fruit variety. Not owned by any one farm.</summary>
public class Variety
{
    public long VarietyId { get; set; }

    public string VarietyName { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>If this is a spelling variant (e.g. "Trish"), the id of the main variety ("Tricia").</summary>
    public long? CanonicalVarietyId { get; set; }

    /// <summary>True for entries the client could not identify ("Noid", "Not S8", "?").</summary>
    public bool IsUnidentified { get; set; }
}
