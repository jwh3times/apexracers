namespace ApexRacers.Api.Services;

/// <summary>
/// A sign-in that authenticated an account in Pending Deletion. It issues no session; the response
/// is the typed <c>409</c> <c>{ code: "ACCOUNT_PENDING_DELETION", message, deletionDueAt }</c> contract
/// <c>ExceptionHandlingMiddleware</c> writes, which offers only cancellation. It is thrown only after
/// the password has been verified, so it tells nobody anything the account owner doesn't already
/// know: every refusal before that point is still the one generic <c>401</c>.
/// </summary>
public sealed class AccountPendingDeletionException(DateTimeOffset dueAt) : Exception(MessageFor(dueAt))
{
    public const string Code = "ACCOUNT_PENDING_DELETION";

    /// <summary>When the account is due to be deleted.</summary>
    public DateTimeOffset DueAt { get; } = dueAt;

    private static string MessageFor(DateTimeOffset dueAt) => string.Create(
        System.Globalization.CultureInfo.InvariantCulture,
        $"This account is scheduled for deletion on {dueAt.UtcDateTime:d MMMM yyyy} (UTC). " +
        $"You can't sign in while deletion is pending, but you can still cancel it.");
}
