using System.Data.Common;
using ApexRacers.Core;
using ApexRacers.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ApexRacers.Api.Services;

/// <summary>What one pass did with the due account deletions.</summary>
/// <param name="Removed">Accounts with no Driver grant that were removed.</param>
/// <param name="Started">Accounts with Driver grants whose User-wide deletion was started, or
/// carried on while it waits for writers to drain. Each is removed by the copy cleanup once its
/// <c>DeleteUser</c> operation completes.</param>
public sealed record AccountDeletionProgress(int Removed, int Started);

/// <summary>
/// Moves due account deletions on (#632, #634). <see cref="AccountDeletionService"/> records and
/// cancels requests; this pass acts on them once their grace period ends, one User at a time, so
/// one User's refusal never holds up another's deletion.
/// </summary>
/// <remarks>
/// <para>One pass runs at a time: a pass that finds another host's pass running skips its turn.
/// A due request is claimed (<see cref="Core.Models.AccountDeletionRequest.StartedAt"/>) with a
/// conditional update first, and cancelling requires an unclaimed request, so a cancel and this
/// pass cannot both win.</para>
/// <para><b>No Driver grant:</b> the User has nothing journal-protected to close, so the account is
/// removed directly by <see cref="EvidenceCopyLifecycle.RemoveUserAsync"/>, in one transaction. A
/// removal PostgreSQL refuses rolls back, releases the claim and marks the request stuck.</para>
/// <para><b>Driver grants:</b> the User-wide <c>DeleteUser</c> operation is started through
/// <see cref="DriverAuthorization"/>, journal first, with the request's id as its operation id
/// and the request's due time as its loss clock, so owned live data falls due 7 days after the
/// grace period ends however late the pass gets to it. A failed start releases the claim only when
/// the journal confirms it holds no deletion for the User: a write can land and lose its response,
/// and a request handed back then could be cancelled under a veto nothing would finish. When the
/// journal can't answer, the claim stays and the request is marked stuck. Once recorded the
/// deletion can't be undone, so the claim is kept and a later failure only marks the request
/// stuck. The next pass retries all of these, and carries on an operation still waiting for its
/// writers to drain. Once the operation completes, the copy cleanup removes the account as it
/// does for any deleted User, and the request goes with it.</para>
/// </remarks>
public sealed class AccountDeletionCleanup(AppDbContext db, DriverAuthorization drivers, TimeProvider timeProvider)
{
    /// <summary>The journal confirmed it holds no deletion: nothing started, and the owner can
    /// still cancel.</summary>
    public const string JournalRefused =
        "The Driver enforcement journal didn't record the User-wide deletion, so it hasn't started.";

    /// <summary>The journal couldn't say whether it recorded the deletion, so the request stays
    /// claimed until a pass can find out.</summary>
    public const string JournalUnavailable =
        "The Driver enforcement journal was unavailable, so the User-wide deletion couldn't start or be confirmed.";

    // Session-level, held only for the length of one pass; distinct from the request lock (632).
    private const long PassGate = 634;

    /// <summary>Acts on every due, uncancelled request once, unless another pass is running.</summary>
    public async Task<AccountDeletionProgress> RunAsync(EvidenceCopyLifecycle lifecycle, CancellationToken ct = default)
    {
        if (!db.Database.IsNpgsql())
            return await RunPassAsync(lifecycle, ct);
        // One physical session holds the gate for the whole pass, across its short transactions.
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            var gated = await db.Database
                .SqlQuery<bool>($"SELECT pg_try_advisory_lock({PassGate}) AS \"Value\"").SingleAsync(ct);
            if (!gated)
                return new(0, 0); // Another host's pass is running; the next pass picks up what's left.
            try
            {
                return await RunPassAsync(lifecycle, ct);
            }
            finally
            {
                await ReleaseGateAsync();
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private async Task ReleaseGateAsync()
    {
        try
        {
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_unlock({PassGate})", cleanup.Token);
        }
        catch
        {
            // A pooled session still holding the gate would stop every later pass: discard it.
            var connection = (NpgsqlConnection)db.Database.GetDbConnection();
            NpgsqlConnection.ClearPool(connection);
            await connection.CloseAsync();
            throw;
        }
    }

    private async Task<AccountDeletionProgress> RunPassAsync(EvidenceCopyLifecycle lifecycle, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();
        // A request already claimed but whose User is still here was interrupted, or is waiting for
        // its deletion to finish, so it is retried. One whose deletion has completed waits for the
        // copy cleanup instead.
        var due = await db.AccountDeletionRequests
            .Where(r => r.CancelledAt == null && r.DueAt <= now
                && !db.DriverLifecycleOperations.Any(o => o.Id == r.Id && o.CompletedAt != null))
            .OrderBy(r => r.DueAt)
            .Select(r => new DueRequest(r.Id, r.UserId, r.DueAt))
            .ToListAsync(ct);

        var removed = 0;
        var started = 0;
        foreach (var request in due)
        {
            var claimed = await db.AccountDeletionRequests
                .Where(r => r.Id == request.Id && r.CancelledAt == null)
                .ExecuteUpdateAsync(u => u.SetProperty(r => r.StartedAt, r => r.StartedAt ?? now), ct);
            if (claimed == 0)
                continue; // Cancelled after it was read.

            if (await db.DriverAuthorizationGrants.AnyAsync(g => g.UserId == request.UserId, ct))
            {
                if (await StartUserDeletionAsync(request, now, ct))
                    started++;
            }
            else if (await RemoveAsync(lifecycle, request, now, ct))
                removed++;
        }
        return new(removed, started);
    }

    private sealed record DueRequest(Guid Id, Guid UserId, DateTimeOffset DueAt);

    private async Task<bool> RemoveAsync(EvidenceCopyLifecycle lifecycle, DueRequest request,
        DateTimeOffset now, CancellationToken ct)
    {
        try
        {
            await lifecycle.RemoveUserAsync(request.UserId, ct);
            return true;
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            // PostgreSQL's user_erasure fence can refuse the User row (a grant added since the
            // read above, an unfinished publication admission or release naming the User). The
            // removal rolled back; give the request back so its owner can still cancel it.
            await MarkStuckAsync(request, now, RemovalRefused(ex), releaseClaim: true, ct);
            return false;
        }
    }

    private async Task<bool> StartUserDeletionAsync(DueRequest request, DateTimeOffset now, CancellationToken ct)
    {
        DriverLifecycleIntent? intent;
        try
        {
            intent = await drivers.RecordUserDeletionAsync(request.UserId, request.Id, request.DueAt, ct);
        }
        catch (Exception ex) when (!IsCancellation(ex, ct))
        {
            db.ChangeTracker.Clear();
            var recorded = await drivers.UserDeletionRecordedAsync(request.UserId, ct);
            await (recorded switch
            {
                // Nothing was recorded, so the deletion hasn't started and the owner can still cancel.
                false => MarkStuckAsync(request, now, JournalRefused, releaseClaim: true, ct),
                // The write landed and its response was lost: started for good.
                true => MarkStuckAsync(request, now, StartedButStuck(ex), releaseClaim: false, ct),
                null => MarkStuckAsync(request, now, JournalUnavailable, releaseClaim: false, ct),
            });
            return false;
        }
        if (intent is null)
            return false; // The grants are gone; the next pass removes the account directly.

        // Recorded, so started for good: a stuck mark from an earlier pass no longer applies.
        await db.AccountDeletionRequests.Where(r => r.Id == request.Id)
            .ExecuteUpdateAsync(u => u
                .SetProperty(r => r.StuckAt, (DateTimeOffset?)null)
                .SetProperty(r => r.StuckCause, (string?)null), ct);
        try
        {
            await drivers.RecoverAsync(intent, ct);
        }
        catch (Exception ex) when (!IsCancellation(ex, ct))
        {
            db.ChangeTracker.Clear(); // A rolled-back closure must not leave tracked grant changes behind.
            await MarkStuckAsync(request, now, StartedButStuck(ex), releaseClaim: false, ct);
        }
        return true;
    }

    private static string StartedButStuck(Exception ex) =>
        $"The User-wide deletion has started but couldn't go on this pass ({ex.GetType().Name}).";

    private Task MarkStuckAsync(DueRequest request, DateTimeOffset now, string cause, bool releaseClaim, CancellationToken ct) =>
        db.AccountDeletionRequests.Where(r => r.Id == request.Id)
            .ExecuteUpdateAsync(u => u
                .SetProperty(r => r.StartedAt, r => releaseClaim ? (DateTimeOffset?)null : r.StartedAt)
                .SetProperty(r => r.StuckAt, now)
                .SetProperty(r => r.StuckCause, cause), ct);

    private static bool IsCancellation(Exception ex, CancellationToken ct) =>
        ex is OperationCanceledException && ct.IsCancellationRequested;

    /// <summary>A bounded cause for the Admin list: the SQLSTATE or exception type, never the
    /// database's message, which can quote row values.</summary>
    private static string RemovalRefused(Exception ex) =>
        (ex as PostgresException ?? ex.InnerException as PostgresException) is { } refused
            ? $"The database refused the account removal (SQLSTATE {refused.SqlState})."
            : $"The account removal failed ({ex.GetType().Name}).";
}
