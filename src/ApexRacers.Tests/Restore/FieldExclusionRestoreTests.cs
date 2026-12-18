using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using ApexRacers.Core;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using ApexRacers.Tests.Lifecycle;
using ApexRacers.Tests.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;
using static ApexRacers.Tests.Services.FieldExclusionTests;

namespace ApexRacers.Tests.Restore;

/// <summary>
/// A database restore can't silently undo a Field Exclusion (#637, ADR 0010). The primary database
/// is physically restored with pg_dump/psql from a snapshot taken before the exclusion; the journal lives in its own database, outside the snapshot, as the
/// independent journal does in production. A fresh process (a new <see cref="FieldExclusionGuard"/>)
/// refuses Real Field output until reconciliation puts the exclusion back.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public sealed class FieldExclusionRestoreTests(PostgreSqlFixture postgres)
{
    [Fact]
    public async Task A_snapshot_older_than_an_exclusion_refuses_Field_output_until_reconciliation_reapplies_it()
    {
        var ct = TestContext.Current.CancellationToken;
        var name = "apexracers_exclusion_primary_" + Guid.NewGuid().ToString("N");
        await using (var connection = new NpgsqlConnection(postgres.Container.GetConnectionString()))
        {
            await connection.OpenAsync(ct);
            await using var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
            await create.ExecuteNonQueryAsync(ct);
        }
        var primary = new NpgsqlConnectionStringBuilder(postgres.Container.GetConnectionString())
            { Database = name, Host = "127.0.0.1", Pooling = false }.ConnectionString;
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(primary).Options;
        // Built from the current model, as the Field Exclusion seam's databases are: its synthetic
        // stored-evidence fixtures stand in for real acquisition, which the migration chain's checks refuse.
        await using (var create = new AppDbContext(options))
            await create.Database.EnsureCreatedAsync(ct);
        var seed = await SeedAsync(options);
        var reading = await SeedDerivedCopyAsync(options, DataProvenance.Real, seed.UserId, seed.WeekId, FieldSubsession);
        var journal = await PersistedSyntheticJournal.CreateAsync(postgres, new LifecycleGates(), ct);

        // The process before the backup: reconciled, nothing to do.
        var before = new FieldExclusionGuard();
        await using (var db = Open(options, DataProvenance.Real, null, before))
            Assert.Equal(new(true, 0, 0), await ExternalDataCacheCleanupService.ReconcileFieldExclusionsAsync(
                db, journal, before, TimeProvider.System, ct));
        var snapshot = await PrimarySnapshot.CaptureAsync(postgres, primary, ct);

        AdminFieldExclusionAppliedDto applied;
        await using (var db = Open(options, DataProvenance.Real, null, before))
            applied = await new FieldExclusionService(db, TimeProvider.System, journal).ApplyAsync(Guid.NewGuid(),
                new AdminApplyFieldExclusionRequest(Excluded, DateTimeOffset.UtcNow.AddDays(-1), "Emailed request."), ct);
        DateTimeOffset requestedAt;
        await using (var db = Open(options, DataProvenance.Real, null, before))
            requestedAt = (await db.FieldExclusions.SingleAsync(ct)).RequestedAt;

        var passed = false;
        try
        {
            await snapshot.RestoreAsync(postgres, primary, ct);
            await using (var db = Open(options, DataProvenance.Real, null, before))
            {
                // The restore really took the exclusion away and brought back the reading that counted the Driver.
                Assert.Empty(await db.FieldExclusions.ToListAsync(ct));
                Assert.Contains(reading, await db.CarPercentileResults.Select(r => r.Id).ToListAsync(ct));
            }

            // A fresh process over the restored database: Real Field output stays closed.
            var after = new FieldExclusionGuard();
            await using (var db = Open(options, DataProvenance.Real, seed.UserId, after))
            {
                await Assert.ThrowsAsync<FieldExclusionUnavailableException>(() => new WeekCarStatsService(db).GetCarsForWeekAsync(1, 0, ct));
                Assert.Empty(await db.SubsessionResults.ToListAsync(ct));
            }

            await using (var db = Open(options, DataProvenance.Real, null, after))
                Assert.Equal(new(true, 1, 0), await ExternalDataCacheCleanupService.ReconcileFieldExclusionsAsync(
                    db, journal, after, TimeProvider.System, ct));

            await using (var db = Open(options, DataProvenance.Real, seed.UserId, after))
            {
                // The Driver is out of every Field again: Car 1 counts the six others, and Car 2, which
                // only the Driver raced, isn't there.
                Assert.Equal([(1, 6)], (await new WeekCarStatsService(db).GetCarsForWeekAsync(1, 0, ct))
                    .Select(c => (c.CarId, c.EntryCount)));
                var restored = await db.FieldExclusions.SingleAsync(ct);
                Assert.Equal((applied.Id, Excluded, requestedAt, applied.AppliedAt, Guid.Empty, FieldExclusionStore.ReappliedNote),
                    (restored.Id, restored.CustomerId, restored.RequestedAt, restored.AppliedAt, restored.AppliedByAdminId, restored.Note));
                Assert.DoesNotContain(reading, await db.CarPercentileResults.Select(r => r.Id).ToListAsync(ct));
            }

            // Running it again changes nothing.
            await using (var db = Open(options, DataProvenance.Real, null, after))
            {
                Assert.Equal(new(true, 0, 0), await ExternalDataCacheCleanupService.ReconcileFieldExclusionsAsync(
                    db, journal, after, TimeProvider.System, ct));
                Assert.Single(await db.FieldExclusions.ToListAsync(ct));
            }
            Assert.Single((await journal.ReadFieldExclusionsAsync(ct)).Active);
            passed = true;
        }
        finally
        {
            await snapshot.RecordAsync("field-exclusion-restore", new
            {
                ExclusionAfterSnapshot = true,
                FieldOutputBeforeReconciliation = nameof(FieldExclusionUnavailableException),
                ReconciliationReapplied = 1,
                SecondReconciliationChanged = 0,
                Topology = "current-model primary, pg_dump/psql physical restore, Field Exclusion journal in a separate database excluded from the snapshot",
            }, passed);
        }
    }
}
