using ApexRacers.Api.Services;
using ApexRacers.Core;
using ApexRacers.Core.Models;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>
/// The account-deletion module (#632) against migrated PostgreSQL: due-at comparisons are
/// <see cref="DateTimeOffset"/> queries, and removal runs into the production <c>user_erasure</c>
/// fence and the cascading foreign keys, none of which SQLite reproduces.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public sealed class AccountDeletionServiceTests(PostgreSqlFixture postgres)
{
    private const string Password = "Pass1234";
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_request_puts_the_account_into_Pending_Deletion_for_seven_days_and_signs_out_every_session()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("leaving");
        await h.Tokens.IssueAsync(user.Id, Ct);
        await h.Tokens.IssueAsync(user.Id, Ct);
        h.Db.KnownDevices.Add(Device(user.Id));
        await h.Db.SaveChangesAsync(Ct);

        var dueAt = await h.Service.RequestAsync(user.Id, Password, "  LEAVING@example.test ", Ct);

        Assert.Equal(Start + TimeSpan.FromDays(7), dueAt);
        Assert.Equal(dueAt, await h.Service.PendingDueAtAsync(user.Id, Ct));
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((user.Id, Start, AccountDeletionSource.SelfService), (request.UserId, request.RequestedAt, request.Source));
        Assert.Null(request.RequestedByAdminId);
        Assert.All(await h.Db.RefreshTokens.AsNoTracking().ToListAsync(Ct), t => Assert.NotNull(t.RevokedAt));
        Assert.Empty(await h.Db.KnownDevices.AsNoTracking().ToListAsync(Ct));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("WrongPass")]
    public async Task A_wrong_password_is_refused_and_records_nothing(string? password)
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("careful");
        await h.Tokens.IssueAsync(user.Id, Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestAsync(user.Id, password, user.Email, Ct));

        Assert.Equal(AccountDeletionService.PasswordRefused, refused.Message);
        await AssertNothingRecordedAsync(h, user.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("someone-else@example.test")]
    public async Task A_wrong_typed_email_is_refused_and_records_nothing(string? typed)
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("typo");
        await h.Tokens.IssueAsync(user.Id, Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestAsync(user.Id, Password, typed, Ct));

        Assert.Equal(AccountDeletionService.EmailMismatch, refused.Message);
        await AssertNothingRecordedAsync(h, user.Id);
    }

    [Fact]
    public async Task The_only_Admin_is_refused_and_records_nothing()
    {
        await using var h = await HarnessAsync();
        var admin = await h.UserAsync("sole-admin", "Admin");
        await h.UserAsync("standard");
        await h.Tokens.IssueAsync(admin.Id, Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestAsync(admin.Id, Password, admin.Email, Ct));

        Assert.Equal(AccountDeletionService.LastAdmin, refused.Message);
        await AssertNothingRecordedAsync(h, admin.Id);
    }

    [Fact]
    public async Task An_Admin_can_leave_while_another_Admin_remains_but_the_last_one_cannot_follow()
    {
        await using var h = await HarnessAsync();
        var first = await h.UserAsync("first-admin", "Admin");
        var second = await h.UserAsync("second-admin", "Admin");

        await h.Service.RequestAsync(first.Id, Password, first.Email, Ct);

        // The first Admin is pending, so the second is now the only operator left.
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestAsync(second.Id, Password, second.Email, Ct));
        Assert.Equal(AccountDeletionService.LastAdmin, refused.Message);
        Assert.Null(await h.Service.PendingDueAtAsync(second.Id, Ct));
    }

    [Fact]
    public async Task A_User_holding_a_Driver_grant_is_refused_and_records_nothing()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("linked");
        var proof = new DriverProofReceipt
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2001, Provenance = DataProvenance.Demo,
            VerifiedAt = Start.AddDays(-1), Authority = "controlled-synthetic",
        };
        h.Db.DriverProofReceipts.Add(proof);
        h.Db.DriverAuthorizationGrants.Add(new DriverAuthorizationGrant
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2001, Provenance = DataProvenance.Demo,
            ProofReceiptId = proof.Id, ProofValid = true, PersonalConsentVersion = DriverAuthorizationPolicy.PersonalConsentVersion,
        });
        await h.Db.SaveChangesAsync(Ct);
        await h.Tokens.IssueAsync(user.Id, Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestAsync(user.Id, Password, user.Email, Ct));

        Assert.Equal(AccountDeletionService.HoldsDriverGrant, refused.Message);
        await AssertNothingRecordedAsync(h, user.Id);
    }

    [Fact]
    public async Task Asking_again_while_pending_keeps_the_original_due_date()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("twice");
        var first = await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        h.Clock.Advance(TimeSpan.FromDays(2));
        var second = await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        Assert.Equal(first, second);
        Assert.Single(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct));
    }

    [Fact]
    public async Task A_cancelled_request_ends_Pending_Deletion_and_is_never_acted_on()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("changed-mind");
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        h.Clock.Advance(TimeSpan.FromDays(3));
        await h.Service.CancelAsync(user.Id, Ct);

        Assert.Null(await h.Service.PendingDueAtAsync(user.Id, Ct));
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(Start + TimeSpan.FromDays(3), request.CancelledAt);

        h.Clock.Advance(TimeSpan.FromDays(30));
        Assert.Equal(0, await h.RemoveDueAsync());
        Assert.True(await h.Db.Users.AnyAsync(u => u.Id == user.Id, Ct));
        Assert.Null((await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct)).StartedAt);
    }

    [Fact]
    public async Task Cancelling_with_nothing_pending_changes_nothing()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("never-asked");

        await h.Service.CancelAsync(user.Id, Ct);

        Assert.Empty(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct));
    }

    [Fact]
    public async Task A_request_already_claimed_by_the_cleanup_pass_cannot_be_cancelled()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("too-late");
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        await h.Db.AccountDeletionRequests.ExecuteUpdateAsync(u => u.SetProperty(r => r.StartedAt, Start), Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => h.Service.CancelAsync(user.Id, Ct));

        Assert.Equal(AccountDeletionService.AlreadyStarted, refused.Message);
        Assert.NotNull(await h.Service.PendingDueAtAsync(user.Id, Ct));
    }

    [Fact]
    public async Task A_request_that_is_not_due_yet_removes_nothing()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("waiting");
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        h.Clock.Advance(TimeSpan.FromDays(7) - TimeSpan.FromSeconds(1));

        Assert.Equal(0, await h.RemoveDueAsync());
        Assert.True(await h.Db.Users.AnyAsync(u => u.Id == user.Id, Ct));
        Assert.Null((await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct)).StartedAt);
    }

    [Fact]
    public async Task A_due_request_removes_a_grantless_account_and_its_address_can_register_again()
    {
        await using var h = await HarnessAsync();
        var leaving = await h.UserAsync("gone");
        var staying = await h.UserAsync("staying");
        await h.Service.RequestAsync(leaving.Id, Password, leaving.Email, Ct);

        h.Clock.Advance(TimeSpan.FromDays(7));

        Assert.Equal(1, await h.RemoveDueAsync());
        Assert.Equal([staying.Id], await h.Db.Users.AsNoTracking().Select(u => u.Id).ToListAsync(Ct));
        Assert.Empty(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct));

        var again = await h.UserAsync("gone");
        Assert.NotEqual(leaving.Id, again.Id);
        Assert.Null(await h.Service.PendingDueAtAsync(again.Id, Ct));
    }

    [Fact]
    public async Task A_removal_the_database_refuses_stays_pending_marked_stuck_and_is_retried()
    {
        await using var h = await HarnessAsync();
        var refused = await h.UserAsync("refused");
        var removable = await h.UserAsync("removable");
        await h.Service.RequestAsync(refused.Id, Password, refused.Email, Ct);
        await h.Service.RequestAsync(removable.Id, Password, removable.Email, Ct);
        // A fixture-only fence standing in for user_erasure refusing the row (an unfinished
        // publication release naming the User, say), so the stuck path runs without a topology.
        // A function body can't take a bound parameter; the only value spliced in is a Guid.
        var fence = $"""
            CREATE FUNCTION identity.refuse_one_user() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF OLD."Id" = '{refused.Id:D}' THEN RAISE EXCEPTION 'synthetic refusal' USING ERRCODE = '23514'; END IF;
                RETURN OLD;
            END $$;
            CREATE TRIGGER refuse_one_user BEFORE DELETE ON identity."Users"
            FOR EACH ROW EXECUTE FUNCTION identity.refuse_one_user();
            """;
        await h.Db.Database.ExecuteSqlRawAsync(fence, Ct);
        h.Clock.Advance(TimeSpan.FromDays(8));

        Assert.Equal(1, await h.RemoveDueAsync());

        Assert.False(await h.Db.Users.AnyAsync(u => u.Id == removable.Id, Ct));
        var stuck = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((refused.Id, (DateTimeOffset?)null, Start + TimeSpan.FromDays(8)), (stuck.UserId, stuck.StartedAt, stuck.StuckAt));
        Assert.Equal("The database refused the account removal (SQLSTATE 23514).", stuck.StuckCause);
        Assert.NotNull(await h.Service.PendingDueAtAsync(refused.Id, Ct));

        await h.Db.Database.ExecuteSqlRawAsync("""DROP TRIGGER refuse_one_user ON identity."Users";""", Ct);
        Assert.Equal(1, await h.RemoveDueAsync());
        Assert.Empty(await h.Db.Users.AsNoTracking().ToListAsync(Ct));
    }

    [Fact]
    public async Task A_due_request_whose_User_has_since_gained_a_grant_is_left_for_the_lifecycle_path()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("linked-later");
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        var proof = new DriverProofReceipt
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2002, Provenance = DataProvenance.Demo,
            VerifiedAt = Start, Authority = "controlled-synthetic",
        };
        h.Db.DriverProofReceipts.Add(proof);
        h.Db.DriverAuthorizationGrants.Add(new DriverAuthorizationGrant
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2002, Provenance = DataProvenance.Demo,
            ProofReceiptId = proof.Id, ProofValid = true, PersonalConsentVersion = DriverAuthorizationPolicy.PersonalConsentVersion,
        });
        await h.Db.SaveChangesAsync(Ct);
        h.Clock.Advance(TimeSpan.FromDays(8));

        Assert.Equal(0, await h.RemoveDueAsync());

        Assert.True(await h.Db.Users.AnyAsync(u => u.Id == user.Id, Ct));
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(((DateTimeOffset?)null, (DateTimeOffset?)null), (request.StartedAt, request.StuckAt));
    }

    private static async Task AssertNothingRecordedAsync(Harness h, Guid userId)
    {
        Assert.Empty(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct));
        Assert.Null(await h.Service.PendingDueAtAsync(userId, Ct));
        Assert.All(await h.Db.RefreshTokens.AsNoTracking().Where(t => t.UserId == userId).ToListAsync(Ct),
            t => Assert.Null(t.RevokedAt));
    }

    private static KnownDevice Device(Guid userId) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, TokenHash = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
        CreatedAt = Start, LastSeenAt = Start, ExpiresAt = Start.AddDays(90),
    };

    private async Task<Harness> HarnessAsync()
    {
        var options = await postgres.CreateOptionsAsync(Ct);
        await using (var setup = new AppDbContext(options))
        {
            await setup.Database.EnsureDeletedAsync(Ct);
            await setup.Database.MigrateAsync(Ct);
        }

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped(_ => new AppDbContext(options, new IRacingDataScope(DataProvenance.Demo)));
        services.AddIdentityCore<ApplicationUser>(o =>
        {
            o.Password.RequireDigit = false;
            o.Password.RequiredLength = 4;
            o.Password.RequireNonAlphanumeric = false;
            o.Password.RequireUppercase = false;
            o.User.RequireUniqueEmail = true;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<AppDbContext>();
        var provider = services.BuildServiceProvider();
        var scope = provider.CreateAsyncScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in new[] { "Standard", "Admin" })
            Assert.True((await roles.CreateAsync(new IdentityRole<Guid>(role))).Succeeded);

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var clock = new SettableClock(Start);
        var tokens = new RefreshTokenStore(db, clock, NullLogger<RefreshTokenStore>.Instance);
        var devices = new KnownDeviceStore(db, clock, SignInThrottle.Defaults);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return new Harness(provider, scope, db, users, clock, tokens,
            new AccountDeletionService(db, users, tokens, devices, clock));
    }

    private sealed record Harness(
        ServiceProvider Provider,
        AsyncServiceScope Scope,
        AppDbContext Db,
        UserManager<ApplicationUser> Users,
        SettableClock Clock,
        RefreshTokenStore Tokens,
        AccountDeletionService Service) : IAsyncDisposable
    {
        public async Task<ApplicationUser> UserAsync(string name, string role = "Standard")
        {
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(), DisplayName = name, UserName = $"{name}@example.test",
                Email = $"{name}@example.test", EmailConfirmed = true,
            };
            Assert.True((await Users.CreateAsync(user, Password)).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, role)).Succeeded);
            return user;
        }

        public Task<int> RemoveDueAsync() =>
            Service.RemoveDueAsync(new EvidenceCopyLifecycle(Db, Clock), Ct);

        public async ValueTask DisposeAsync()
        {
            await Scope.DisposeAsync();
            await Provider.DisposeAsync();
        }
    }

    private sealed class SettableClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }
}
