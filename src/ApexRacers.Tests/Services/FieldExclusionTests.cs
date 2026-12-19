using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using ApexRacers.Core;
using ApexRacers.Core.Models;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using ApexRacers.Tests.Lifecycle;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>
/// Field Exclusion (#636, ADR 0010): an excluded Driver's Race Laps leave every Real Field when
/// Fields are read, while their stored results and every value iRacing awards stay as they are.
/// Demo Drivers are synthetic, so a Demo Field is never touched (#593).
/// <para><b>Every Field reader belongs in <see cref="Every_Field_reader_leaves_an_excluded_Driver_out"/>.</b>
/// A new reader of race results is added there, against the same seed, so the exclusion is proven
/// for it too. Readers that run only under Demo today (the percentile-history refresh, its stored
/// readings, the series Driver counts) have no Real Field to exclude from; they join when they first
/// run under Real (#268). The Rival head-to-head reads shared races through the same filter, but its
/// two sides come from Real acquisition, which is closed, so it isn't exercised here.</para>
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class FieldExclusionTests(PostgreSqlFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly PersonalBestEvidence RaceOnly = PersonalBestEvidence.OfficialRaceLapsOnly;

    // The excluded Driver is the fastest in the Field, and the only Driver of Car 2.
    internal const long Excluded = 7777;
    private const long OtherExcluded = 8888;
    internal const long Subject = 4000;
    internal const int FieldSubsession = 1;

    [Fact]
    public async Task Every_Field_reader_leaves_an_excluded_Driver_out()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var seed = await SeedAsync(options);
        await ApplyAsync(options, Excluded);
        await ApplyAsync(options, OtherExcluded);

        // A User who is not the excluded Driver. The Subject Driver is at 110 in a Field of 100, 105,
        // 115 and 120 once the excluded 90 and 125 are left out.
        await using var db = Open(options, DataProvenance.Real, seed.UserId);

        // Percentile Rank, Field Size, Field Position, Top Share and the Field median, for a signed-in
        // caller and for none.
        foreach (Guid? caller in new Guid?[] { seed.UserId, null })
        {
            var percentile = await new PercentileCalculationService(db, Subjects(db)).ComputeAndCacheAsync(
                1, 0, 1, Subject, RaceOnly, caller, Ct);
            Assert.NotNull(percentile);
            Assert.Equal((50, 5, 3, 60, 100, 110),
                (percentile.PercentileRank, percentile.SampleSize, percentile.FieldPosition, percentile.TopSharePercent,
                    percentile.FieldBestLapSeconds, percentile.FieldMedianLapSeconds));
            Assert.Equal(5, percentile.Distribution.Sum(b => b.Count));

            // Car recommendations: Car 2's Field held only the excluded Driver, so it isn't discovered.
            var recommendation = Assert.Single(await new CarRecommendationService(db, Subjects(db))
                .GetRecommendationsAsync(1, 0, Subject, RaceOnly, caller, Ct));
            Assert.Equal((1, 5, 50.0), (recommendation.CarId, recommendation.FieldSize, recommendation.PercentileRank));
        }

        // Week Detail: entries, fastest lap and median per Car.
        var car = Assert.Single(await new WeekCarStatsService(db).GetCarsForWeekAsync(1, 0, Ct));
        Assert.Equal((1, 5, 100.0, 110.0), (car.CarId, car.EntryCount, car.FastestLapSeconds, car.MedianLapSeconds));

        // The series list counts only the Cars raced by Drivers who aren't excluded.
        var series = Assert.Single(await new SeriesService(db).GetActiveSeriesAsync(Ct));
        Assert.Equal(1, series.CarCount);

        // Rivals: the Drivers the Subject Driver has raced.
        var suggestions = await new RivalService(db, new MappingEvidenceCache(db, null))
            .SuggestionsAsync(seed.UserId, Subject, Ct);
        Assert.Equal([1000L, 1001, 1002, 1003], suggestions.Select(s => s.CustomerId).Order());

        // A race summary leaves the Driver's row out, and changes nothing iRacing awarded: the
        // Strength of Field and every other Driver's finishing position stay as iRacing gave them.
        var summary = await new SubsessionDetailService(db).GetAsync(FieldSubsession, Ct);
        Assert.Equal(2500, summary.StrengthOfField);
        Assert.Equal([(1000L, 2), (1001, 3), (Subject, 4), (1002, 5), (1003, 6)],
            summary.Results.Select(r => (r.CustomerId, r.FinishPosition)));

        // Ingestion doesn't change: the excluded Drivers' results are all still stored.
        Assert.Equal(3, await db.SubsessionResults.IgnoreQueryFilters()
            .CountAsync(r => r.Provenance == DataProvenance.Real && (r.CustId == Excluded || r.CustId == OtherExcluded), Ct));
    }

    /// <summary>
    /// The restore guard (#637): until this process has reconciled Field Exclusions with the journal,
    /// every Real Field reader refuses with <see cref="FieldExclusionUnavailableException"/> (503), and
    /// the race-results query filter yields no Real row for a reader that doesn't ask. Demo Fields are
    /// synthetic and stay open. The readers of <see cref="Every_Field_reader_leaves_an_excluded_Driver_out"/>,
    /// plus the Rival comparison, which refuses before it fetches either side.
    /// </summary>
    [Fact]
    public async Task Every_Field_reader_refuses_a_Real_Field_until_Field_Exclusions_are_reconciled()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var seed = await SeedAsync(options);
        var guard = new FieldExclusionGuard();

        await using (var db = Open(options, DataProvenance.Real, seed.UserId, guard))
        {
            Func<Task>[] readers =
            [
                () => new PercentileCalculationService(db, Subjects(db)).ComputeAndCacheAsync(1, 0, 1, Subject, RaceOnly, null, Ct),
                () => new CarRecommendationService(db, Subjects(db)).GetRecommendationsAsync(1, 0, Subject, RaceOnly, null, Ct),
                () => new WeekCarStatsService(db).GetCarsForWeekAsync(1, 0, Ct),
                () => new SeriesService(db).GetActiveSeriesAsync(Ct),
                () => new RivalService(db, new MappingEvidenceCache(db, null)).SuggestionsAsync(seed.UserId, Subject, Ct),
                () => new SubsessionDetailService(db).GetAsync(FieldSubsession, Ct),
                () => new RivalComparisonService(new DriverStatsService(new CachedIRacingClient(db, null)), db)
                    .CompareAsync(Subject, Excluded, Ct),
            ];
            foreach (var read in readers)
                Assert.Equal(FieldExclusionUnavailableException.ReadRefused,
                    (await Assert.ThrowsAsync<FieldExclusionUnavailableException>(read)).Message);

            // The backstop: a reader that doesn't ask reads no Real race result at all.
            Assert.Empty(await db.SubsessionResults.ToListAsync(Ct));
            Assert.Equal(8, await db.SubsessionResults.IgnoreQueryFilters().CountAsync(r => r.Provenance == DataProvenance.Real, Ct));
        }

        await using (var demo = Open(options, DataProvenance.Demo, seed.UserId, guard))
            Assert.Equal([(1, 7), (2, 1)], (await new WeekCarStatsService(demo).GetCarsForWeekAsync(1, 0, Ct))
                .Select(c => (c.CarId, c.EntryCount)).Order());

        guard.Record(true);
        await using (var db = Open(options, DataProvenance.Real, seed.UserId, guard))
            Assert.Equal([(1, 7), (2, 1)], (await new WeekCarStatsService(db).GetCarsForWeekAsync(1, 0, Ct))
                .Select(c => (c.CarId, c.EntryCount)).Order());

        // A later pass that can't confirm them closes Real Field output again.
        guard.Record(false);
        await using (var db = Open(options, DataProvenance.Real, seed.UserId, guard))
            await Assert.ThrowsAsync<FieldExclusionUnavailableException>(() => new WeekCarStatsService(db).GetCarsForWeekAsync(1, 0, Ct));
    }

    [Fact]
    public async Task A_Demo_Field_keeps_a_synthetic_Driver_whose_Customer_ID_is_excluded()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var seed = await SeedAsync(options);
        await ApplyAsync(options, Excluded);
        await ApplyAsync(options, OtherExcluded);

        await using var db = Open(options, DataProvenance.Demo, seed.UserId);
        var percentile = await new PercentileCalculationService(db, Subjects(db)).ComputeAndCacheAsync(
            1, 0, 1, Subject, RaceOnly, null, Ct);
        Assert.NotNull(percentile);
        Assert.Equal((7, 4), (percentile.SampleSize, percentile.FieldPosition));
        Assert.Equal([(1, 7), (2, 1)], (await new WeekCarStatsService(db).GetCarsForWeekAsync(1, 0, Ct))
            .Select(c => (c.CarId, c.EntryCount)).Order());
    }

    /// <summary>
    /// What breaks the Subject Driver exception: each case removes one of its conditions. A grant
    /// without valid proof can't hold consent (<c>CK_DriverGrant_ConsentProof</c>), so
    /// <see cref="Broken.NoPersonalConsent"/> covers it.
    /// </summary>
    public enum Broken { None, BindingInactive, NoPersonalConsent, OlderPersonalConsent, PendingDeletion, DemoGrant }

    [Theory]
    [InlineData(Broken.None)]
    [InlineData(Broken.BindingInactive)]
    [InlineData(Broken.NoPersonalConsent)]
    [InlineData(Broken.OlderPersonalConsent)]
    [InlineData(Broken.PendingDeletion)]
    [InlineData(Broken.DemoGrant)]
    public async Task An_excluded_Driver_is_measured_in_their_own_Field_only_as_a_Verified_User_with_Personal_consent(
        Broken broken)
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var seed = await SeedAsync(options);
        var owner = await SeedVerifiedUserAsync(options, Excluded, broken);
        await ApplyAsync(options, Excluded);
        await ApplyAsync(options, OtherExcluded);

        // In their own request the Driver is back in their Field, while the exception holds. The other
        // excluded Driver never is.
        await using (var own = Open(options, DataProvenance.Real, owner))
        {
            var percentile = await new PercentileCalculationService(own, Subjects(own)).ComputeAndCacheAsync(
                1, 0, 1, Excluded, RaceOnly, null, Ct);
            var cars = await new WeekCarStatsService(own).GetCarsForWeekAsync(1, 0, Ct);
            if (broken == Broken.None)
            {
                Assert.NotNull(percentile);
                Assert.Equal((90, 6, 1), (percentile.YourBestLapSeconds, percentile.SampleSize, percentile.FieldPosition));
                Assert.Contains(cars, c => c.CarId == 2 && c.EntryCount == 1);
            }
            else
            {
                Assert.Null(percentile);
                Assert.DoesNotContain(cars, c => c.CarId == 2);
            }
        }

        // In anyone else's request, and in a request with no User, they stay out.
        foreach (Guid? other in new Guid?[] { seed.UserId, null })
        {
            await using var db = Open(options, DataProvenance.Real, other);
            Assert.Null(await new PercentileCalculationService(db, Subjects(db)).ComputeAndCacheAsync(
                1, 0, 1, Excluded, RaceOnly, null, Ct));
        }
    }

    [Fact]
    public async Task Applying_an_exclusion_invalidates_the_stored_copies_derived_from_a_Real_Field_that_held_the_Driver()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var seed = await SeedAsync(options, secondWeek: true);
        // A derived copy for each Week, each depending on that Week's Field, and a Demo one on the
        // Demo copy of the first Week's Field.
        await SeedDerivedCopyAsync(options, DataProvenance.Real, seed.UserId, seed.WeekId, FieldSubsession);
        var second = await SeedDerivedCopyAsync(options, DataProvenance.Real, seed.UserId, seed.NextWeekId!.Value, FieldSubsession + 2);
        var demo = await SeedDerivedCopyAsync(options, DataProvenance.Demo, seed.UserId, seed.WeekId, FieldSubsession);

        await ApplyAsync(options, Excluded);

        await using (var db = Open(options, DataProvenance.Real, seed.UserId))
        {
            Assert.Equal([second], await db.CarPercentileResults.Select(r => r.Id).ToListAsync(Ct));
            // The Field itself stays, for everyone it still counts.
            Assert.Equal(6, Assert.Single(await new WeekCarStatsService(db).GetCarsForWeekAsync(1, 0, Ct)).EntryCount);
        }
        await using (var db = Open(options, DataProvenance.Demo, seed.UserId))
            Assert.Equal([demo], await db.CarPercentileResults.Select(r => r.Id).ToListAsync(Ct));
    }

    [Fact]
    public async Task Applying_the_same_exclusion_again_changes_nothing_and_the_list_shows_it()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        await SeedAsync(options);
        var admin = Guid.NewGuid();
        var requestedAt = DateTimeOffset.UtcNow.AddDays(-2);
        AdminFieldExclusionAppliedDto first, second;
        await using (var db = Open(options, DataProvenance.Real, admin))
            first = await new FieldExclusionService(db, TimeProvider.System, await JournalAsync()).ApplyAsync(
                admin, new AdminApplyFieldExclusionRequest(Excluded, requestedAt, "  Emailed from the address on file.  "), Ct);
        await using (var db = Open(options, DataProvenance.Real, admin))
            second = await new FieldExclusionService(db, TimeProvider.System, await JournalAsync()).ApplyAsync(
                admin, new AdminApplyFieldExclusionRequest(Excluded, requestedAt.AddDays(1), "A second request."), Ct);

        Assert.False(first.AlreadyApplied);
        Assert.True(second.AlreadyApplied);
        Assert.Equal((first.Id, first.AppliedAt), (second.Id, second.AppliedAt));
        await using (var db = Open(options, DataProvenance.Real, admin))
        {
            var listed = Assert.Single(await new FieldExclusionService(db, TimeProvider.System, await JournalAsync()).ListAsync(Ct));
            Assert.Equal((first.Id, Excluded, "Emailed from the address on file."), (listed.Id, listed.CustomerId, listed.Note));
            Assert.Equal(requestedAt.ToUnixTimeMilliseconds(), listed.RequestedAt.ToUnixTimeMilliseconds());
            Assert.Null(listed.AppliedByAdminEmail); // The applying Admin's account isn't in this seed.
        }
    }

    [Theory]
    [InlineData(0L, 0, 4, FieldExclusionService.CustomerIdInvalid)]
    [InlineData(2147483648L, 0, 4, FieldExclusionService.CustomerIdInvalid)]
    [InlineData(Excluded, null, 4, FieldExclusionService.RequestedAtRequired)]
    [InlineData(Excluded, 1, 4, FieldExclusionService.RequestedInFuture)]
    [InlineData(Excluded, 0, 0, FieldExclusionService.NoteRequired)]
    [InlineData(Excluded, 0, 501, null)]
    public async Task An_invalid_request_is_refused_and_records_nothing(long customerId, int? daysAhead, int noteLength,
        string? message)
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        await using var db = Open(options, DataProvenance.Real, null);
        var requestedAt = daysAhead is { } days ? DateTimeOffset.UtcNow.AddDays(days) : default;
        var note = noteLength == 0 ? " " : new string('n', noteLength);
        var journal = await JournalAsync();
        var refused = await Assert.ThrowsAsync<ArgumentException>(() => new FieldExclusionService(db, TimeProvider.System, journal)
            .ApplyAsync(Guid.NewGuid(), new AdminApplyFieldExclusionRequest(customerId, requestedAt, note), Ct));
        Assert.StartsWith(message ?? FieldExclusionService.NoteTooLong, refused.Message);
        Assert.Empty(await db.FieldExclusions.ToListAsync(Ct));
        Assert.Empty((await journal.ReadFieldExclusionsAsync(Ct)).Active);
    }

    /// <summary>
    /// The journal is written before the database (#637). When the append never happens, or happens
    /// but its answer is lost, the apply is refused and the database records nothing. In the second
    /// case the journal already holds the exclusion, which reconciliation puts into the database.
    /// </summary>
    [Theory]
    [InlineData("field-exclusion-append-before", false)]
    [InlineData("field-exclusion-append-after", true)]
    public async Task An_apply_the_journal_does_not_confirm_is_refused_and_the_database_records_nothing(
        string fault, bool journalHoldsIt)
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var seed = await SeedAsync(options, secondWeek: true);
        var derived = await SeedDerivedCopyAsync(options, DataProvenance.Real, seed.UserId, seed.WeekId, FieldSubsession);
        var journal = await JournalAsync();
        gates.SetFault(fault);

        await using (var db = Open(options, DataProvenance.Real, null))
        {
            var refused = await Assert.ThrowsAsync<FieldExclusionUnavailableException>(() =>
                new FieldExclusionService(db, TimeProvider.System, journal).ApplyAsync(Guid.NewGuid(),
                    new AdminApplyFieldExclusionRequest(Excluded, DateTimeOffset.UtcNow.AddDays(-1), "Synthetic request."), Ct));
            Assert.Equal(FieldExclusionUnavailableException.ApplyRefused, refused.Message);
        }

        gates.ClearFault(fault);
        await using (var db = Open(options, DataProvenance.Real, seed.UserId))
        {
            Assert.Empty(await db.FieldExclusions.ToListAsync(Ct));
            // The stored reading that counted the Driver is still there: nothing was invalidated.
            Assert.Contains(derived, await db.CarPercentileResults.Select(r => r.Id).ToListAsync(Ct));
        }
        Assert.Equal(journalHoldsIt ? [Excluded] : [], (await journal.ReadFieldExclusionsAsync(Ct)).Active.Select(r => r.CustomerId));
    }

    /// <summary>An exclusion applied before the journal recorded them (#636 shipped first) is
    /// journaled by the next reconciliation with its original dates, and only once.</summary>
    [Fact]
    public async Task Reconciliation_journals_an_active_exclusion_the_journal_lacks_and_then_changes_nothing()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        await SeedAsync(options);
        var legacy = new FieldExclusion { Id = Guid.NewGuid(), CustomerId = Excluded,
            RequestedAt = DriverAuthorizationPolicy.DurableTime(DateTimeOffset.UtcNow.AddDays(-3)),
            AppliedAt = DriverAuthorizationPolicy.DurableTime(DateTimeOffset.UtcNow.AddDays(-2)),
            AppliedByAdminId = Guid.NewGuid(), Note = "Applied before #637." };
        await using (var db = Open(options, DataProvenance.Real, null))
        {
            db.FieldExclusions.Add(legacy);
            await db.SaveChangesAsync(Ct);
        }
        var journal = await JournalAsync();
        var guard = new FieldExclusionGuard();

        await using (var db = Open(options, DataProvenance.Real, null))
            Assert.Equal(new(true, 0, 1), await ExternalDataCacheCleanupService.ReconcileFieldExclusionsAsync(
                db, journal, guard, TimeProvider.System, Ct));
        Assert.True(guard.Current);
        Assert.Equal([FieldExclusionRecord.Apply(legacy.Id, Excluded, legacy.RequestedAt, legacy.AppliedAt)],
            (await journal.ReadFieldExclusionsAsync(Ct)).Active);

        await using (var db = Open(options, DataProvenance.Real, null))
        {
            Assert.Equal(new(true, 0, 0), await ExternalDataCacheCleanupService.ReconcileFieldExclusionsAsync(
                db, journal, guard, TimeProvider.System, Ct));
            var stored = Assert.Single(await db.FieldExclusions.ToListAsync(Ct));
            Assert.Equal((legacy.Id, "Applied before #637."), (stored.Id, stored.Note));
        }
        Assert.Single((await journal.ReadFieldExclusionsAsync(Ct)).Active);
    }

    /// <summary>A pass that can't read the journal, or can't write what it lacks, leaves the
    /// database as it was and keeps (or puts) Real Field output closed.</summary>
    [Theory]
    [InlineData("field-exclusion-read")]
    [InlineData("field-exclusion-append-before")]
    public async Task A_reconciliation_the_journal_cannot_confirm_closes_Real_Field_output(string fault)
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        await SeedAsync(options);
        await using (var db = Open(options, DataProvenance.Real, null))
        {
            db.FieldExclusions.Add(new FieldExclusion { Id = Guid.NewGuid(), CustomerId = Excluded, RequestedAt = DateTimeOffset.UtcNow,
                AppliedAt = DateTimeOffset.UtcNow, Note = "Not journaled yet." });
            await db.SaveChangesAsync(Ct);
        }
        var journal = await JournalAsync();
        await journal.AppendFieldExclusionAsync(FieldExclusionRecord.Apply(Guid.NewGuid(), OtherExcluded,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow), Ct);
        var guard = new FieldExclusionGuard();
        guard.Record(true);
        gates.SetFault(fault);

        await using (var db = Open(options, DataProvenance.Real, null))
            Assert.Equal((false, 0, 0, nameof(FieldExclusionUnavailableException)), Shape(
                await ExternalDataCacheCleanupService.ReconcileFieldExclusionsAsync(db, journal, guard, TimeProvider.System, Ct)));

        Assert.False(guard.Current);
        gates.ClearFault(fault);
        await using (var db = Open(options, DataProvenance.Real, null))
            Assert.Equal([Excluded], await db.FieldExclusions.Select(e => e.CustomerId).ToListAsync(Ct));
        Assert.Equal([OtherExcluded], (await journal.ReadFieldExclusionsAsync(Ct)).Active.Select(r => r.CustomerId));
    }

    /// <summary>A pass the database stops, not the journal, also closes Real Field output, and names
    /// the database's failure rather than blaming the journal.</summary>
    [Fact]
    public async Task A_reconciliation_the_database_stops_closes_Real_Field_output_and_names_the_failure()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var journal = await JournalAsync();
        var guard = new FieldExclusionGuard();
        guard.Record(true);
        await using (var drop = new AppDbContext(options))
            await drop.Database.EnsureDeletedAsync(Ct);

        await using var db = Open(options, DataProvenance.Real, null);
        var outcome = await ExternalDataCacheCleanupService.ReconcileFieldExclusionsAsync(db, journal, guard, TimeProvider.System, Ct);

        Assert.Equal((false, 0, 0), (outcome.Reconciled, outcome.Reapplied, outcome.Journaled));
        Assert.Equal(nameof(Npgsql.PostgresException), outcome.FailureType);
        Assert.False(guard.Current);
    }

    /// <summary>While unreconciled, only the reconciliation is retried, every minute; the full
    /// thirty-minute pass is never brought forward or pushed back.</summary>
    [Theory]
    [InlineData(true, 30, 30)]
    [InlineData(false, 30, 1)]
    [InlineData(false, 0.5, 0.5)]
    [InlineData(true, 0, 0)]
    [InlineData(false, -2, 0)]
    public void Unreconciled_Field_Exclusions_are_retried_every_minute_until_the_next_full_pass(
        bool reconciled, double untilFullPassMinutes, double expectedMinutes) =>
        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes),
            ExternalDataCacheCleanupService.NextWake(reconciled, TimeSpan.FromMinutes(untilFullPassMinutes)));

    private static (bool, int, int, string?) Shape(FieldExclusionReconciliation outcome) =>
        (outcome.Reconciled, outcome.Reapplied, outcome.Journaled, outcome.FailureType);

    [Fact]
    public async Task With_no_journal_an_apply_is_refused_and_records_nothing()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        await SeedAsync(options);

        await using var db = Open(options, DataProvenance.Real, null);
        await Assert.ThrowsAsync<FieldExclusionUnavailableException>(() =>
            new FieldExclusionService(db, TimeProvider.System, new UnavailableFieldExclusionJournal()).ApplyAsync(Guid.NewGuid(),
                new AdminApplyFieldExclusionRequest(Excluded, DateTimeOffset.UtcNow.AddDays(-1), "Synthetic request."), Ct));

        Assert.Empty(await db.FieldExclusions.ToListAsync(Ct));
    }

    [Fact]
    public async Task An_applied_exclusion_is_journaled_with_the_records_dates_and_nothing_of_the_Admin_or_note()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        await SeedAsync(options);
        var requestedAt = DateTimeOffset.UtcNow.AddDays(-2);

        await using var db = Open(options, DataProvenance.Real, null);
        var applied = await new FieldExclusionService(db, TimeProvider.System, await JournalAsync()).ApplyAsync(Guid.NewGuid(),
            new AdminApplyFieldExclusionRequest(Excluded, requestedAt, "A note that stays in the database."), Ct);

        var stored = await db.FieldExclusions.SingleAsync(Ct);
        var record = Assert.Single((await (await JournalAsync()).ReadFieldExclusionsAsync(Ct)).Active);
        Assert.Equal(FieldExclusionRecord.Apply(applied.Id, Excluded, stored.RequestedAt, stored.AppliedAt), record);
    }

    internal static AppDbContext Open(DbContextOptions<AppDbContext> options, DataProvenance provenance, Guid? requestUser,
        FieldExclusionGuard? guard = null)
    {
        var db = new AppDbContext(options, new IRacingDataScope(provenance, requestUser), guard);
        DbContextFactory.InstallStoredEvidenceFixtures(db);
        return db;
    }

    private static SubjectDriverContext Subjects(AppDbContext db) => new(db, new FeatureFlagEligibility(db));

    private readonly LifecycleGates gates = new();
    private PersistedSyntheticJournal? journal;

    /// <summary>This test's journal, in its own database apart from the primary one.</summary>
    private async Task<PersistedSyntheticJournal> JournalAsync() =>
        journal ??= await PersistedSyntheticJournal.CreateAsync(fixture, gates, Ct);

    private async Task ApplyAsync(DbContextOptions<AppDbContext> options, long customerId)
    {
        await using var db = Open(options, DataProvenance.Real, null);
        var applied = await new FieldExclusionService(db, TimeProvider.System, await JournalAsync()).ApplyAsync(Guid.NewGuid(),
            new AdminApplyFieldExclusionRequest(customerId, DateTimeOffset.UtcNow.AddDays(-1), "Synthetic request."), Ct);
        Assert.False(applied.AlreadyApplied);
    }

    internal sealed record Seed(Guid UserId, Guid WeekId, Guid? NextWeekId);

    /// <summary>
    /// One Series, one current Week, one official race, stored once as Real evidence and once as Demo
    /// evidence with the same Customer IDs. Car 1: the Subject Driver at 110, four other Drivers at
    /// 100–120, the excluded Driver at 90 and a second excluded Driver at 125. Car 2: the excluded
    /// Driver alone, at 95, in a second split. With <paramref name="secondWeek"/>, a following Week
    /// whose Field doesn't hold the excluded Driver.
    /// </summary>
    internal static async Task<Seed> SeedAsync(DbContextOptions<AppDbContext> options, bool secondWeek = false)
    {
        var userId = Guid.NewGuid();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3);
        var week = new Week { Id = Guid.NewGuid(), SeasonId = 10, RaceWeekIndex = 0, TrackId = 101, StartDate = start,
            EndTime = new DateTimeOffset(start.AddDays(7).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) };
        var next = secondWeek
            ? new Week { Id = Guid.NewGuid(), SeasonId = 10, RaceWeekIndex = 1, TrackId = 101, StartDate = start.AddDays(7),
                EndTime = new DateTimeOffset(start.AddDays(14).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) }
            : null;
        await using (var db = Open(options, DataProvenance.Real, null))
        {
            // A migrated database already holds the flag; one made from the model doesn't.
            if (await db.FeatureFlags.SingleOrDefaultAsync(f => f.Key == "iracing-demo", Ct) is { } demoFlag)
            {
                demoFlag.IsEnabled = true;
                demoFlag.MinimumRole = "Standard";
            }
            else
                db.FeatureFlags.Add(new() { Key = "iracing-demo", Name = "Synthetic preview", IsEnabled = true, MinimumRole = "Standard" });
            db.Users.Add(new ApplicationUser { Id = userId, DisplayName = "Synthetic User", UserName = "synthetic@example.invalid",
                NormalizedUserName = "SYNTHETIC@EXAMPLE.INVALID", Email = "synthetic@example.invalid",
                NormalizedEmail = "SYNTHETIC@EXAMPLE.INVALID", EmailConfirmed = true });
            db.Series.Add(new Series { Id = 1, Name = "Synthetic Series" });
            db.Seasons.Add(new Season { Id = 10, SeriesId = 1, Year = 2026, Quarter = 4, Active = true });
            db.Cars.AddRange(new Car { Id = 1, Name = "Synthetic Car", NameAbbreviated = "S1" },
                new Car { Id = 2, Name = "Second Synthetic Car", NameAbbreviated = "S2" });
            db.CarClasses.Add(new CarClass { Id = 1, Name = "Synthetic Class", ShortName = "S" });
            db.Tracks.Add(new Track { Id = 101, Name = "Synthetic venue", ConfigName = "Full" });
            db.Weeks.Add(week);
            if (next is not null) db.Weeks.Add(next);
            await db.SaveChangesAsync(Ct);
        }
        foreach (var provenance in new[] { DataProvenance.Real, DataProvenance.Demo })
        {
            await using var db = Open(options, provenance, null);
            var race = new Subsession { Id = FieldSubsession, Provenance = provenance, SeasonId = 10, WeekId = week.Id,
                TrackId = 101, RaceWeekIndex = 0, OfficialSession = true, EventStrengthOfField = 2500 };
            (long CustId, int Car, double Lap, int Finish)[] field =
            [
                (Excluded, 1, 90, 1), (1000, 1, 100, 2), (1001, 1, 105, 3), (Subject, 1, 110, 4),
                (1002, 1, 115, 5), (1003, 1, 120, 6), (OtherExcluded, 1, 125, 7),
            ];
            db.SubsessionResults.AddRange(field.Select(r => Result(race, r.CustId, r.Car, r.Lap, r.Finish)));
            // The excluded Driver's Car 2 result is in a second split of the same Week.
            var split = new Subsession { Id = FieldSubsession + 1, Provenance = provenance, SeasonId = 10, WeekId = week.Id,
                TrackId = 101, RaceWeekIndex = 0, OfficialSession = true, EventStrengthOfField = 1800 };
            db.SubsessionResults.Add(Result(split, Excluded, 2, 95, 1));
            if (next is not null)
            {
                var other = new Subsession { Id = FieldSubsession + 2, Provenance = provenance, SeasonId = 10, WeekId = next.Id,
                    TrackId = 101, RaceWeekIndex = 1, OfficialSession = true, EventStrengthOfField = 2000 };
                (long CustId, double Lap)[] nextField = [(1000, 100), (1001, 105), (Subject, 110), (1002, 115), (1003, 120)];
                db.SubsessionResults.AddRange(nextField.Select((r, i) => Result(other, r.CustId, 1, r.Lap, i + 1)));
            }
            await db.SaveChangesAsync(Ct);
        }
        return new(userId, week.Id, next?.Id);
    }

    private static SubsessionResult Result(Subsession race, long custId, int carId, double lap, int finish) => new()
    {
        Subsession = race, Provenance = race.Provenance, CustId = custId, CarId = carId, CarClassId = 1,
        BestLapSeconds = lap, FinishPosition = finish, DisplayName = $"Synthetic Driver {custId}",
    };

    /// <summary>
    /// A stored percentile copy derived from one race's Field, recorded as depending on it. The
    /// classified readings are Demo-only today, so the legacy <see cref="CarPercentileResult"/> stands
    /// in for a Real derived copy: invalidation follows the dependency edges, whatever the copy is.
    /// </summary>
    internal static async Task<Guid> SeedDerivedCopyAsync(DbContextOptions<AppDbContext> options, DataProvenance provenance,
        Guid userId, Guid weekId, int subsessionId)
    {
        await using var db = Open(options, provenance, null);
        var source = await db.SubsessionResults.Where(r => r.SubsessionId == subsessionId)
            .Select(r => r.EvidenceCopyId!.Value).Distinct().SingleAsync(Ct);
        var copy = new CarPercentileResult { Id = Guid.NewGuid(), Provenance = provenance, UserId = userId, CarId = 1,
            SeriesId = 1, WeekId = weekId, PercentileRank = 50, TopSharePercent = 60, SampleSize = 5,
            ComputedAt = DateTimeOffset.UtcNow };
        db.CarPercentileResults.Add(copy);
        await db.SaveChangesAsync(Ct);
        db.EvidenceCopyDependencies.Add(new() { CopyId = copy.EvidenceCopyId!.Value, SourceCopyId = source, SourceVersion = 1 });
        await db.SaveChangesAsync(Ct);
        return copy.Id;
    }

    /// <summary>
    /// A User holding a verified Real Driver grant with Personal Analytics Consent, less whatever
    /// <paramref name="broken"/> takes away.
    /// </summary>
    private static async Task<Guid> SeedVerifiedUserAsync(DbContextOptions<AppDbContext> options, long customerId, Broken broken)
    {
        await using var db = Open(options, DataProvenance.Real, null);
        var provenance = broken == Broken.DemoGrant ? DataProvenance.Demo : DataProvenance.Real;
        var user = new ApplicationUser { Id = Guid.NewGuid(), DisplayName = "Verified Driver",
            UserName = "verified@example.invalid", Email = "verified@example.invalid" };
        var proof = new DriverProofReceipt { Id = Guid.NewGuid(), UserId = user.Id, CustomerId = checked((int)customerId),
            Provenance = provenance, VerifiedAt = DateTimeOffset.UtcNow.AddDays(-30), Authority = "controlled-synthetic" };
        db.Users.Add(user);
        db.DriverProofReceipts.Add(proof);
        db.DriverAuthorizationGrants.Add(new DriverAuthorizationGrant { Id = Guid.NewGuid(), UserId = user.Id,
            CustomerId = checked((int)customerId), Provenance = provenance, ProofReceiptId = proof.Id,
            BindingActive = broken != Broken.BindingInactive,
            ProofValid = true,
            PersonalConsentVersion = broken switch
            {
                Broken.NoPersonalConsent => null,
                Broken.OlderPersonalConsent => "personal-v0",
                _ => DriverAuthorizationPolicy.PersonalConsentVersion,
            } });
        if (broken == Broken.PendingDeletion)
            db.AccountDeletionRequests.Add(new AccountDeletionRequest { Id = Guid.NewGuid(), UserId = user.Id,
                RequestedAt = DateTimeOffset.UtcNow.AddDays(-1), DueAt = DateTimeOffset.UtcNow.AddDays(29) });
        await db.SaveChangesAsync(Ct);
        return user.Id;
    }
}
