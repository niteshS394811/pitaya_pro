namespace PitayaPro.Core.Identity;

/// <summary>
/// A single issued refresh token. Stored hashed (never the raw token) so a leaked
/// database dump doesn't hand out usable tokens. Rotated on every /auth/refresh call:
/// the old row is marked revoked and points at whatever replaced it.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public required string TokenHash { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive => RevokedAtUtc is null && DateTimeOffset.UtcNow < ExpiresAtUtc;
}
