namespace PitayaPro.Core.Identity;

/// <summary>
/// The 6-digit code emailed for "forgot password". Only a hash is stored, and there is at most
/// one row per user (asking again replaces it).
/// </summary>
public class PasswordResetCode
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public required string CodeHash { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public int FailedAttempts { get; set; }
}
