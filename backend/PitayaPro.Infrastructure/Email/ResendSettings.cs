using System.ComponentModel.DataAnnotations;

namespace PitayaPro.Infrastructure.Email;

/// <summary>
/// Bound from the "Resend" config section. Sends email over HTTPS via the Resend API
/// instead of raw SMTP - useful on hosts (like Render's free tier) that block outbound
/// SMTP ports but allow normal HTTPS calls.
/// </summary>
public class ResendSettings
{
    public const string SectionName = "Resend";

    public string ApiKey { get; set; } = string.Empty;

    [EmailAddress]
    public string FromAddress { get; set; } = "onboarding@resend.dev";

    public string FromName { get; set; } = "Pitaya Pro";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
