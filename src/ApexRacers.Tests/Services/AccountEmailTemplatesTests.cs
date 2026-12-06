using ApexRacers.Api.Services.Email;
using Xunit;

namespace ApexRacers.Tests.Services;

public class AccountEmailTemplatesTests
{
    [Fact]
    public void PasswordReset_SetsRecipientSubjectAndEmbedsUrl()
    {
        var email = AccountEmailTemplates.PasswordReset("driver@example.com", "https://apexracers.gg/reset-password?token=abc%20123");

        Assert.Equal("driver@example.com", email.To);
        Assert.Equal("Reset your ApexRacers password", email.Subject);
        Assert.Contains("https://apexracers.gg/reset-password?token=abc%20123", email.HtmlBody);
        Assert.Contains("https://apexracers.gg/reset-password?token=abc%20123", email.TextBody);
        Assert.Contains("ignore", email.TextBody, System.StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EmailChangeVerification_SetsRecipientSubjectAndEmbedsUrl()
    {
        var email = AccountEmailTemplates.EmailChangeVerification("new@example.com", "https://apexracers.gg/verify-email?token=xyz");

        Assert.Equal("new@example.com", email.To);
        Assert.Equal("Confirm your new ApexRacers email", email.Subject);
        Assert.Contains("https://apexracers.gg/verify-email?token=xyz", email.HtmlBody);
        Assert.Contains("https://apexracers.gg/verify-email?token=xyz", email.TextBody);
    }

    [Fact]
    public void EmailChangeNotice_GoesToOldAddressAndNamesNewEmailPlusSecurityLink()
    {
        var email = AccountEmailTemplates.EmailChangeNotice(
            "old@example.com", "new@example.com", "https://apexracers.gg/forgot-password");

        Assert.Equal("old@example.com", email.To);
        Assert.Contains("new@example.com", email.HtmlBody);
        Assert.Contains("new@example.com", email.TextBody);
        Assert.Contains("https://apexracers.gg/forgot-password", email.HtmlBody);
        Assert.Contains("https://apexracers.gg/forgot-password", email.TextBody);
    }

    [Fact]
    public void AccountDeletionRequested_StatesTheDueTimeAndCarriesTheCancelLink()
    {
        const string cancelUrl = "https://apexracers.gg/cancel-deletion?request=r1&token=abc%2B1";
        var email = AccountEmailTemplates.AccountDeletionRequested(
            "leaving@example.com", new DateTimeOffset(2026, 12, 13, 9, 5, 0, TimeSpan.FromHours(2)), cancelUrl);

        Assert.Equal("leaving@example.com", email.To);
        Assert.Equal("Your ApexRacers account is scheduled for deletion", email.Subject);
        // The due time is stated in UTC, whatever offset it arrived in, so the reader isn't left to
        // guess which time zone the deadline is in.
        foreach (var body in new[] { email.HtmlBody, email.TextBody })
        {
            Assert.Contains("13 December 2026 at 07:05 UTC", body);
            Assert.Contains(cancelUrl, body);
            // The token is bound to the security stamp, so a reset voids it; the email says so.
            Assert.Contains("A password reset ends this link", body);
        }
        Assert.Contains("Keep my account", email.HtmlBody);
    }

    [Fact]
    public void AccountDeletionCancelled_SaysTheAccountStaysAndPointsAtSignIn()
    {
        var email = AccountEmailTemplates.AccountDeletionCancelled(
            "staying@example.com", "https://apexracers.gg/login");

        Assert.Equal("staying@example.com", email.To);
        Assert.Equal("Your ApexRacers account deletion was cancelled", email.Subject);
        foreach (var body in new[] { email.HtmlBody, email.TextBody })
        {
            Assert.Contains("https://apexracers.gg/login", body);
            Assert.Contains("stays exactly as it was", body);
            Assert.Contains("reset your password", body, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void EmailChangeNotice_HtmlEncodesTheRequestedAddress()
    {
        var email = AccountEmailTemplates.EmailChangeNotice(
            "old@example.com", "<script>x</script>@evil.com", "https://apexracers.gg/forgot-password");

        Assert.DoesNotContain("<script>", email.HtmlBody);
        Assert.Contains("&lt;script&gt;", email.HtmlBody);
    }
}
