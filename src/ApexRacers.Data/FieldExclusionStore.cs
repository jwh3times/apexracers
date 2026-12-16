using ApexRacers.Core;
using ApexRacers.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ApexRacers.Data;

/// <summary>
/// Records Field Exclusions (#636, ADR 0010). Leaving the Driver out of Fields is the race-results
/// query filter's job; applying one here also invalidates the stored readings whose Real Field held
/// the Driver, so none of them still counts the Driver. Validation and presentation are the API's.
/// </summary>
public sealed class FieldExclusionStore(AppDbContext db, TimeProvider clock)
{
    /// <summary>
    /// Applies an exclusion for <paramref name="customerId"/>. When one is already active this
    /// changes nothing and returns it.
    /// </summary>
    /// <returns>The active exclusion, and whether this call applied it.</returns>
    public async Task<(FieldExclusion Exclusion, bool Applied)> ApplyAsync(long customerId, DateTimeOffset requestedAt,
        Guid adminId, string note, CancellationToken ct = default)
    {
        var copies = new EvidenceCopyLifecycle(db, clock);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            // Under the copy writers' lock, so a concurrent apply sees this one, and no reading is
            // prepared from the Field between the invalidation and the commit.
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
}
