using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace ApexRacers.Api.Services.Email;

/// <summary>
/// Fallback <see cref="EmailDelivery.Select"/> picks when neither the Development file drop nor ACS
/// is configured. Logs a fixed "message withheld" warning only — never the recipient, subject,
/// link or token.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(OutboundEmail email, CancellationToken ct = default)
    {
        logger.LogWarning(
            "Email delivery not configured (ACS_CONNECTION_STRING missing). Message withheld.");
        return Task.CompletedTask;
    }
}
