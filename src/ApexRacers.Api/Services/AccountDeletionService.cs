using System.Data.Common;
using ApexRacers.Api.Services.Email;
using ApexRacers.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ApexRacers.Api.Services;

/// <summary>What following an emailed cancel link did (#633).</summary>
public enum AccountDeletionLinkOutcome
{
    /// <summary>The request was pending, and is now cancelled.</summary>
    Cancelled,
    /// <summary>The request had already been cancelled, by this link or by signing in.</summary>
    AlreadyCancelled,
    /// <summary>The cleanup pass has claimed the request, so the account is being deleted.</summary>
    AlreadyStarted,
    /// <summary>The request's due-at has passed, so the grace period is over.</summary>
    Expired,
    /// <summary>The link names no request, or its token isn't that request's. Also what a link
    /// gets once the account has been removed, since the request goes with it.</summary>
    Invalid,
}

/// <summary>
/// Owns the account-deletion lifecycle (#593, ADR 0010): a request puts the account into
/// <b>Pending Deletion</b> for <see cref="GracePeriod"/>, the owner can cancel it, and the cleanup
/// pass removes the account once the request is due.
/// </summary>
/// <remarks>
/// <para>Pending Deletion means a request exists that is neither cancelled nor started, so its owner
/// can still cancel it. Sessions are refused for any open (uncancelled) request, claimed or not:
/// a claimed one is being removed, or is waiting for the next pass to retry an interrupted removal,
/// and cancelling it reports <see cref="AlreadyStarted"/>. <see cref="AuthService"/> reads both
/// through <see cref="PendingDueAtAsync"/> to refuse sessions;
/// every refresh token is revoked and every known device forgotten when the request is made.</para>
/// <para>Only a User who holds no Driver grant can be deleted here. Such a User has nothing
/// journal-protected to close first, so the due request is moved on by
/// <see cref="EvidenceCopyLifecycle.RemoveUserAsync"/> directly. A User with grants needs the
/// <c>DeleteUser</c> lifecycle operation first, which this module does not start yet (#634), so
/// self-service refuses them rather than leaving them pending with nothing to move them on.</para>
/// <para>A due request is claimed (<see cref="Core.Models.AccountDeletionRequest.StartedAt"/>)
/// with a conditional update before removal, and cancelling requires an unclaimed request, so a
/// cancel and the cleanup pass cannot both win. A removal PostgreSQL refuses rolls back, releases
/// the claim and marks the request stuck; it is retried on the next pass.</para>
/// <para>A request emails its owner a link that cancels it until it is due (#633), made by
/// <see cref="AccountDeletionCancelTokenProvider"/>. Whichever way a request is cancelled, the
/// owner gets one email saying so: it is sent only by the conditional update that actually
/// cancelled the request. Both go through the outbound queue, so a mail outage can't fail or
/// undo the request or the cancellation.</para>
/// </remarks>
public class AccountDeletionService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    RefreshTokenStore refreshTokens,
    KnownDeviceStore knownDevices,
    IOutboundEmailQueue emailQueue,
    IConfiguration config,
    TimeProvider timeProvider)
{
    /// <summary>How long a request stays cancellable before the account is removed.</summary>
    public static readonly TimeSpan GracePeriod = TimeSpan.FromDays(7);

    // Serializes requests, so two Admins asking at once cannot both pass the last-Admin check.
    private const long RequestLock = 632;

    public const string PasswordRefused = "Current password is incorrect.";
    public const string EmailMismatch = "The email address you typed doesn't match this account's email address.";
    public const string LastAdmin = "This is the only Admin account, so it can't be deleted. Make another account an Admin first.";
    public const string HoldsDriverGrant =
        "This account is linked to a Driver, and deleting a linked account isn't available from Settings yet. " +
        "Ask for deletion by email, as the Privacy Policy describes.";
    public const string AlreadyStarted = "Deletion of this account is already under way and can no longer be cancelled.";

    private DateTimeOffset Now => timeProvider.GetUtcNow();

    private string BaseUrl => config["APP_BASE_URL"]?.TrimEnd('/') ?? "https://apexracers.gg";

    /// <summary>
    /// The User's own request: re-authenticates with <paramref name="currentPassword"/>, checks the
    /// typed <paramref name="confirmEmail"/> against the account's address, refuses the last Admin
    /// and a User holding a Driver grant, then puts the account into Pending Deletion and signs out
    /// every session. Repeating a request for an account already pending changes nothing and
    /// returns its existing due date. A new request emails the owner a link that cancels it; a
    /// repeated one sends nothing.
    /// </summary>
    /// <returns>When the account will be deleted.</returns>
    public async Task<DateTimeOffset> RequestAsync(
        Guid userId, string? currentPassword, string? confirmEmail, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new UnauthorizedAccessException();

        if (string.IsNullOrEmpty(currentPassword) || !await userManager.CheckPasswordAsync(user, currentPassword))
            throw new InvalidOperationException(PasswordRefused);

        if (string.IsNullOrWhiteSpace(confirmEmail)
            || userManager.NormalizeEmail(confirmEmail.Trim()) != userManager.NormalizeEmail(user.Email))
            throw new InvalidOperationException(EmailMismatch);

        DateTimeOffset dueAt;
        var requestId = Guid.NewGuid();
        string cancelToken;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            if (db.Database.IsNpgsql())
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({RequestLock})", ct);

            var existing = await OpenRequests(userId).Select(r => (DateTimeOffset?)r.DueAt).SingleOrDefaultAsync(ct);
            if (existing is { } pendingDueAt)
                return pendingDueAt;

            if (await IsLastAdminAsync(userId, ct))
                throw new InvalidOperationException(LastAdmin);
            if (await db.DriverAuthorizationGrants.AnyAsync(g => g.UserId == userId, ct))
                throw new InvalidOperationException(HoldsDriverGrant);

            // Made before anything is recorded, so a key-ring failure leaves no request behind
            // whose owner never got a link.
            cancelToken = await userManager.GenerateUserTokenAsync(
                user, AccountDeletionCancelTokenProvider.ProviderName, AccountDeletionCancelTokenProvider.Purpose(requestId));

            var now = Now;
            dueAt = now + GracePeriod;
            db.AccountDeletionRequests.Add(new()
            {
                Id = requestId,
                UserId = userId,
                RequestedAt = now,
                DueAt = dueAt,
                Source = Core.Models.AccountDeletionSource.SelfService,
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }

        // Queued as soon as the request is recorded: a repeated request sends nothing, so a failure
        // below must not come first and leave the owner without a link. Like every account link,
        // the token leaves the server only inside the email.
        var cancelUrl = $"{BaseUrl}/cancel-deletion?request={requestId:D}&token={Uri.EscapeDataString(cancelToken)}";
        emailQueue.Enqueue(AccountEmailTemplates.AccountDeletionRequested(user.Email!, dueAt, cancelUrl));

        // As a password change does. Refresh is refused for a pending account anyway, so a failure
        // here cannot leave a working session behind; the access token keeps its 15-minute expiry.
        await refreshTokens.RevokeAllActiveAsync(userId, ct);
        await knownDevices.ForgetAllAsync(userId, ct);
        return dueAt;
    }

    /// <summary>When the User's account is due to be deleted, or null when it isn't in Pending
    /// Deletion. A request the cleanup pass has already claimed still counts: the account is no
    /// more usable while it is being removed.</summary>
    public Task<DateTimeOffset?> PendingDueAtAsync(Guid userId, CancellationToken ct = default) =>
        OpenRequests(userId).Select(r => (DateTimeOffset?)r.DueAt).SingleOrDefaultAsync(ct);

    /// <summary>
    /// Cancels the User's pending request, so the account works normally again, and emails the
    /// owner that it was cancelled. Does nothing when no request is pending. Refused once the
    /// cleanup pass has claimed the request.
    /// </summary>
    public async Task CancelAsync(Guid userId, CancellationToken ct = default)
    {
        var now = Now;
        var cancelled = await OpenRequests(userId).Where(r => r.StartedAt == null)
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.CancelledAt, now), ct);
        if (cancelled > 0)
            await NotifyCancelledAsync(userId, ct);
        else if (await OpenRequests(userId).AnyAsync(ct))
            throw new InvalidOperationException(AlreadyStarted);
    }

    /// <summary>
    /// Follows an emailed cancel link: cancels request <paramref name="requestId"/> when
    /// <paramref name="token"/> is that request's token and the request is still pending and not
    /// yet due, then emails the owner that it was cancelled. Says nothing about a request until its
    /// token has checked out, so a guessed or altered link learns only
    /// <see cref="AccountDeletionLinkOutcome.Invalid"/>.
    /// </summary>
    public async Task<AccountDeletionLinkOutcome> CancelByLinkAsync(
        Guid requestId, string? token, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(token))
            return AccountDeletionLinkOutcome.Invalid;

        var owner = await db.AccountDeletionRequests.AsNoTracking()
            .Where(r => r.Id == requestId).Select(r => (Guid?)r.UserId).SingleOrDefaultAsync(ct);
        var user = owner is { } userId ? await userManager.FindByIdAsync(userId.ToString()) : null;
        if (user is null || !await userManager.VerifyUserTokenAsync(
                user, AccountDeletionCancelTokenProvider.ProviderName, AccountDeletionCancelTokenProvider.Purpose(requestId), token))
            return AccountDeletionLinkOutcome.Invalid;

        var now = Now;
        var cancelled = await db.AccountDeletionRequests
            .Where(r => r.Id == requestId && r.CancelledAt == null && r.StartedAt == null && r.DueAt > now)
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.CancelledAt, now), ct);
        if (cancelled > 0)
        {
            await NotifyCancelledAsync(user.Id, ct);
            return AccountDeletionLinkOutcome.Cancelled;
        }

        var state = await db.AccountDeletionRequests.AsNoTracking().Where(r => r.Id == requestId)
            .Select(r => new { r.CancelledAt, r.StartedAt }).SingleOrDefaultAsync(ct);
        return state switch
        {
            // Removed since the token was checked: the deletion was carried out.
            null => AccountDeletionLinkOutcome.AlreadyStarted,
            { CancelledAt: not null } => AccountDeletionLinkOutcome.AlreadyCancelled,
            { StartedAt: not null } => AccountDeletionLinkOutcome.AlreadyStarted,
            _ => AccountDeletionLinkOutcome.Expired,
        };
    }

    private async Task NotifyCancelledAsync(Guid userId, CancellationToken ct)
    {
        var email = await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.Email).SingleOrDefaultAsync(ct);
        if (!string.IsNullOrEmpty(email))
            emailQueue.Enqueue(AccountEmailTemplates.AccountDeletionCancelled(email, $"{BaseUrl}/login"));
    }

    /// <summary>
    /// Moves every due, uncancelled request for a User with no Driver grant on: claims it, then
    /// removes the account through <paramref name="lifecycle"/>. A refused removal leaves the
    /// request pending and marked stuck, to be retried on the next pass; one User's refusal never
    /// holds up another's removal.
    /// </summary>
    /// <returns>How many accounts were removed.</returns>
    public async Task<int> RemoveDueAsync(EvidenceCopyLifecycle lifecycle, CancellationToken ct = default)
    {
        var now = Now;
        // A request already claimed but whose User is still here was interrupted, so it is retried.
        var due = await db.AccountDeletionRequests
            .Where(r => r.CancelledAt == null && r.DueAt <= now
                && !db.DriverAuthorizationGrants.Any(g => g.UserId == r.UserId))
            .OrderBy(r => r.DueAt)
            .Select(r => new { r.Id, r.UserId })
            .ToListAsync(ct);

        var removed = 0;
        foreach (var request in due)
        {
            var claimed = await db.AccountDeletionRequests
                .Where(r => r.Id == request.Id && r.CancelledAt == null)
                .ExecuteUpdateAsync(u => u.SetProperty(r => r.StartedAt, r => r.StartedAt ?? now), ct);
            if (claimed == 0)
                continue; // Cancelled after it was read.

            try
            {
                await lifecycle.RemoveUserAsync(request.UserId, ct);
                removed++;
            }
            catch (Exception ex) when (ex is DbException or DbUpdateException)
            {
                // PostgreSQL's user_erasure fence can refuse the User row (a grant added since the
                // read above, an unfinished publication admission or release naming the User). The
                // removal rolled back; give the request back so its owner can still cancel it.
                await db.AccountDeletionRequests.Where(r => r.Id == request.Id)
                    .ExecuteUpdateAsync(u => u
                        .SetProperty(r => r.StartedAt, (DateTimeOffset?)null)
                        .SetProperty(r => r.StuckAt, now)
                        .SetProperty(r => r.StuckCause, StuckCauseFor(ex)), ct);
            }
        }
        return removed;
    }

    private IQueryable<Core.Models.AccountDeletionRequest> OpenRequests(Guid userId) =>
        db.AccountDeletionRequests.Where(r => r.UserId == userId && r.CancelledAt == null);

    /// <summary>True when <paramref name="userId"/> is an Admin and no other Admin would remain.
    /// An Admin who is already pending deletion no longer counts as an operator.</summary>
    private async Task<bool> IsLastAdminAsync(Guid userId, CancellationToken ct)
    {
        var adminRoleIds = db.Roles.Where(r => r.NormalizedName == "ADMIN").Select(r => r.Id);
        var admins = db.UserRoles.Where(ur => adminRoleIds.Contains(ur.RoleId));
        if (!await admins.AnyAsync(ur => ur.UserId == userId, ct))
            return false;
        return !await admins.AnyAsync(ur => ur.UserId != userId
            && !db.AccountDeletionRequests.Any(r => r.UserId == ur.UserId && r.CancelledAt == null), ct);
    }

    /// <summary>A bounded cause for the Admin list: the SQLSTATE or exception type, never the
    /// database's message, which can quote row values.</summary>
    private static string StuckCauseFor(Exception ex) =>
        (ex as PostgresException ?? ex.InnerException as PostgresException) is { } refused
            ? $"The database refused the account removal (SQLSTATE {refused.SqlState})."
            : $"The account removal failed ({ex.GetType().Name}).";
}
