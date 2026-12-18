using System.Diagnostics.CodeAnalysis;
using ApexRacers.Core;
using ApexRacers.Data;
using Microsoft.EntityFrameworkCore;

namespace ApexRacers.Api.Services;

/// <summary>
/// Reconciles durable copy withdrawal/expiry and physically erases unclassified legacy payloads.
/// The thirty-minute cadence removes eligible work promptly; maximum deadlines are not grace periods.
/// Each pass first reconciles Field Exclusions with the journal (#637); while they are unreconciled
/// that step alone is retried every minute.
/// </summary>
public class ExternalDataCacheCleanupService(IServiceScopeFactory scopeFactory, ILogger<ExternalDataCacheCleanupService> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan Grace = TimeSpan.Zero;
    private static readonly TimeSpan ReconciliationRetry = TimeSpan.FromMinutes(1);

    public static async Task<int> PurgeUnclassifiedAsync(AppDbContext db, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (db.Database.IsNpgsql()) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({370L})", ct);
        var removed = await db.QuarantinedDataCaches.ExecuteDeleteAsync(ct);
        removed += await db.ExternalDataCaches.IgnoreQueryFilters().Where(c => c.EvidenceCopyId == null).ExecuteDeleteAsync(ct);
        removed += await db.SubsessionResults.IgnoreQueryFilters().Where(c => c.EvidenceCopyId == null).ExecuteDeleteAsync(ct);
        removed += await db.Subsessions.IgnoreQueryFilters().Where(c => c.EvidenceCopyId == null).ExecuteDeleteAsync(ct);
        removed += await db.SeasonCarBops.IgnoreQueryFilters().Where(c => c.EvidenceCopyId == null).ExecuteDeleteAsync(ct);
        removed += await db.CarPercentileResults.IgnoreQueryFilters().Where(c => c.EvidenceCopyId == null).ExecuteDeleteAsync(ct);
        removed += await db.ClassifiedCarPercentileResults.IgnoreQueryFilters().Where(c => c.EvidenceCopyId == null).ExecuteDeleteAsync(ct);
        removed += await db.Rivals.IgnoreQueryFilters().Where(c => c.EvidenceCopyId == null).ExecuteDeleteAsync(ct);
        removed += await db.AuthorizedDriverNameCopies.IgnoreQueryFilters().Where(c => c.EvidenceCopyId == null).ExecuteDeleteAsync(ct);
        removed += await db.Weeks.Where(w => w.WeatherEvidenceCopyId == null && w.WeatherSummaryJson != null)
            .ExecuteUpdateAsync(u => u.SetProperty(w => w.WeatherSummaryJson, (string?)null), ct);
        removed += await db.Weeks.Where(w => w.DemoWeatherEvidenceCopyId == null && w.DemoWeatherSummaryJson != null)
            .ExecuteUpdateAsync(u => u.SetProperty(w => w.DemoWeatherSummaryJson, (string?)null), ct);
        await tx.CommitAsync(ct);
        return removed;
    }

    /// <summary>
    /// Reconciles Field Exclusions with the journal and records the outcome in
    /// <paramref name="guard"/>, which keeps Real Field output closed until a pass succeeds (#637).
    /// Any failure counts as not reconciled, so a pass that can't confirm the exclusions closes the
    /// output again rather than leaving it open on a stale answer.
    /// </summary>
    public static async Task<FieldExclusionReconciliation> ReconcileFieldExclusionsAsync(AppDbContext db,
        IFieldExclusionJournal journal, FieldExclusionGuard guard, TimeProvider clock, CancellationToken ct)
    {
        FieldExclusionReconciliation outcome;
        try
        {
            outcome = await new FieldExclusionStore(db, clock, journal).ReconcileAsync(ct);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            outcome = FieldExclusionReconciliation.Failed(e.GetType().Name);
        }
        guard.Record(outcome.Reconciled);
        return outcome;
    }

    /// <summary>
    /// How long to wait before waking again. While Field Exclusions are unreconciled, Real Field
    /// output is closed, so the reconciliation alone is retried every minute rather than at the full
    /// pass's thirty-minute cadence; the full pass itself is never brought forward.
    /// </summary>
    public static TimeSpan NextWake(bool reconciled, TimeSpan untilFullPass)
    {
        if (untilFullPass <= TimeSpan.Zero) return TimeSpan.Zero;
        return reconciled || untilFullPass <= ReconciliationRetry ? untilFullPass : ReconciliationRetry;
    }

    /// <summary>Deletes cache rows that expired more than <paramref name="grace"/> ago; returns the count removed.</summary>
    public static async Task<int> PurgeExpiredAsync(
        AppDbContext db, DateTimeOffset now, TimeSpan grace, CancellationToken ct)
    {
        var cutoff = now - grace;
        var stale = await db.ExternalDataCaches.IgnoreQueryFilters()
            .Where(c => c.Provenance == DataProvenance.Real && c.ExpiresAt < cutoff)
            .ToListAsync(ct);
        if (stale.Count == 0)
            return 0;

        db.ExternalDataCaches.RemoveRange(stale);
        await db.SaveChangesAsync(ct);
        return stale.Count;
    }

    [ExcludeFromCodeCoverage] // I/O orchestration shell; the purge logic is tested via PurgeExpiredAsync
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextFullPass = DateTimeOffset.UtcNow;
        var reconciled = false;
        bool? loggedReconciled = null;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var fullPass = DateTimeOffset.UtcNow >= nextFullPass;
                if (fullPass) nextFullPass = DateTimeOffset.UtcNow + Interval;
                // First, so the startup pass opens Real Field output as soon as it can, whatever
                // later steps do.
                var exclusions = await ReconcileFieldExclusionsAsync(db, scope.ServiceProvider.GetRequiredService<IFieldExclusionJournal>(),
                    scope.ServiceProvider.GetRequiredService<FieldExclusionGuard>(), TimeProvider.System, stoppingToken);
                reconciled = exclusions.Reconciled;
                // A failure is logged when it starts and on each full pass, not on every retry.
                if (!reconciled && (loggedReconciled != false || fullPass))
                    logger.LogWarning("Field Exclusions are not reconciled with the journal ({FailureType}); Real Field output stays closed.",
                        exclusions.FailureType);
                else if (reconciled && loggedReconciled == false)
                    logger.LogInformation("Field Exclusions are reconciled with the journal; Real Field output is open.");
                loggedReconciled = reconciled;
                if (reconciled && (exclusions.Reapplied > 0 || exclusions.Journaled > 0))
                    logger.LogInformation("Reconciled Field Exclusions: reapplied {Reapplied} from the journal, journaled {Journaled}.",
                        exclusions.Reapplied, exclusions.Journaled);
                if (fullPass) await CleanUpAsync(scope.ServiceProvider, db, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError("External-data-cache cleanup failed ({FailureType}).", ex.GetType().Name);
            }

            try
            {
                await Task.Delay(NextWake(reconciled, nextFullPass - DateTimeOffset.UtcNow), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    [ExcludeFromCodeCoverage] // I/O orchestration shell; each step is tested on its own
    private async Task CleanUpAsync(IServiceProvider services, AppDbContext db, CancellationToken stoppingToken)
    {
        // A quarantined or unclassified payload cannot establish a continuing purpose.
        // Erasure does not relabel it or renew its original acquisition/expiry clocks.
        await PurgeUnclassifiedAsync(db, stoppingToken);
        var lifecycle = new EvidenceCopyLifecycle(db, TimeProvider.System);
        await lifecycle.ReconcileAsync(stoppingToken);
        // Due account deletions, one User at a time so one refusal never holds up another.
        // A User with Driver grants has the User-wide deletion started here; the next
        // pass's reconcile above removes the account once that operation completes.
        var deletions = await services.GetRequiredService<AccountDeletionCleanup>()
            .RunAsync(lifecycle, stoppingToken);
        if (deletions.Removed > 0 || deletions.Started > 0)
            logger.LogInformation("Removed {Removed} accounts whose deletion fell due, and started or carried on deleting {Started} with Driver grants.",
                deletions.Removed, deletions.Started);
        await new DriverReferenceStore(db, TimeProvider.System, services.GetRequiredService<IDriverEnforcementJournal>()).ReconcileAsync(stoppingToken);
        await new DriverAuthorityStore(db, TimeProvider.System).RemoveDueCopiesAsync(stoppingToken);
        await new DriverAuthorityStore(db, TimeProvider.System).RemoveExpiredExplanationsAsync(stoppingToken);
        var removed = await PurgeExpiredAsync(db, DateTimeOffset.UtcNow, Grace, stoppingToken);
        if (removed > 0)
            logger.LogInformation("Purged {Count} expired external-data-cache rows.", removed);
    }
}
