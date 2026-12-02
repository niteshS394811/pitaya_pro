using System.ComponentModel.DataAnnotations;
using PitayaPro.Core.Farms;

namespace PitayaPro.Api.Contracts.Farms;

public record BlockRowResponse(
    long RowId,
    long BlockId,
    string RowLabel,
    int SortOrder,
    string SupportType,
    decimal? OrientationDegrees,
    decimal? LengthM,
    decimal? PostSpacingM,
    decimal? RowSpacingM,
    string? Notes,
    decimal? StartLatitude,
    decimal? StartLongitude,
    decimal? EndLatitude,
    decimal? EndLongitude);

public class UpsertBlockRowRequest : IValidatableObject
{
    /// <summary>Free text as the client writes it ("Row 1", "Front Fence Row 2"). Unique inside the block.</summary>
    [Required, MaxLength(100)]
    public required string RowLabel { get; init; }

    /// <summary>Display order. Missing is saved as 0.</summary>
    [Range(0, int.MaxValue)]
    public int? SortOrder { get; init; }

    /// <summary>SinglePost (default) or Trellis.</summary>
    [AllowedValues(null, RowSupportTypes.SinglePost, RowSupportTypes.Trellis)]
    public string? SupportType { get; init; }

    // Ranges match the block_rows check constraints and column precision, so bad input is a 400.
    [Range(0, 359.99)]
    public decimal? OrientationDegrees { get; init; }

    [Range(0, 999_999.99)]
    public decimal? LengthM { get; init; }

    [Range(0, 9_999.99)]
    public decimal? PostSpacingM { get; init; }

    [Range(0, 9_999.99)]
    public decimal? RowSpacingM { get; init; }

    public string? Notes { get; init; }

    /// <summary>Row line drawn on the map: send all four coordinates or none. When set and lengthM or
    /// orientationDegrees is left out, the API works it out from the line.</summary>
    [Range(-90, 90)]
    public decimal? StartLatitude { get; init; }

    [Range(-180, 180)]
    public decimal? StartLongitude { get; init; }

    [Range(-90, 90)]
    public decimal? EndLatitude { get; init; }

    [Range(-180, 180)]
    public decimal? EndLongitude { get; init; }

    public bool HasLine => StartLatitude.HasValue && StartLongitude.HasValue && EndLatitude.HasValue && EndLongitude.HasValue;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var anySet = StartLatitude.HasValue || StartLongitude.HasValue || EndLatitude.HasValue || EndLongitude.HasValue;
        if (anySet && !HasLine)
        {
            yield return new ValidationResult("A row line needs all four of startLatitude, startLongitude, endLatitude and endLongitude.",
                [nameof(StartLatitude)]);
        }
    }
}
