using System.ComponentModel.DataAnnotations;

namespace PitayaPro.Infrastructure.Identity;

/// <summary>Bound from the "PasswordReset" config section.</summary>
public class PasswordResetSettings
{
    public const string SectionName = "PasswordReset";

    [Range(1, 120)]
    public int CodeLifetimeMinutes { get; set; } = 10;

    // After this many wrong guesses the code is thrown away. With only 6 digits, this limit is what stops guessing.
    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 5;

    // Asking for a new code again within this time is ignored, so the endpoint can't be used to spam an inbox.
    [Range(0, 3600)]
    public int ResendCooldownSeconds { get; set; } = 60;
}
