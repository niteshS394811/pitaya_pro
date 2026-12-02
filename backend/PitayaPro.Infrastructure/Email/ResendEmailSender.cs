using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace PitayaPro.Infrastructure.Email;

/// <summary>
/// Sends email via Resend's HTTPS API (https://resend.com/docs/api-reference/emails/send-email)
/// instead of SMTP. Picked when Resend:ApiKey is configured - see Program.cs for the priority
/// order against SmtpEmailSender and LoggingEmailSender.
/// </summary>
public class ResendEmailSender : IEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly ResendSettings _settings;
    private readonly ILogger<ResendEmailSender> _logger;

    public ResendEmailSender(HttpClient httpClient, IOptions<ResendSettings> options, ILogger<ResendEmailSender> logger)
    {
        _settings = options.Value;
        _logger = logger;

        httpClient.BaseAddress = new Uri("https://api.resend.com/");
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
        _httpClient = httpClient;
    }

    public async Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            from = $"{_settings.FromName} <{_settings.FromAddress}>",
            to = new[] { toEmail },
            subject,
            text = body
        };

        var response = await _httpClient.PostAsJsonAsync("emails", payload, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"Resend API returned {(int)response.StatusCode} {response.ReasonPhrase}: {responseBody}");
        }

        _logger.LogInformation("Email sent to {To} via Resend.", toEmail);
    }
}
