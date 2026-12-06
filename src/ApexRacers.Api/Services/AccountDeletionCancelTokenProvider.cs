using ApexRacers.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ApexRacers.Api.Services;

/// <summary>
/// Makes and checks the token in an account-deletion cancel link (#633). It is a Data Protection
/// token, as the confirmation and reset links are, so it is protected by the same persisted key
/// ring and outlives the process that sent it. It has its own provider because those links last a
/// day and this one has to last the whole grace period.
/// </summary>
/// <remarks>
/// <para>The token binds the User (and their security stamp) and a purpose naming one deletion
/// request (<see cref="Purpose"/>), so it cancels only the request it was sent for and only for
/// that request's User. A password reset changes the security stamp and so invalidates the link;
/// the owner can still cancel by signing in with the new password.</para>
/// <para>The lifespan here is only a backstop. <see cref="AccountDeletionService.CancelByLinkAsync"/>
/// refuses the link from the request's due-at on, against the service's own clock; the extra day
/// keeps that refusal reporting <see cref="AccountDeletionLinkOutcome.Expired"/> rather than
/// <see cref="AccountDeletionLinkOutcome.Invalid"/>.</para>
/// </remarks>
public sealed class AccountDeletionCancelTokenProvider(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<AccountDeletionCancelTokenProviderOptions> options,
    ILogger<DataProtectorTokenProvider<ApplicationUser>> logger)
    : DataProtectorTokenProvider<ApplicationUser>(dataProtectionProvider, options, logger)
{
    /// <summary>The name the provider is registered under.</summary>
    public const string ProviderName = "AccountDeletionCancel";

    /// <summary>The token purpose for one deletion request.</summary>
    public static string Purpose(Guid requestId) => $"CancelAccountDeletion:{requestId:D}";
}

/// <summary>Options for <see cref="AccountDeletionCancelTokenProvider"/>: its own protector name
/// and a lifespan one day longer than the grace period.</summary>
public sealed class AccountDeletionCancelTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public AccountDeletionCancelTokenProviderOptions()
    {
        Name = AccountDeletionCancelTokenProvider.ProviderName;
        TokenLifespan = AccountDeletionService.GracePeriod + TimeSpan.FromDays(1);
    }
}

public static class AccountDeletionCancelTokenRegistration
{
    /// <summary>Registers <see cref="AccountDeletionCancelTokenProvider"/>. Needs Data Protection.</summary>
    public static IdentityBuilder AddAccountDeletionCancelTokens(this IdentityBuilder builder) =>
        builder.AddTokenProvider<AccountDeletionCancelTokenProvider>(AccountDeletionCancelTokenProvider.ProviderName);
}
