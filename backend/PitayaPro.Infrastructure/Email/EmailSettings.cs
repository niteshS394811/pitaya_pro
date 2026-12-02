using System.ComponentModel.DataAnnotations;

namespace PitayaPro.Infrastructure.Email;

/// <summary>
/// Bound from the "Email" config section. Leave Host empty and the app just logs emails
/// instead of sending them. Password should come from user-secrets or the Email__Password
/// env var, never from a committed file.
/// </summary>
public class EmailSettings
{
    public const string SectionName = "Email";

    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    // "StartTls" (port 587), "Ssl" (port 465) or "None" (local test servers only).
    public string Security { get; set; } = "StartTls";

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    [EmailAddress]
    public string FromAddress { get; set; } = string.Empty;

    public string FromName { get; set; } = "Pitaya Pro";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}
