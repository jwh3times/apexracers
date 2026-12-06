namespace ApexRacers.Core.Models;

/// <summary>Who started an account deletion.</summary>
public enum AccountDeletionSource
{
    /// <summary>The User, from Settings.</summary>
    SelfService = 0,

    /// <summary>An Admin, for a User who asked by email from the account's address.</summary>
    Admin = 1,
}

/// <summary>
/// One request to delete a User's account. While a request is neither cancelled nor started the
/// account is in <b>Pending Deletion</b> (CONTEXT.md): sign-in offers only cancellation, refresh is
/// refused, and nothing is processed. When <see cref="DueAt"/> passes, the cleanup pass claims the
/// request by setting <see cref="StartedAt"/> and removes the account; the request leaves with the
/// User row it belongs to. A claimed request can no longer be cancelled, but still refuses every
/// session until its removal completes.
/// </summary>
public class AccountDeletionRequest
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset RequestedAt { get; set; }

    /// <summary><see cref="RequestedAt"/> plus the 7-day grace period.</summary>
    public DateTimeOffset DueAt { get; set; }

    public AccountDeletionSource Source { get; set; }

    /// <summary>The Admin who started an Admin request; null for self-service. Not a foreign key,
    /// so the record outlives that Admin's own account.</summary>
    public Guid? RequestedByAdminId { get; set; }

    /// <summary>The Admin's recorded reason; null for self-service.</summary>
    public string? Reason { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    /// <summary>Set when the cleanup pass claims a due request. A claimed request can no longer be
    /// cancelled.</summary>
    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>When the most recent attempt to move this due request on was refused; null while
    /// nothing has gone wrong. A stuck request stays pending and is retried on every pass.</summary>
    public DateTimeOffset? StuckAt { get; set; }

    /// <summary>Why the most recent attempt was refused. A bounded, non-sensitive description.</summary>
    public string? StuckCause { get; set; }
}
