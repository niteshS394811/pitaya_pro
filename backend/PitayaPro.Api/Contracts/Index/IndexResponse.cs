namespace PitayaPro.Api.Contracts.Index;

public record IndexResponse(Guid UserId, string Email, IReadOnlyList<string> Roles);
