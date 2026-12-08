using ApexRacers.Core;
using ApexRacers.Core.Models;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>Issue #631: one operation removes everything a given User owns. The completed-DeleteUser
/// cleanup uses it, and a User with no Driver grant can use it too. Rows are seeded directly, so the
/// operation's own selection is what is observed: no grant-closure trigger or earlier cleanup step
/// has removed anything first.</summary>
public sealed class UserOwnedDataRemovalTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Removes_exactly_the_Users_owned_data_and_leaves_other_Users_alone()
    {
        await using var db = DbContextFactory.Create(DataProvenance.Demo);
        var removed = await SeedUserAsync(db, 1001);
        var other = await SeedUserAsync(db, 1002);
        var third = await SeedUserAsync(db, 1003);

        var toOther = Reference(removed.GrantId, other.GrantId);
        var fromOther = Reference(other.GrantId, removed.GrantId);
        var unrelated = Reference(other.GrantId, third.GrantId);
        db.AddRange(toOther, fromOther, unrelated);
        var followsOther = Follow(removed.GrantId, other.GrantId);
        var followedByOther = Follow(other.GrantId, removed.GrantId);
        var unrelatedFollow = Follow(other.GrantId, third.GrantId);
        db.AddRange(followsOther, followedByOther, unrelatedFollow);
        var removedLap = Lap(removed.UserId);
        var otherLap = Lap(other.UserId);
        db.UploadedLaps.AddRange(removedLap, otherLap);
        var due = Upload(db, removed.UserId, unavailableAt: Now.AddDays(-8), removalDueAt: Now.AddDays(-1));
        var dormant = Upload(db, removed.UserId, unavailableAt: Now.AddDays(-1), removalDueAt: Now.AddDays(89));
        var otherDue = Upload(db, other.UserId, unavailableAt: Now.AddDays(-8), removalDueAt: Now.AddDays(-1));
        await db.SaveChangesAsync(Ct);
        db.ChangeTracker.Clear();

        await new EvidenceCopyLifecycle(db, new Clock()).RemoveUserAsync(removed.UserId, Ct);
        db.ChangeTracker.Clear();

        Assert.Equal([unrelated.TokenHash],
            await db.Set<ScopedDriverReference>().Select(r => r.TokenHash).ToListAsync(Ct));
        Assert.Equal([unrelatedFollow.Id], await db.Set<PrivateDriverFollow>().Select(f => f.Id).ToListAsync(Ct));
        Assert.Equal([otherLap.Id], await db.UploadedLaps.IgnoreQueryFilters().Select(l => l.Id).ToListAsync(Ct));

        // A due private upload copy goes with its verified-removal receipt; one still inside its
        // dormant grace keeps its own deadline, exactly as the cleanup pass treats it.
        Assert.Equal(new[] { dormant.SessionId, otherDue.SessionId }.Order(),
            (await db.PrivateUploadSessions.Select(s => s.Id).ToListAsync(Ct)).Order());
        Assert.NotNull((await db.EvidenceCopyMarkers.SingleAsync(c => c.Id == due.MarkerId, Ct)).VerifiedRemovedAt);
        Assert.Null((await db.EvidenceCopyMarkers.SingleAsync(c => c.Id == dormant.MarkerId, Ct)).VerifiedRemovedAt);
        Assert.Null((await db.EvidenceCopyMarkers.SingleAsync(c => c.Id == otherDue.MarkerId, Ct)).VerifiedRemovedAt);

        Assert.Equal(new[] { other.UserId, third.UserId }.Order(), (await db.Users.Select(u => u.Id).ToListAsync(Ct)).Order());

        // Retained minimal metadata: the grant stays, and the proof receipt stays with its authority blanked.
        Assert.True(await db.DriverAuthorizationGrants.AnyAsync(g => g.Id == removed.GrantId, Ct));
        Assert.Equal(string.Empty, (await db.DriverProofReceipts.SingleAsync(p => p.UserId == removed.UserId, Ct)).Authority);
        Assert.Equal("controlled-synthetic", (await db.DriverProofReceipts.SingleAsync(p => p.UserId == other.UserId, Ct)).Authority);
    }

    [Fact]
    public async Task Removes_a_User_who_holds_no_Driver_grant()
    {
        await using var db = DbContextFactory.Create(DataProvenance.Demo);
        var keeper = await SeedUserAsync(db, 1002);
        var grantless = new ApplicationUser { Id = Guid.NewGuid(), DisplayName = "Grantless", UserName = "grantless@example.test", Email = "grantless@example.test" };
        db.Users.Add(grantless);
        var grantlessLap = Lap(grantless.Id);
        var keeperLap = Lap(keeper.UserId);
        db.UploadedLaps.AddRange(grantlessLap, keeperLap);
        await db.SaveChangesAsync(Ct);
        db.ChangeTracker.Clear();

        await new EvidenceCopyLifecycle(db, new Clock()).RemoveUserAsync(grantless.Id, Ct);
        db.ChangeTracker.Clear();

        Assert.Equal([keeper.UserId], await db.Users.Select(u => u.Id).ToListAsync(Ct));
        Assert.Equal([keeperLap.Id], await db.UploadedLaps.IgnoreQueryFilters().Select(l => l.Id).ToListAsync(Ct));
    }

    [Fact]
    public async Task Cleanup_pass_removes_every_User_whose_DeleteUser_completed_in_one_pass()
    {
        await using var db = DbContextFactory.Create(DataProvenance.Demo);
        var first = await SeedUserAsync(db, 1001);
        var second = await SeedUserAsync(db, 1002);
        var pending = await SeedUserAsync(db, 1003);
        var bystander = await SeedUserAsync(db, 1004);
        db.DriverLifecycleOperations.AddRange(DeleteUser(first.GrantId, Now), DeleteUser(second.GrantId, Now),
            DeleteUser(pending.GrantId, completedAt: null));
        var firstFollow = Follow(first.GrantId, bystander.GrantId);
        var secondFollow = Follow(bystander.GrantId, second.GrantId);
        var keptFollow = Follow(pending.GrantId, bystander.GrantId);
        db.AddRange(firstFollow, secondFollow, keptFollow);
        var keptLaps = new[] { Lap(pending.UserId), Lap(bystander.UserId) };
        db.UploadedLaps.AddRange([Lap(first.UserId), Lap(second.UserId), .. keptLaps]);
        await db.SaveChangesAsync(Ct);
        db.ChangeTracker.Clear();

        await new EvidenceCopyLifecycle(db, new Clock()).ReconcileAsync(Ct);
        db.ChangeTracker.Clear();

        Assert.Equal(new[] { pending.UserId, bystander.UserId }.Order(), (await db.Users.Select(u => u.Id).ToListAsync(Ct)).Order());
        Assert.Equal([keptFollow.Id], await db.Set<PrivateDriverFollow>().Select(f => f.Id).ToListAsync(Ct));
        Assert.Equal(keptLaps.Select(l => l.Id).Order(),
            (await db.UploadedLaps.IgnoreQueryFilters().Select(l => l.Id).ToListAsync(Ct)).Order());
        Assert.Equal(2, await db.DriverProofReceipts.CountAsync(p => p.Authority == string.Empty, Ct));
    }

    private static DriverLifecycleOperation DeleteUser(Guid grantId, DateTimeOffset? completedAt) => new()
    {
        Id = Guid.NewGuid(), GrantId = grantId, Kind = DriverLifecycleKind.DeleteUser, OriginalLossAt = Now.AddDays(-7),
        AppliedRevision = 2, PrimaryAppliedAt = Now.AddDays(-7), CompletedAt = completedAt
    };

    private static async Task<(Guid UserId, Guid GrantId)> SeedUserAsync(AppDbContext db, int customerId)
    {
        var user = new ApplicationUser { Id = Guid.NewGuid(), DisplayName = $"User {customerId}", UserName = $"{customerId}@example.test", Email = $"{customerId}@example.test" };
        var proof = new DriverProofReceipt
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = customerId, Provenance = DataProvenance.Demo,
            VerifiedAt = Now.AddDays(-30), Authority = "controlled-synthetic"
        };
        var grant = new DriverAuthorizationGrant
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = customerId, Provenance = DataProvenance.Demo,
            ProofReceiptId = proof.Id, ProofValid = true, PersonalConsentVersion = DriverAuthorizationPolicy.PersonalConsentVersion
        };
        db.Users.Add(user);
        db.DriverProofReceipts.Add(proof);
        db.DriverAuthorizationGrants.Add(grant);
        await db.SaveChangesAsync(Ct);
        return (user.Id, grant.Id);
    }

    private static ScopedDriverReference Reference(Guid recipient, Guid target) => new()
    {
        TokenHash = Convert.ToHexString(Guid.NewGuid().ToByteArray()) + Convert.ToHexString(Guid.NewGuid().ToByteArray()),
        RecipientGrantId = recipient, RecipientRevision = 1, TargetGrantId = target, TargetRevision = 1,
        Purpose = DriverReferencePurpose.Detail, Provenance = DataProvenance.Demo, CreatedAt = Now, ExpiresAt = Now.AddMinutes(15)
    };

    private static PrivateDriverFollow Follow(Guid recipient, Guid target) => new()
    {
        Id = Guid.NewGuid(), RecipientGrantId = recipient, TargetGrantId = target, Provenance = DataProvenance.Demo, CreatedAt = Now
    };

    private static UploadedLap Lap(Guid userId) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, CarId = 1, TrackId = 1, LapTimeSeconds = 90, RecordedAt = Now.AddDays(-3)
    };

    private static (Guid SessionId, Guid MarkerId) Upload(AppDbContext db, Guid userId, DateTimeOffset unavailableAt, DateTimeOffset removalDueAt)
    {
        var marker = new EvidenceCopyMarker
        {
            Id = Guid.NewGuid(), PurposeId = Guid.NewGuid(), Generation = 1, Provenance = DataProvenance.Demo,
            Kind = EvidenceCopyKind.PrivateUpload, KeyHash = new string('A', 64), Version = 1,
            OriginalAcquiredAt = Now.AddDays(-30), UnavailableAt = unavailableAt, RemovalDueAt = removalDueAt
        };
        var session = new PrivateUploadSession
        {
            Id = Guid.NewGuid(), UserId = userId, CustomerId = 1, Provenance = DataProvenance.Demo, EvidenceCopyId = marker.Id,
            CarId = 1, TrackId = 1, RecordedAt = Now.AddDays(-30)
        };
        db.EvidenceCopyMarkers.Add(marker);
        db.PrivateUploadSessions.Add(session);
        return (session.Id, marker.Id);
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

/// <summary>The same operation against the migrated PostgreSQL schema, where the User erasure trigger
/// (<c>check_user_erasure</c>) decides whether the User row may go. It refuses the row while any
/// grant is open or has no completed User-wide deletion, while a publication admission on those
/// grants is unfinished, or while an unfinished publication release names the User as recipient or
/// dependency. These tests pin the grant condition: a grantless User named by no release goes, and
/// an open grant refuses the removal.</summary>
[Collection(PostgreSqlCollection.Name)]
public sealed class UserOwnedDataRemovalPostgreSqlTests(PostgreSqlFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Removes_a_grantless_User_and_their_cascading_account_stores()
    {
        await using var db = await MigratedAsync();
        var grantless = User("grantless");
        var keeper = User("keeper");
        db.Users.AddRange(grantless, keeper);
        db.RefreshTokens.AddRange(Token(grantless.Id), Token(keeper.Id));
        await db.SaveChangesAsync(Ct);
        db.ChangeTracker.Clear();

        await new EvidenceCopyLifecycle(db, TimeProvider.System).RemoveUserAsync(grantless.Id, Ct);

        Assert.Equal([keeper.Id], await db.Users.Select(u => u.Id).ToListAsync(Ct));
        Assert.Equal([keeper.Id], await db.RefreshTokens.Select(t => t.UserId).ToListAsync(Ct));
    }

    [Fact]
    public async Task Refuses_a_User_whose_grant_has_no_completed_User_wide_deletion_and_removes_nothing()
    {
        await using var db = await MigratedAsync();
        var user = User("granted");
        var proof = new DriverProofReceipt
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2001, Provenance = DataProvenance.Demo,
            VerifiedAt = DateTimeOffset.UtcNow.AddDays(-1), Authority = "controlled-synthetic"
        };
        db.Users.Add(user);
        db.RefreshTokens.Add(Token(user.Id));
        db.DriverProofReceipts.Add(proof);
        db.DriverAuthorizationGrants.Add(new DriverAuthorizationGrant
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2001, Provenance = DataProvenance.Demo,
            ProofReceiptId = proof.Id, ProofValid = true, PersonalConsentVersion = DriverAuthorizationPolicy.PersonalConsentVersion
        });
        await db.SaveChangesAsync(Ct);
        db.ChangeTracker.Clear();

        var refused = await Assert.ThrowsAsync<PostgresException>(
            () => new EvidenceCopyLifecycle(db, TimeProvider.System).RemoveUserAsync(user.Id, Ct));

        Assert.Equal(PostgresErrorCodes.CheckViolation, refused.SqlState);
        Assert.True(await db.Users.AnyAsync(u => u.Id == user.Id, Ct));
        Assert.Single(await db.RefreshTokens.Where(t => t.UserId == user.Id).ToListAsync(Ct));
        Assert.Equal("controlled-synthetic", (await db.DriverProofReceipts.SingleAsync(p => p.Id == proof.Id, Ct)).Authority);
    }

    private async Task<AppDbContext> MigratedAsync()
    {
        var options = await postgres.CreateOptionsAsync(Ct);
        await using (var setup = new AppDbContext(options))
        {
            await setup.Database.EnsureDeletedAsync(Ct);
            await setup.Database.MigrateAsync(Ct);
        }
        return new AppDbContext(options, new IRacingDataScope(DataProvenance.Demo));
    }

    private static ApplicationUser User(string name) => new()
    {
        Id = Guid.NewGuid(), DisplayName = name, UserName = $"{name}@example.test", Email = $"{name}@example.test"
    };

    private static RefreshToken Token(Guid userId) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, TokenHash = Convert.ToHexString(Guid.NewGuid().ToByteArray()),
        CreatedAt = DateTimeOffset.UtcNow, ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
    };
}
