using System.ComponentModel.DataAnnotations;
using PitayaPro.Core.PestsDisease;

namespace PitayaPro.Api.Contracts.PestsDisease;

public record PestObservationResponse(
    long PestObservationId,
    long BlockId,
    long? RowId,
    long? PlantId,
    DateOnly ObservationDate,
    string PestName,
    string Severity,
    string? Treatment,
    DateOnly? TreatmentDate,
    string? Notes,
    DateTime CreatedAt);

public class UpsertPestObservationRequest
{
    /// <summary>Nullable so a missing date is a 400 instead of being saved as 0001-01-01.</summary>
    [Required]
    public DateOnly? ObservationDate { get; init; }

    /// <summary>Any text; the client's usual ones are Stink bug, Mango flower beetle, Sugar cane grub, Birds and bats, Cochineal.</summary>
    [Required, MaxLength(100)]
    public required string PestName { get; init; }

    /// <summary>Present, Concern or Infestation.</summary>
    [Required, AllowedValues(PestSeverities.Present, PestSeverities.Concern, PestSeverities.Infestation)]
    public required string Severity { get; init; }

    /// <summary>Must be a row in this block.</summary>
    public long? RowId { get; init; }

    /// <summary>Must be a plant in this block. If the plant is in a row, rowId can be left out.</summary>
    public long? PlantId { get; init; }

    public string? Treatment { get; init; }

    public DateOnly? TreatmentDate { get; init; }

    public string? Notes { get; init; }
}
