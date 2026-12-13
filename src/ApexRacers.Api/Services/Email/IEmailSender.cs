namespace ApexRacers.Api.Services.Email;

/// <summary>
/// Sends transactional account emails. <see cref="EmailDelivery.Select"/> picks the implementation:
/// <see cref="FileDropEmailSender"/> when <c>DEV_MAIL_DROP_PATH</c> is set (Development only: set
/// anywhere else, startup fails), otherwise <see cref="AcsEmailSender"/> when
/// <c>ACS_CONNECTION_STRING</c> is set, otherwise <see cref="LoggingEmailSender"/>, which logs a
/// fixed "message withheld" warning and sends nothing.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(OutboundEmail email, CancellationToken ct = default);
}
