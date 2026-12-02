using System.ComponentModel.DataAnnotations;
using PitayaPro.Core.Farms;

namespace PitayaPro.Api.Contracts.Farms;

public record PlantObservationResponse(
    long ObservationId,
    long BlockId,
    long? VarietyId,
    long? PlantId,
    DateOnly ObservationDate,
    ObservationStage? Stage,
    GrowthLevel? Growth,
    int? BudCount,
    int? FlowerCount,
    int? FruitCount,
    string? Notes,
    DateTime CreatedAt
);

public record CreatePlantObservationRequest(
    long? VarietyId,
    long? PlantId,
    // Nullable so that a missing date is rejected instead of being saved as 0001-01-01.
    [Required] DateOnly? ObservationDate,
    // The ranges match the check constraints on plant_observations, so bad input is a 400.
    [EnumDataType(typeof(ObservationStage))] ObservationStage? Stage,
    [EnumDataType(typeof(GrowthLevel))] GrowthLevel? Growth,
    [Range(0, int.MaxValue)] int? BudCount,
    [Range(0, int.MaxValue)] int? FlowerCount,
    [Range(0, int.MaxValue)] int? FruitCount,
    string? Notes
);