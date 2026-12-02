using System.ComponentModel.DataAnnotations;

namespace PitayaPro.Api.Contracts.Farms;

public record PlantResponse(
    long PlantId,
    long BlockId,
    long? VarietyId,
    DateOnly? PlantingDate,
    string Status,
    string? Notes,
    long? RowId,
    int? PositionInRow,
    string? Source
);

public record UpsertPlantRequest(
    long? VarietyId,
    DateOnly? PlantingDate,
    // Lengths match the plants table (status VARCHAR(50), source VARCHAR(100)) and the
    // position matches ck_plants_position, so bad input is a 400 instead of a database error.
    [MaxLength(50)] string? Status,
    string? Notes,
    long? RowId,
    [Range(1, int.MaxValue)] int? PositionInRow,
    [MaxLength(100)] string? Source
);