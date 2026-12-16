using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using ApexRacers.Core;
using ApexRacers.Core.Models;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>
/// Field Exclusion (#636, ADR 0010): an excluded Driver's Race Laps leave every Field when Fields
/// are read, while their stored results and every value iRacing awards stay as they are.
/// <para><b>Every Field reader belongs in <see cref="Every_Field_reader_leaves_an_excluded_Driver_out"/>.</b>
/// A new reader of race results is added there, against the same seed, so the exclusion is proven
/// for it too.</para>
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class FieldExclusionTests(PostgreSqlFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly PersonalBestEvidence RaceOnly = PersonalBestEvidence.OfficialRaceLapsOnly;

    // The excluded Driver is the fastest in the Field, and the only Driver of Car 2.
    private const long Excluded = 7777;
    private const long OtherExcluded = 8888;
    private const int FieldSubsession = 1;

    [Fact]
    public async Task Every_Field_reader_leaves_an_excluded_Driver_out()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var seed = await SeedAsync(options);
        await ApplyAsync(options, Excluded);
        await ApplyAsync(options, OtherExcluded);

        // A User who is not the excluded Driver. The Subject Driver is the Demo Driver, at 110 in a
        // Field of 100, 105, 115 and 120 once the excluded 90 and 125 are left out.
        await using var db = Demo(options, seed.UserId);

        // Percentile Rank, Field Size, Field Position, Top Share and the Field median: classified
        // history (the refresh's inputs and its car discovery) and the transient lookup.
        foreach (Guid? caller in new Guid?[] { seed.UserId, null })
        {
            var percentile = await new PercentileCalculationService(db, Subjects(db)).ComputeAndCacheAsync(
                1, 0, 1, DemoData.DriverCustId, RaceOnly, caller, Ct);
            Assert.NotNull(percentile);
            Assert.Equal((50, 5, 3, 60, 100, 110),
                (percentile.PercentileRank, percentile.SampleSize, percentile.FieldPosition, percentile.TopSharePercent,
                    percentile.FieldBestLapSeconds, percentile.FieldMedianLapSeconds));
            Assert.Equal(5, percentile.Distribution.Sum(b => b.Count));

            // Car recommendations: Car 2's Field held only the excluded Driver, so it isn't discovered.
            var recommendation = Assert.Single(await new CarRecommendationService(db, Subjects(db))
                .GetRecommendationsAsync(1, 0, DemoData.DriverCustId, RaceOnly, caller, Ct));
            Assert.Equal((1, 5, 50.0), (recommendation.CarId, recommendation.FieldSize, recommendation.PercentileRank));
        }

        var history = await new PercentileRefresh(db, TimeProvider.System, new UnavailableDriverEnforcementJournal())
            .ReadDemoHistoryAsync(seed.UserId, RaceOnly.Selection, 1, Ct);
        var reading = Assert.Single(history.Readings);
        Assert.Equal([100.0, 105, 115, 120], reading.OtherDriversLaps);
        Assert.Equal([1], history.CarNames.Keys);

        // Week Detail: entries, fastest lap and median per Car.
        var car = Assert.Single(await new WeekCarStatsService(db).GetCarsForWeekAsync(1, 0, Ct));
        Assert.Equal((1, 5, 100.0, 110.0), (car.CarId, car.EntryCount, car.FastestLapSeconds, car.MedianLapSeconds));

        // Series Driver counts.
        var series = Assert.Single(await new SeriesService(db).GetActiveSeriesAsync(Ct));
        Assert.Equal((1, 5), (series.CarCount, series.DriverCount));

        // Rivals: the Drivers the Subject Driver has raced.
        var suggestions = await new RivalService(db, new MappingEvidenceCache(db, null))
            .SuggestionsAsync(seed.UserId, DemoData.DriverCustId, Ct);
        Assert.Equal([1000L, 1001, 1002, 1003], suggestions.Select(s => s.CustomerId).Order());

        // A race summary leaves the Driver's row out, and changes nothing iRacing awarded: the
        // Strength of Field and every other Driver's finishing position stay as iRacing gave them.
        var summary = await new SubsessionDetailService(db).GetAsync(FieldSubsession, Ct);
        Assert.Equal(2500, summary.StrengthOfField);
        Assert.Equal([(1000L, 2), (1001, 3), (DemoData.DriverCustId, 4), (1002, 5), (1003, 6)],
            summary.Results.Select(r => (r.CustomerId, r.FinishPosition)));

        // Ingestion doesn't change: the excluded Driver's results are all still stored.
        Assert.Equal(3, await db.SubsessionResults.IgnoreQueryFilters()
            .CountAsync(r => r.CustId == Excluded || r.CustId == OtherExcluded, Ct));
    }

    [Fact]
    public async Task An_excluded_Driver_who_is_a_Verified_User_with_Personal_consent_is_measured_in_their_own_Field_only()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var seed = await SeedAsync(options);
        var owner = await SeedVerifiedUserAsync(options, Excluded);
        await ApplyAsync(options, Excluded);
        await ApplyAsync(options, OtherExcluded);

        // In their own request the Driver is back in their Field. The other excluded Driver isn't.
        await using (var own = Demo(options, owner))
        {
            var percentile = await new PercentileCalculationService(own, Subjects(own)).ComputeAndCacheAsync(
                1, 0, 1, Excluded, RaceOnly, null, Ct);
            Assert.NotNull(percentile);
            Assert.Equal((90, 6, 1), (percentile.YourBestLapSeconds, percentile.SampleSize, percentile.FieldPosition));
            Assert.Contains(await new WeekCarStatsService(own).GetCarsForWeekAsync(1, 0, Ct), c => c.CarId == 2 && c.EntryCount == 1);
        }

        // In anyone else's request, and in a request with no User, they stay out.
        foreach (Guid? other in new Guid?[] { seed.UserId, null })
        {
            await using var db = Demo(options, other);
            Assert.Null(await new PercentileCalculationService(db, Subjects(db)).ComputeAndCacheAsync(
                1, 0, 1, Excluded, RaceOnly, null, Ct));
        }

        // Without Personal Analytics Consent the exception no longer holds, even in their own request.
        await using (var writer = Demo(options, null))
            await writer.DriverAuthorizationGrants.Where(g => g.UserId == owner)
                .ExecuteUpdateAsync(u => u.SetProperty(g => g.PersonalConsentVersion, (string?)null), Ct);
        await using (var own = Demo(options, owner))
            Assert.Null(await new PercentileCalculationService(own, Subjects(own)).ComputeAndCacheAsync(
                1, 0, 1, Excluded, RaceOnly, null, Ct));
    }

    [Fact]
    public async Task Applying_an_exclusion_invalidates_the_stored_readings_whose_Field_included_the_Driver()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        var seed = await SeedAsync(options, secondWeek: true);
        await using (var db = Demo(options, seed.UserId))
        {
            // Stored readings for both Weeks; only the first Week's Field holds the Driver.
            await new PercentileCalculationService(db, Subjects(db)).ComputeAndCacheAsync(
                1, 0, 1, DemoData.DriverCustId, RaceOnly, seed.UserId, Ct);
            var stored = await db.ClassifiedCarPercentileResults.AsNoTracking().ToListAsync(Ct);
            Assert.Equal(2, stored.Count);
            Assert.Equal(7, stored.Single(r => r.WeekId == seed.WeekId).SampleSize);
        }

        await ApplyAsync(options, Excluded);

        await using (var db = Demo(options, seed.UserId))
        {
            var remaining = Assert.Single(await db.ClassifiedCarPercentileResults.AsNoTracking().ToListAsync(Ct));
            Assert.NotEqual(seed.WeekId, remaining.WeekId);

            // The next read prepares the Field again without the Driver.
            var percentile = await new PercentileCalculationService(db, Subjects(db)).ComputeAndCacheAsync(
                1, 0, 1, DemoData.DriverCustId, RaceOnly, seed.UserId, Ct);
            Assert.Equal(6, percentile!.SampleSize);
            Assert.Equal(6, (await db.ClassifiedCarPercentileResults.AsNoTracking()
                .SingleAsync(r => r.WeekId == seed.WeekId, Ct)).SampleSize);
        }
    }

    [Fact]
    public async Task Applying_the_same_exclusion_again_changes_nothing_and_the_list_shows_it()
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        await SeedAsync(options);
        var admin = Guid.NewGuid();
        var requestedAt = DateTimeOffset.UtcNow.AddDays(-2);
        AdminFieldExclusionAppliedDto first, second;
        await using (var db = Demo(options, admin))
            first = await new FieldExclusionService(db, TimeProvider.System).ApplyAsync(
                admin, new AdminApplyFieldExclusionRequest(Excluded, requestedAt, "  Emailed from the address on file.  "), Ct);
        await using (var db = Demo(options, admin))
            second = await new FieldExclusionService(db, TimeProvider.System).ApplyAsync(
                admin, new AdminApplyFieldExclusionRequest(Excluded, requestedAt.AddDays(1), "A second request."), Ct);

        Assert.False(first.AlreadyApplied);
        Assert.True(second.AlreadyApplied);
        Assert.Equal((first.Id, first.AppliedAt), (second.Id, second.AppliedAt));
        await using (var db = Demo(options, admin))
        {
            var listed = Assert.Single(await new FieldExclusionService(db, TimeProvider.System).ListAsync(Ct));
            Assert.Equal((first.Id, Excluded, "Emailed from the address on file."), (listed.Id, listed.CustomerId, listed.Note));
            Assert.Equal(requestedAt.ToUnixTimeMilliseconds(), listed.RequestedAt.ToUnixTimeMilliseconds());
            Assert.Null(listed.AppliedByAdminEmail); // The applying Admin's account isn't in this seed.
        }
    }

    [Theory]
    [InlineData(0, 0, "Note")]
    [InlineData(Excluded, 1, "Note")]
    [InlineData(Excluded, 0, " ")]
    public async Task An_invalid_request_is_refused_and_records_nothing(long customerId, int daysAhead, string note)
    {
        var options = await fixture.CreateOptionsAsync(Ct);
        await using var db = Demo(options, null);
        await Assert.ThrowsAsync<ArgumentException>(() => new FieldExclusionService(db, TimeProvider.System).ApplyAsync(
            Guid.NewGuid(), new AdminApplyFieldExclusionRequest(customerId, DateTimeOffset.UtcNow.AddDays(daysAhead), note), Ct));
        Assert.Empty(await db.FieldExclusions.ToListAsync(Ct));
    }

    private static AppDbContext Demo(DbContextOptions<AppDbContext> options, Guid? requestUser)
    {
        var db = new AppDbContext(options, new IRacingDataScope(DataProvenance.Demo, requestUser));
        DbContextFactory.InstallStoredEvidenceFixtures(db);
        return db;
    }

    private static SubjectDriverContext Subjects(AppDbContext db) => new(db, new FeatureFlagEligibility(db));

    private static async Task ApplyAsync(DbContextOptions<AppDbContext> options, long customerId)
    {
        await using var db = Demo(options, null);
        var applied = await new FieldExclusionService(db, TimeProvider.System).ApplyAsync(Guid.NewGuid(),
            new AdminApplyFieldExclusionRequest(customerId, DateTimeOffset.UtcNow.AddDays(-1), "Synthetic request."), Ct);
        Assert.False(applied.AlreadyApplied);
    }

    private sealed record Seed(Guid UserId, Guid WeekId);

    /// <summary>
    /// One Series, one current Week, one official race. Car 1: the Demo Driver at 110, four other
    /// Drivers at 100–120, the excluded Driver at 90 and a second excluded Driver at 125. Car 2: the
    /// excluded Driver alone, at 95, in a second split. With <paramref name="secondWeek"/>, a following
    /// Week whose Field doesn't hold the excluded Driver.
    /// </summary>
    private static async Task<Seed> SeedAsync(DbContextOptions<AppDbContext> options, bool secondWeek = false)
    {
        await using var db = Demo(options, null);
        db.FeatureFlags.Add(new() { Key = "iracing-demo", Name = "Synthetic preview", IsEnabled = true, MinimumRole = "Standard" });
        var userId = Guid.NewGuid();
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3);
        db.Users.Add(new ApplicationUser { Id = userId, DisplayName = "Synthetic User", UserName = "synthetic@example.invalid",
            NormalizedUserName = "SYNTHETIC@EXAMPLE.INVALID", Email = "synthetic@example.invalid",
            NormalizedEmail = "SYNTHETIC@EXAMPLE.INVALID", EmailConfirmed = true });
        db.Series.Add(new Series { Id = 1, Name = "Synthetic Series" });
        db.Seasons.Add(new Season { Id = 10, SeriesId = 1, Year = 2026, Quarter = 4, Active = true });
        db.Cars.AddRange(new Car { Id = 1, Name = "Synthetic Car", NameAbbreviated = "S1" },
            new Car { Id = 2, Name = "Second Synthetic Car", NameAbbreviated = "S2" });
        db.CarClasses.Add(new CarClass { Id = 1, Name = "Synthetic Class", ShortName = "S" });
        db.Tracks.Add(new Track { Id = 101, Name = "Synthetic venue", ConfigName = "Full" });
        var week = new Week { Id = Guid.NewGuid(), SeasonId = 10, RaceWeekIndex = 0, TrackId = 101, StartDate = start,
            EndTime = new DateTimeOffset(start.AddDays(7).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) };
        db.Weeks.Add(week);
        var race = new Subsession { Id = FieldSubsession, SeasonId = 10, WeekId = week.Id, TrackId = 101, RaceWeekIndex = 0,
            OfficialSession = true, EventStrengthOfField = 2500 };
        (long CustId, int Car, double Lap, int Finish)[] field =
        [
            (Excluded, 1, 90, 1), (1000, 1, 100, 2), (1001, 1, 105, 3), (DemoData.DriverCustId, 1, 110, 4),
            (1002, 1, 115, 5), (1003, 1, 120, 6), (OtherExcluded, 1, 125, 7),
        ];
        db.SubsessionResults.AddRange(field.Select(r => Result(race, r.CustId, r.Car, r.Lap, r.Finish)));
        // The excluded Driver's Car 2 result is in a second split of the same Week.
        var split = new Subsession { Id = FieldSubsession + 1, SeasonId = 10, WeekId = week.Id, TrackId = 101,
            RaceWeekIndex = 0, OfficialSession = true, EventStrengthOfField = 1800 };
        db.SubsessionResults.Add(Result(split, Excluded, 2, 95, 1));
        if (secondWeek)
        {
            var next = new Week { Id = Guid.NewGuid(), SeasonId = 10, RaceWeekIndex = 1, TrackId = 101,
                StartDate = start.AddDays(7), EndTime = new DateTimeOffset(start.AddDays(14).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) };
            db.Weeks.Add(next);
            var other = new Subsession { Id = FieldSubsession + 2, SeasonId = 10, WeekId = next.Id, TrackId = 101,
                RaceWeekIndex = 1, OfficialSession = true, EventStrengthOfField = 2000 };
            (long CustId, double Lap)[] nextField = [(1000, 100), (1001, 105), (DemoData.DriverCustId, 110), (1002, 115), (1003, 120)];
            db.SubsessionResults.AddRange(nextField.Select((r, i) => Result(other, r.CustId, 1, r.Lap, i + 1)));
        }
        await db.SaveChangesAsync(Ct);
        return new(userId, week.Id);
    }

    private static SubsessionResult Result(Subsession race, long custId, int carId, double lap, int finish) => new()
    {
        Subsession = race, CustId = custId, CarId = carId, CarClassId = 1, BestLapSeconds = lap,
        FinishPosition = finish, DisplayName = $"Synthetic Driver {custId}",
    };

    /// <summary>A User holding a verified Driver grant with Personal Analytics Consent.</summary>
    private static async Task<Guid> SeedVerifiedUserAsync(DbContextOptions<AppDbContext> options, long customerId)
    {
        await using var db = Demo(options, null);
        var user = new ApplicationUser { Id = Guid.NewGuid(), DisplayName = "Verified Driver",
            UserName = "verified@example.invalid", Email = "verified@example.invalid" };
        var proof = new DriverProofReceipt { Id = Guid.NewGuid(), UserId = user.Id, CustomerId = checked((int)customerId),
            Provenance = DataProvenance.Demo, VerifiedAt = DateTimeOffset.UtcNow.AddDays(-30), Authority = "controlled-synthetic" };
        db.Users.Add(user);
        db.DriverProofReceipts.Add(proof);
        db.DriverAuthorizationGrants.Add(new DriverAuthorizationGrant { Id = Guid.NewGuid(), UserId = user.Id,
            CustomerId = checked((int)customerId), Provenance = DataProvenance.Demo, ProofReceiptId = proof.Id, ProofValid = true,
            PersonalConsentVersion = DriverAuthorizationPolicy.PersonalConsentVersion });
        await db.SaveChangesAsync(Ct);
        return user.Id;
    }
}
