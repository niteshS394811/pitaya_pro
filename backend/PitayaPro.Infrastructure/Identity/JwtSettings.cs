using System.ComponentModel.DataAnnotations;

namespace PitayaPro.Infrastructure.Identity;

/// <summary>
/// Bound from the "Jwt" configuration section (appsettings, user-secrets, or
/// Jwt__* environment variables). The signing key is required and deliberately has
/// no default - the app refuses to start without one configured.
/// </summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";

    [Required, MinLength(32, ErrorMessage = "Jwt:Key must be at least 32 characters.")]
    public required string Key { get; set; }

    public string Issuer { get; set; } = "PitayaPro";

    public string Audience { get; set; } = "PitayaPro.Client";

    public int AccessTokenExpiryMinutes { get; set; } = 15;

    public int RefreshTokenExpiryDays { get; set; } = 7;
}
