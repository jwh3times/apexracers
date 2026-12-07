using ApexRacers.Api.Services.Email;
using ApexRacers.Data;
using ApexRacers.Data.EntityConfigurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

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
/// <b>Pending Deletion</b> for <see cref="GracePeriod"/>, the owner can cancel it, and
/// <see cref="AccountDeletionCleanup"/> moves it on once the request is due.
/// </summary>
/// <remarks>
/// <para>Pending Deletion means a request exists that is neither cancelled nor started, so its owner
/// can still cancel it. Sessions are refused for any open (uncancelled) request, claimed or not:
/// a claimed one is being deleted, or is waiting for the next pass to retry, and cancelling it
/// reports <see cref="AlreadyStarted"/>. <see cref="AuthService"/> reads both through
/// <see cref="PendingDueAtAsync"/> to refuse sessions; every refresh token is revoked and every
/// known device forgotten when the request is made.</para>
/// <para>A User who holds Driver grants can ask too (#634). Their Driver access stops at the
/// request, since <see cref="DriverAuthorityStore"/> refuses a User with an open request, and
/// nothing is done to the grants during the grace period, so cancelling restores access as it was.
/// The cleanup pass is what starts the User-wide <c>DeleteUser</c> operation once the request is
/// due.</para>
/// <para>The cleanup pass claims a due request before acting on it, and cancelling requires an
/// unclaimed request, so a cancel and the cleanup pass cannot both win.</para>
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
    // DriverAuthorityStore's coordination key, which every Driver admission check runs under.
    private const long DriverCoordinationLock = 370;

    public const string PasswordRefused = "Current password is incorrect.";
    public const string EmailMismatch = "The email address you typed doesn't match this account's email address.";
    public const string LastAdmin = "This is the only Admin account, so it can't be deleted. Make another account an Admin first.";
    public const string AlreadyStarted = "Deletion of this account is already under way and can no longer be cancelled.";
    public const string UserNotFound = "User not found.";
    public const string ReasonRequired = "Record why the account is being deleted.";
    public static readonly string ReasonTooLong =
        $"The reason can be at most {AccountDeletionRequestConfiguration.TextMaxLength} characters.";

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

        return (await RecordAsync(user, Core.Models.AccountDeletionSource.SelfService, null, null, ct)).DueAt;
    }

    /// <summary>
    /// An Admin's request on behalf of a User who asked by email from the account's address (#635).
    /// Records <paramref name="adminId"/> and the trimmed <paramref name="reason"/>; from there it is
    /// exactly a self-service request: the last Admin is refused, the account enters Pending
    /// Deletion, every session is signed out, and the User is emailed the same cancel link.
    /// Repeating it for an account already pending changes nothing, sends nothing and says so.
    /// </summary>
    /// <returns>When the account will be deleted, and whether it was already pending.</returns>
    public async Task<Dtos.AdminAccountDeletionStartedDto> RequestByAdminAsync(
        Guid userId, Guid adminId, string? reason, CancellationToken ct = default)
    {
        var trimmed = reason?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new InvalidOperationException(ReasonRequired);
        if (trimmed.Length > AccountDeletionRequestConfiguration.TextMaxLength)
            throw new InvalidOperationException(ReasonTooLong);

        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException(UserNotFound);

        var (dueAt, created) = await RecordAsync(user, Core.Models.AccountDeletionSource.Admin, adminId, trimmed, ct);
        return new Dtos.AdminAccountDeletionStartedDto(dueAt, AlreadyPending: !created);
    }

    /// <summary>Opens a request for <paramref name="user"/> unless one is already open.</summary>
    /// <returns>When the account will be deleted, and whether this call opened the request.</returns>
    private async Task<(DateTimeOffset DueAt, bool Created)> RecordAsync(
        ApplicationUser user, Core.Models.AccountDeletionSource source, Guid? adminId, string? reason, CancellationToken ct)
    {
        var userId = user.Id;
        DateTimeOffset dueAt;
        var requestId = Guid.NewGuid();
        string cancelToken;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            if (db.Database.IsNpgsql())
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({RequestLock})", ct);

            var existing = await OpenRequests(userId).Select(r => (DateTimeOffset?)r.DueAt).SingleOrDefaultAsync(ct);
            if (existing is { } pendingDueAt)
                return (pendingDueAt, false);

            if (await IsLastAdminAsync(userId, ct))
                throw new InvalidOperationException(LastAdmin);

            // Made before anything is recorded, so a key-ring failure leaves no request behind
            // whose owner never got a link.
            cancelToken = await userManager.GenerateUserTokenAsync(
                user, AccountDeletionCancelTokenProvider.ProviderName, AccountDeletionCancelTokenProvider.Purpose(requestId));

            // Driver access stops at the request (#634): taking the Driver coordination lock lets a
            // copy commit or admission already past its check finish first, and every later one
            // sees this request. Always after the request lock, never before it.
            if (db.Database.IsNpgsql())
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({DriverCoordinationLock})", ct);

            var now = Now;
            dueAt = now + GracePeriod;
            db.AccountDeletionRequests.Add(new()
            {
                Id = requestId,
                UserId = userId,
                RequestedAt = now,
                DueAt = dueAt,
                Source = source,
                RequestedByAdminId = adminId,
                Reason = reason,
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
        return (dueAt, true);
    }

    /// <summary>When the User's account is due to be deleted, or null when it isn't in Pending
    /// Deletion. A request the cleanup pass has already claimed still counts: the account is no
    /// more usable while it is being removed.</summary>
    public Task<DateTimeOffset?> PendingDueAtAsync(Guid userId, CancellationToken ct = default) =>
        OpenRequests(userId).Select(r => (DateTimeOffset?)r.DueAt).SingleOrDefaultAsync(ct);

    /// <summary>
    /// Every account in Pending Deletion for the Admin page (#635), soonest due first: each open
    /// (uncancelled) request, including one the cleanup pass has claimed and one it is stuck on.
    /// </summary>
    public async Task<IReadOnlyList<Dtos.AdminPendingDeletionDto>> ListPendingAsync(CancellationToken ct = default)
    {
        var rows = await (
            from r in db.AccountDeletionRequests.AsNoTracking()
            where r.CancelledAt == null
            join user in db.Users on r.UserId equals user.Id
            join admin in db.Users on r.RequestedByAdminId equals (Guid?)admin.Id into admins
            from admin in admins.DefaultIfEmpty()
            orderby r.DueAt, r.Id
            select new
            {
                r.Id, r.UserId, user.Email, user.DisplayName, r.RequestedAt, r.DueAt, r.Source,
                AdminEmail = admin == null ? null : admin.Email,
                r.Reason, r.StartedAt, r.StuckAt, r.StuckCause,
            }).ToListAsync(ct);

        return rows.Select(r => new Dtos.AdminPendingDeletionDto(
            r.Id, r.UserId, r.Email!, r.DisplayName, r.RequestedAt, r.DueAt,
            System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(r.Source.ToString()),
            r.AdminEmail, r.Reason, r.StartedAt, r.StuckAt, r.StuckCause)).ToList();
    }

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
}
