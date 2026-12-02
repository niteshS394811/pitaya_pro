using Microsoft.Extensions.Logging;

namespace PitayaPro.Infrastructure.Email;

// No SMTP set up yet, so "sending" an email just writes it to the logs. Swap this for a real sender later.
public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("EMAIL (not actually sent) to {To} | {Subject} | {Body}", toEmail, subject, body);
        return Task.CompletedTask;
    }
}
