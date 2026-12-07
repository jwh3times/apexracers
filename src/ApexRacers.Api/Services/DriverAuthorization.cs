using ApexRacers.Core;
using ApexRacers.Data;

namespace ApexRacers.Api.Services;

public interface IDriverLifecycleObserver
{
    Task PhaseAsync(string phase, Guid operationId, CancellationToken ct = default);
}

/// <summary>Coordinates the independent veto journal with primary grants and actual writer drain.</summary>
public sealed class DriverAuthorization(
    DriverAuthorityStore store, IDriverEnforcementJournal journal, IDriverOwnershipProof proof,
    TimeProvider timeProvider, IDriverLifecycleObserver? observer = null)
{
    public Task<DriverAccess> GrantAsync(DriverScope scope, DriverConsent consent, CancellationToken ct = default) =>
        GrantCoreAsync(scope, consent, restoreDormant: true, ct);

    public Task<DriverAccess> GrantFreshCollectionAsync(DriverScope scope, DriverConsent consent, CancellationToken ct = default) =>
        GrantCoreAsync(scope, consent, restoreDormant: false, ct);

    private async Task<DriverAccess> GrantCoreAsync(DriverScope scope, DriverConsent consent, bool restoreDormant, CancellationToken ct)
    {
        // No registered-client/provider ownership contract has been verified. Even a caller-supplied
        // synthetic adapter cannot turn this controlled evidence into Real authorization.
        if (scope.Provenance != DataProvenance.Demo)
            throw new InvalidOperationException("Verified Driver ownership is unavailable.");
        var receipt = await proof.VerifyAsync(scope, ct);
        if (receipt is null || receipt.Scope != scope)
            throw new InvalidOperationException("Verified Driver ownership is unavailable.");
        var enforcement = await journal.ReadCurrentAsync(scope, ct);
        if (!enforcement.Available || enforcement.PendingIntents.Count != 0)
            throw new InvalidOperationException("Driver enforcement is unavailable.");
        var existing = await store.FindGrantAsync(scope, ct);
        if (existing is not null && existing.Revision < enforcement.MinimumRevision)
            throw new InvalidOperationException("Driver enforcement requires reconciliation.");
        return restoreDormant ? await store.GrantAsync(receipt, consent, journal, ct)
            : await store.GrantFreshCollectionAsync(receipt, consent, journal, ct);
    }

    public async Task<DriverAccess?> ResolveAsync(DriverScope scope, DriverConsentScope purpose, CancellationToken ct = default)
    {
        if (scope.Provenance != DataProvenance.Demo) return null;
        var enforcement = await journal.ReadCurrentAsync(scope, ct);
        if (!enforcement.Available) return null;
        var access = await store.ResolveAsync(scope, purpose, ct);
        return access is not null && enforcement.Allows(access.Revision, purpose) ? access : null;
    }

    public async Task<DriverLifecycleOutcome> TransitionAsync(
        DriverScope scope, DriverLifecycleKind kind, Guid operationId, CancellationToken ct = default)
    {
        if (operationId == Guid.Empty || !Enum.IsDefined(kind)) throw new ArgumentException("A valid lifecycle operation is required.");
        var grant = await store.FindGrantAsync(scope, ct)
            ?? throw new InvalidOperationException("Driver authorization is unavailable.");
        return await RecoverAsync(await RecordAsync(grant, kind, operationId, timeProvider.GetUtcNow(), ct), ct);
    }

    /// <summary>
    /// Records the User-wide <see cref="DriverLifecycleKind.DeleteUser"/> intent
    /// <paramref name="operationId"/> in the journal, without touching the primary grants (#634).
    /// Once this returns, the deletion has started: the veto is durable and covers every Driver
    /// association the User has had or will have. Carry it on with <see cref="RecoverAsync"/>.
    /// Repeating it for the same operation returns the journal's original intent and clock.
    /// </summary>
    /// <param name="lossAt">The deletion's loss clock: when it took effect, which every cleanup
    /// deadline counts from. A self-service deletion passes its grace period's end, so a pass that
    /// runs late, or a journal that is down for a while, never pushes the deadlines out.</param>
    /// <returns>The recorded intent, or null when the User holds no Driver grant.</returns>
    public async Task<DriverLifecycleIntent?> RecordUserDeletionAsync(
        Guid userId, Guid operationId, DateTimeOffset lossAt, CancellationToken ct = default)
    {
        if (operationId == Guid.Empty) throw new ArgumentException("A valid lifecycle operation is required.");
        // The operation hangs off one association and closes every other one with it. The root is
        // the lowest grant id, so a retry names the same one the journal recorded.
        var grant = await store.FindUserDeletionRootAsync(userId, ct);
        return grant is null ? null : await RecordAsync(grant, DriverLifecycleKind.DeleteUser, operationId, lossAt, ct);
    }

    /// <summary>
    /// Whether the journal holds a User-wide deletion veto for the User: null when it can't say.
    /// A failed append doesn't prove nothing was written (a write can land and lose its response),
    /// so a caller that would undo its own bookkeeping asks this first.
    /// </summary>
    public async Task<bool?> UserDeletionRecordedAsync(Guid userId, CancellationToken ct = default)
    {
        try
        {
            var user = await journal.ReadUserAsync(userId, ct);
            return user.Available ? user.Deletion is not null : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task<DriverLifecycleIntent> RecordAsync(Core.Models.DriverAuthorizationGrant grant,
        DriverLifecycleKind kind, Guid operationId, DateTimeOffset lossAt, CancellationToken ct)
    {
        var intent = new DriverLifecycleIntent(operationId, grant.Id, new(grant.UserId, grant.CustomerId, grant.Provenance), kind,
            DriverAuthorizationPolicy.DurableTime(lossAt));
        await PhaseAsync("before-journal", operationId, ct);
        intent = await journal.AppendAsync(intent, ct);
        await PhaseAsync("journal-intent-recorded", operationId, ct);
        return intent;
    }

    /// <summary>Replay only the journal's original durable intent; recovery cannot change its clock.</summary>
    public async Task<DriverLifecycleOutcome> RecoverAsync(DriverLifecycleIntent intent, CancellationToken ct = default)
    {
        // Append returns the immutable canonical operation, including after a lost first response.
        var recorded = await journal.AppendAsync(intent, ct);
        if (recorded.Scope != intent.Scope || recorded.GrantId != intent.GrantId || recorded.Kind != intent.Kind)
            throw new InvalidOperationException("Lifecycle recovery does not match the recorded intent.");
        var operation = await store.ApplyIntentAsync(recorded, ct);
        await PhaseAsync("primary-closed", recorded.OperationId, ct);
        var pending = await store.PendingWritersAsync(recorded, journal, ct);
        if (pending != 0) return new(recorded.OperationId, false, pending, recorded.OriginalLossAt);
        await PhaseAsync("drained", recorded.OperationId, ct);
        await journal.ReconcileAsync(recorded, operation.AppliedRevision, ct);
        await PhaseAsync("journal-completed", recorded.OperationId, ct);
        await store.CompleteOperationAsync(recorded, ct);
        return new(recorded.OperationId, true, 0, recorded.OriginalLossAt);
    }

    private Task PhaseAsync(string phase, Guid id, CancellationToken ct) => observer?.PhaseAsync(phase, id, ct) ?? Task.CompletedTask;
}
