using ApexRacers.Core;
using ApexRacers.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ApexRacers.Data;

/// <summary>
/// Records Field Exclusions (#636, ADR 0010). Leaving the Driver out of Fields is the race-results
/// query filter's job; applying one here also invalidates the stored readings whose Real Field held
/// the Driver, so none of them still counts the Driver. Validation and presentation are the API's.
/// Every exclusion is written to the independent journal before the database (#637), so a database
/// restore can't silently undo it: <see cref="ReconcileAsync"/> puts back what a restore lost.
/// </summary>
public sealed class FieldExclusionStore(AppDbContext db, TimeProvider clock, IFieldExclusionJournal journal)
{
    /// <summary>The note on an exclusion put back from the journal, which keeps no note or Admin.</summary>
    public const string ReappliedNote = "Reapplied from the journal: the database didn't hold it (a restore, or an apply whose database write failed).";

    /// <summary>
    /// Applies an exclusion for <paramref name="customerId"/>. When one is already active this
    /// changes nothing and returns it.
    /// </summary>
    /// <returns>The active exclusion, and whether this call applied it.</returns>
    /// <exception cref="FieldExclusionUnavailableException">The journal didn't record it; nothing is
    /// written to the database. (A record that landed though its response was lost still holds, and
    /// reconciliation puts it into the database.)</exception>
    public async Task<(FieldExclusion Exclusion, bool Applied)> ApplyAsync(long customerId, DateTimeOffset requestedAt,
        Guid adminId, string note, CancellationToken ct = default)
    {
        var copies = new EvidenceCopyLifecycle(db, clock);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            // Under the copy writers' lock, so a concurrent apply or reconciliation sees this one, and
            // no reading is prepared from the Field between the invalidation and the commit.
            await copies.LockCopyWritersAsync(ct);
            var active = await db.FieldExclusions.AsNoTracking()
                .SingleOrDefaultAsync(e => e.CustomerId == customerId && e.LiftedAt == null, ct);
            if (active is not null)
            {
                await transaction.CommitAsync(ct);
                return (active, false);
            }

            var exclusion = new FieldExclusion
            {
                Id = Guid.NewGuid(),
                CustomerId = customerId,
                RequestedAt = DriverAuthorizationPolicy.DurableTime(requestedAt),
                AppliedAt = DriverAuthorizationPolicy.DurableTime(clock.GetUtcNow()),
                AppliedByAdminId = adminId,
                Note = note,
            };
            await AppendAsync(FieldExclusionRecord.Apply(exclusion.Id, customerId, exclusion.RequestedAt, exclusion.AppliedAt), ct);
            db.FieldExclusions.Add(exclusion);
            await copies.InvalidateFieldContributionsAsync(customerId, ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return (exclusion, true);
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    /// <summary>
    /// Brings the database and the journal into agreement, keyed by Customer ID. An exclusion the
    /// journal holds and the database lacks (a restore dropped it) is put back with its original
    /// dates, and the stored readings that counted the Driver are invalidated. An active exclusion
    /// the journal lacks (applied before the journal recorded exclusions) is appended to it. When
    /// they already agree nothing is written.
    /// </summary>
    /// <returns>Whether they now agree; false when the journal can't be read or written.</returns>
    public async Task<FieldExclusionReconciliation> ReconcileAsync(CancellationToken ct = default)
    {
        var journaled = await journal.ReadFieldExclusionsAsync(ct);
        if (!journaled.Available) return FieldExclusionReconciliation.Failed(nameof(FieldExclusionUnavailableException));
        var copies = new EvidenceCopyLifecycle(db, clock);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await copies.LockCopyWritersAsync(ct);
            var stored = await db.FieldExclusions.AsNoTracking().Where(e => e.LiftedAt == null).ToListAsync(ct);
            var storedCustomers = stored.Select(e => e.CustomerId).ToHashSet();
            var journaledCustomers = journaled.Active.Select(r => r.CustomerId).ToHashSet();

            var reapplied = 0;
            // The earliest record of each Driver keeps the original clocks.
            foreach (var record in journaled.Active.Where(r => !storedCustomers.Contains(r.CustomerId))
                .GroupBy(r => r.CustomerId).Select(g => g.MinBy(r => r.RecordedAt)!))
            {
                db.FieldExclusions.Add(new FieldExclusion
                {
                    Id = record.OperationId,
                    CustomerId = record.CustomerId,
                    RequestedAt = record.RequestedAt,
                    AppliedAt = record.RecordedAt,
                    AppliedByAdminId = Guid.Empty,
                    Note = ReappliedNote,
                });
                await copies.InvalidateFieldContributionsAsync(record.CustomerId, ct);
                reapplied++;
            }

            var journaledNow = 0;
            foreach (var exclusion in stored.Where(e => !journaledCustomers.Contains(e.CustomerId)))
            {
                await AppendAsync(FieldExclusionRecord.Apply(exclusion.Id, exclusion.CustomerId,
                    exclusion.RequestedAt, exclusion.AppliedAt), ct);
                journaledNow++;
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return new(true, reapplied, journaledNow);
        }
        catch (FieldExclusionUnavailableException)
        {
            db.ChangeTracker.Clear();
            return FieldExclusionReconciliation.Failed(nameof(FieldExclusionUnavailableException));
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task AppendAsync(FieldExclusionRecord record, CancellationToken ct)
    {
        try
        {
            await journal.AppendFieldExclusionAsync(record, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            throw new FieldExclusionUnavailableException(FieldExclusionUnavailableException.ApplyRefused);
        }
    }
}

/// <summary>The outcome of one reconciliation pass: whether the database and the journal agree, how
/// many exclusions were put back into the database, and how many were newly written to the journal.
/// A pass that failed names the type of what stopped it, for the log.</summary>
public sealed record FieldExclusionReconciliation(bool Reconciled, int Reapplied, int Journaled)
{
    public string? FailureType { get; init; }

    public static FieldExclusionReconciliation Failed(string failureType) => new(false, 0, 0) { FailureType = failureType };
}
