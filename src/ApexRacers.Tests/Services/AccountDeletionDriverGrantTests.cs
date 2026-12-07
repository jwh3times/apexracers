using ApexRacers.Api.Services;
using ApexRacers.Core;
using ApexRacers.Core.Models;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>
/// Account deletion for a User who holds Driver grants (#634) against migrated PostgreSQL, with a
/// controllable enforcement journal: Driver access stops at the request, cancelling keeps the
/// grants, and a due request starts the User-wide <c>DeleteUser</c> operation journal-first.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public sealed class AccountDeletionDriverGrantTests(PostgreSqlFixture postgres)
{
    private const string Password = "Pass1234";
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DriverConsent Personal = new(DriverAuthorizationPolicy.PersonalConsentVersion);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Driver_access_stops_at_the_request_and_a_cancel_restores_it_with_the_grant_untouched()
    {
        await using var h = await HarnessAsync();
        var (user, scope) = await h.LinkedUserAsync("linked", 3001);
        var access = await h.Authority.ResolveAsync(scope, DriverConsentScope.Personal, Ct);
        Assert.NotNull(access);
        Assert.NotNull(await h.Store.AdmitAsync(access, Guid.NewGuid(), h.Journal, Ct));

        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        Assert.Null(await h.Authority.ResolveAsync(scope, DriverConsentScope.Personal, Ct));
        Assert.Null(await h.Store.ResolveAsync(scope, DriverConsentScope.Personal, Ct));
        Assert.Null(await h.Store.AdmitAsync(access, Guid.NewGuid(), h.Journal, Ct));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Store.CommitCopyAsync(access, "synthetic copy", h.Journal, Ct));
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.Authority.GrantAsync(scope, Personal, Ct));

        h.Clock.Advance(TimeSpan.FromDays(3));
        await h.Service.CancelAsync(user.Id, Ct);

        Assert.Equal(access, await h.Authority.ResolveAsync(scope, DriverConsentScope.Personal, Ct));
        Assert.NotNull(await h.Store.AdmitAsync(access, Guid.NewGuid(), h.Journal, Ct));
        await h.Store.CommitCopyAsync(access, "synthetic copy", h.Journal, Ct);
        Assert.Empty(await h.Db.DriverLifecycleOperations.AsNoTracking().ToListAsync(Ct));
    }

    [Fact]
    public async Task A_due_request_starts_DeleteUser_journal_first_and_the_cleanup_then_removes_the_account()
    {
        await using var h = await HarnessAsync();
        var (user, scope) = await h.LinkedUserAsync("leaving", 3002);
        var (staying, stayingScope) = await h.LinkedUserAsync("staying", 3003);
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);

        h.Clock.Advance(TimeSpan.FromDays(7) - TimeSpan.FromSeconds(1));
        Assert.Equal(new AccountDeletionProgress(0, 0), await h.RunCleanupAsync());
        Assert.Empty(h.Journal.Intents);

        h.Clock.Advance(TimeSpan.FromSeconds(1));
        var graceEnd = Start + TimeSpan.FromDays(7);
        Assert.Equal(new AccountDeletionProgress(0, 1), await h.RunCleanupAsync());

        // Journal first: the User-wide veto carries the request's identity and the grace end as its loss clock.
        var intent = Assert.Single(h.Journal.Intents.Values);
        Assert.Equal((request.Id, DriverLifecycleKind.DeleteUser, scope, graceEnd),
            (intent.OperationId, intent.Kind, intent.Scope, intent.OriginalLossAt));
        var started = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((graceEnd, (DateTimeOffset?)null), (started.StartedAt, started.StuckAt));
        var operation = await h.Db.DriverLifecycleOperations.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((request.Id, DriverLifecycleKind.DeleteUser), (operation.Id, operation.Kind));
        Assert.NotNull(operation.CompletedAt);
        // Owned live data is due within 7 days of the grace end: at most 14 days from the request.
        Assert.All(await h.Db.DriverCopyCleanups.AsNoTracking().ToListAsync(Ct),
            w => Assert.InRange(w.DueAt, graceEnd, request.RequestedAt + TimeSpan.FromDays(14)));
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => h.Service.CancelAsync(user.Id, Ct));
        Assert.Equal(AccountDeletionService.AlreadyStarted, refused.Message);

        // From here the existing cleanup removes the account and keeps only the retained metadata.
        await new EvidenceCopyLifecycle(h.Db, h.Clock).ReconcileAsync(Ct);
        Assert.Equal([staying.Id], await h.Db.Users.AsNoTracking().Select(u => u.Id).ToListAsync(Ct));
        Assert.Empty(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct));
        var retained = await h.Db.DriverAuthorizationGrants.AsNoTracking().SingleAsync(g => g.UserId == user.Id, Ct);
        Assert.Equal((false, false, (string?)null), (retained.BindingActive, retained.ProofValid, retained.PersonalConsentVersion));
        Assert.Equal(string.Empty, (await h.Db.DriverProofReceipts.AsNoTracking().SingleAsync(p => p.UserId == user.Id, Ct)).Authority);
        Assert.NotNull(await h.Authority.ResolveAsync(stayingScope, DriverConsentScope.Personal, Ct));
        Assert.Equal(new AccountDeletionProgress(0, 0), await h.RunCleanupAsync());
    }

    [Fact]
    public async Task With_the_journal_unavailable_a_due_request_stays_pending_and_stuck_and_a_later_pass_starts_it()
    {
        await using var h = await HarnessAsync();
        var (user, scope) = await h.LinkedUserAsync("journal-down", 3004);
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        h.Clock.Advance(TimeSpan.FromDays(7));
        var graceEnd = h.Clock.GetUtcNow();
        h.Journal.Available = false;

        Assert.Equal(new AccountDeletionProgress(0, 0), await h.RunCleanupAsync());

        // The journal can't say whether it recorded anything, so the request isn't handed back:
        // it stays claimed and pending, and the owner's late cancel is refused.
        var stuck = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(((DateTimeOffset?)graceEnd, (DateTimeOffset?)graceEnd, AccountDeletionCleanup.JournalUnavailable),
            (stuck.StartedAt, stuck.StuckAt, stuck.StuckCause));
        Assert.NotNull(await h.Service.PendingDueAtAsync(user.Id, Ct));
        Assert.Equal(AccountDeletionService.AlreadyStarted,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => h.Service.CancelAsync(user.Id, Ct))).Message);
        Assert.Empty(h.Journal.Intents);
        Assert.Empty(await h.Db.DriverLifecycleOperations.AsNoTracking().ToListAsync(Ct));
        var grant = await h.Db.DriverAuthorizationGrants.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((true, true), (grant.BindingActive, grant.ProofValid));
        Assert.Null(await h.Store.ResolveAsync(scope, DriverConsentScope.Personal, Ct));

        // Still unavailable on the next pass: still pending, and the stuck mark moves on with it.
        h.Clock.Advance(TimeSpan.FromMinutes(30));
        Assert.Equal(new AccountDeletionProgress(0, 0), await h.RunCleanupAsync());
        Assert.Equal(h.Clock.GetUtcNow(), (await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct)).StuckAt);

        h.Clock.Advance(TimeSpan.FromMinutes(30));
        h.Journal.Available = true;
        Assert.Equal(new AccountDeletionProgress(0, 1), await h.RunCleanupAsync());

        var resumed = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((graceEnd, (DateTimeOffset?)null, (string?)null), (resumed.StartedAt, resumed.StuckAt, resumed.StuckCause));
        // The outage doesn't push the deadlines out: the loss clock is still the grace end, so
        // owned live data stays due within 14 days of the request.
        Assert.Equal(request.DueAt, Assert.Single(h.Journal.Intents.Values).OriginalLossAt);
        Assert.All(await h.Db.DriverCopyCleanups.AsNoTracking().ToListAsync(Ct),
            w => Assert.InRange(w.DueAt, graceEnd, request.RequestedAt + TimeSpan.FromDays(14)));
        Assert.NotNull((await h.Db.DriverLifecycleOperations.AsNoTracking().SingleAsync(o => o.Id == request.Id, Ct)).CompletedAt);
        await new EvidenceCopyLifecycle(h.Db, h.Clock).ReconcileAsync(Ct);
        Assert.False(await h.Db.Users.AnyAsync(u => u.Id == user.Id, Ct));
    }

    [Fact]
    public async Task A_started_deletion_waiting_for_a_writer_is_carried_on_by_later_passes_once_it_drains()
    {
        await using var h = await HarnessAsync();
        var (user, scope) = await h.LinkedUserAsync("writer-in-flight", 3005);
        var access = (await h.Authority.ResolveAsync(scope, DriverConsentScope.Personal, Ct))!;
        var incarnation = Guid.NewGuid();
        var writer = (await h.Store.AdmitAsync(access, incarnation, h.Journal, Ct))!;
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        h.Clock.Advance(TimeSpan.FromDays(7));
        var lossAt = h.Clock.GetUtcNow();

        Assert.Equal(new AccountDeletionProgress(0, 1), await h.RunCleanupAsync());
        var operation = await h.Db.DriverLifecycleOperations.AsNoTracking().SingleAsync(Ct);
        Assert.Null(operation.CompletedAt);
        Assert.Equal(lossAt, (await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct)).StartedAt);
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.Service.CancelAsync(user.Id, Ct));

        h.Clock.Advance(TimeSpan.FromMinutes(30));
        Assert.Equal(new AccountDeletionProgress(0, 1), await h.RunCleanupAsync());
        Assert.Null((await h.Db.DriverLifecycleOperations.AsNoTracking().SingleAsync(Ct)).CompletedAt);

        // The journal goes down after it recorded the deletion: the request is never handed back
        // for cancelling, since the veto it recorded already stands.
        h.Clock.Advance(TimeSpan.FromMinutes(30));
        h.Journal.Available = false;
        Assert.Equal(new AccountDeletionProgress(0, 0), await h.RunCleanupAsync());
        var held = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((lossAt, h.Clock.GetUtcNow()), (held.StartedAt, held.StuckAt));
        Assert.Equal(AccountDeletionCleanup.JournalUnavailable, held.StuckCause);
        Assert.Equal(AccountDeletionService.AlreadyStarted,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => h.Service.CancelAsync(user.Id, Ct))).Message);
        h.Journal.Available = true;

        await h.Store.CheckpointAsync(writer.Id, incarnation, Ct);
        h.Clock.Advance(TimeSpan.FromMinutes(30));
        Assert.Equal(new AccountDeletionProgress(0, 1), await h.RunCleanupAsync());

        var completed = await h.Db.DriverLifecycleOperations.AsNoTracking().SingleAsync(Ct);
        Assert.NotNull(completed.CompletedAt);
        // Carried on, never restarted: the journal's original clock still holds.
        Assert.Equal((lossAt, lossAt), (completed.OriginalLossAt, Assert.Single(h.Journal.Intents.Values).OriginalLossAt));
        var finished = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((lossAt, (DateTimeOffset?)null), (finished.StartedAt, finished.StuckAt));
        // A completed deletion waits for the copy cleanup rather than being run again.
        Assert.Equal(new AccountDeletionProgress(0, 0), await h.RunCleanupAsync());
    }

    [Fact]
    public async Task A_failure_after_the_journal_recorded_the_deletion_keeps_it_started_and_marks_it_stuck()
    {
        await using var h = await HarnessAsync();
        var (user, _) = await h.LinkedUserAsync("half-way", 3006);
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        h.Clock.Advance(TimeSpan.FromDays(7));
        var lossAt = h.Clock.GetUtcNow();
        h.Journal.ReconcileAvailable = false;

        Assert.Equal(new AccountDeletionProgress(0, 1), await h.RunCleanupAsync());

        var stuck = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((lossAt, lossAt), (stuck.StartedAt, stuck.StuckAt));
        Assert.Equal("The User-wide deletion has started but couldn't go on this pass (InvalidOperationException).", stuck.StuckCause);
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => h.Service.CancelAsync(user.Id, Ct));
        Assert.Equal(AccountDeletionService.AlreadyStarted, refused.Message);
        Assert.Null((await h.Db.DriverLifecycleOperations.AsNoTracking().SingleAsync(Ct)).CompletedAt);

        h.Clock.Advance(TimeSpan.FromMinutes(30));
        h.Journal.ReconcileAvailable = true;
        Assert.Equal(new AccountDeletionProgress(0, 1), await h.RunCleanupAsync());

        var resumed = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((lossAt, (DateTimeOffset?)null), (resumed.StartedAt, resumed.StuckAt));
        Assert.NotNull((await h.Db.DriverLifecycleOperations.AsNoTracking().SingleAsync(Ct)).CompletedAt);
    }

    [Fact]
    public async Task A_journal_that_confirms_it_recorded_nothing_hands_the_request_back_for_cancelling()
    {
        await using var h = await HarnessAsync();
        var (user, scope) = await h.LinkedUserAsync("refused", 3007);
        var before = await h.Db.DriverAuthorizationGrants.AsNoTracking().SingleAsync(Ct);
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        h.Clock.Advance(TimeSpan.FromDays(7));
        h.Journal.RefuseAppends = true;

        Assert.Equal(new AccountDeletionProgress(0, 0), await h.RunCleanupAsync());

        var stuck = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(((DateTimeOffset?)null, h.Clock.GetUtcNow(), AccountDeletionCleanup.JournalRefused),
            (stuck.StartedAt, stuck.StuckAt, stuck.StuckCause));
        Assert.Empty(h.Journal.Intents);

        // Nothing started, so the owner can still cancel, and gets their Driver access back as it was.
        await h.Service.CancelAsync(user.Id, Ct);
        var after = await h.Db.DriverAuthorizationGrants.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((before.Id, before.Revision, true), (after.Id, after.Revision, after.BindingActive));
        Assert.NotNull(await h.Authority.ResolveAsync(scope, DriverConsentScope.Personal, Ct));
    }

    [Fact]
    public async Task A_journal_write_whose_response_is_lost_keeps_the_deletion_started()
    {
        await using var h = await HarnessAsync();
        var (user, _) = await h.LinkedUserAsync("lost-response", 3008);
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        h.Clock.Advance(TimeSpan.FromDays(7));
        var graceEnd = h.Clock.GetUtcNow();
        h.Journal.LoseNextAppendResponse = true;

        Assert.Equal(new AccountDeletionProgress(0, 0), await h.RunCleanupAsync());

        // The veto landed even though the pass never heard back, so the request can't be cancelled.
        Assert.Single(h.Journal.Intents);
        var held = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((graceEnd, graceEnd), (held.StartedAt, held.StuckAt));
        Assert.Equal("The User-wide deletion has started but couldn't go on this pass (TimeoutException).", held.StuckCause);
        Assert.Equal(AccountDeletionService.AlreadyStarted,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => h.Service.CancelAsync(user.Id, Ct))).Message);

        h.Clock.Advance(TimeSpan.FromMinutes(30));
        Assert.Equal(new AccountDeletionProgress(0, 1), await h.RunCleanupAsync());
        var completed = await h.Db.DriverLifecycleOperations.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(graceEnd, completed.OriginalLossAt);
        Assert.NotNull(completed.CompletedAt);
    }

    [Fact]
    public async Task A_journal_that_throws_on_the_User_read_keeps_the_claim_and_the_pass_goes_on()
    {
        await using var h = await HarnessAsync();
        var (holder, _) = await h.LinkedUserAsync("read-throws", 3011);
        var grantless = await h.UserAsync("grantless-alongside");
        await h.Service.RequestAsync(holder.Id, Password, holder.Email, Ct);
        await h.Service.RequestAsync(grantless.Id, Password, grantless.Email, Ct);
        h.Clock.Advance(TimeSpan.FromDays(7));
        h.Journal.Available = false;
        h.Journal.ThrowOnUserRead = true;

        // The journal can't answer at all: the holder's request stays claimed, and the other
        // due User is still removed in the same pass.
        Assert.Equal(new AccountDeletionProgress(1, 0), await h.RunCleanupAsync());
        var held = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((holder.Id, (DateTimeOffset?)h.Clock.GetUtcNow(), AccountDeletionCleanup.JournalUnavailable),
            (held.UserId, held.StartedAt, held.StuckCause));
        Assert.False(await h.Db.Users.AnyAsync(u => u.Id == grantless.Id, Ct));
    }

    [Fact]
    public async Task A_request_waits_for_a_Driver_commit_already_past_its_check()
    {
        await using var h = await HarnessAsync();
        var (user, _) = await h.LinkedUserAsync("in-flight", 3010);
        var connection = h.Db.Database.GetConnectionString();

        // Another session stands in for a copy commit that has checked the User and not yet committed.
        await using var commit = new NpgsqlConnection(connection);
        await commit.OpenAsync(Ct);
        await using var tx = await commit.BeginTransactionAsync(Ct);
        await using (var hold = new NpgsqlCommand("SELECT pg_advisory_xact_lock(370)", commit, tx))
            await hold.ExecuteNonQueryAsync(Ct);

        var request = h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        await using var probe = new NpgsqlConnection(connection);
        await probe.OpenAsync(Ct);
        var waiting = false;
        for (var attempt = 0; attempt < 100 && !waiting && !request.IsCompleted; attempt++)
        {
            await using var check = new NpgsqlCommand("""
                SELECT count(*) FROM pg_locks
                WHERE locktype = 'advisory' AND classid = 0 AND objid = 370 AND objsubid = 1 AND NOT granted
                  AND database = (SELECT oid FROM pg_database WHERE datname = current_database())
                """, probe);
            waiting = (long)(await check.ExecuteScalarAsync(Ct))! > 0;
            if (!waiting) await Task.Delay(100, Ct);
        }
        Assert.True(waiting, "The request didn't wait for the Driver coordination lock.");
        Assert.False(request.IsCompleted);

        await tx.CommitAsync(Ct);
        await request;
        Assert.NotNull(await h.Service.PendingDueAtAsync(user.Id, Ct));
    }

    [Fact]
    public async Task A_pass_skips_its_turn_while_another_host_runs_one()
    {
        await using var h = await HarnessAsync();
        var (user, _) = await h.LinkedUserAsync("overlap", 3009);
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        h.Clock.Advance(TimeSpan.FromDays(7));

        await using (var other = new NpgsqlConnection(h.Db.Database.GetConnectionString()))
        {
            await other.OpenAsync(Ct);
            await using (var hold = new NpgsqlCommand("SELECT pg_advisory_lock(634)", other))
                await hold.ExecuteNonQueryAsync(Ct);

            Assert.Equal(new AccountDeletionProgress(0, 0), await h.RunCleanupAsync());
            var untouched = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
            Assert.Equal(((DateTimeOffset?)null, (DateTimeOffset?)null), (untouched.StartedAt, untouched.StuckAt));
            Assert.Empty(h.Journal.Intents);
            // A pooled session keeps its lock past disposal, so let it go explicitly.
            await using var release = new NpgsqlCommand("SELECT pg_advisory_unlock(634)", other);
            await release.ExecuteNonQueryAsync(Ct);
        }

        Assert.Equal(new AccountDeletionProgress(0, 1), await h.RunCleanupAsync());
        Assert.Single(h.Journal.Intents);
    }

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
        services.AddDataProtection();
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
        .AddEntityFrameworkStores<AppDbContext>()
        .AddAccountDeletionCancelTokens();
        var provider = services.BuildServiceProvider();
        var scope = provider.CreateAsyncScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        Assert.True((await roles.CreateAsync(new IdentityRole<Guid>("Standard"))).Succeeded);

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var clock = new SettableClock(Start);
        var tokens = new RefreshTokenStore(db, clock, NullLogger<RefreshTokenStore>.Instance);
        var devices = new KnownDeviceStore(db, clock, SignInThrottle.Defaults);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["APP_BASE_URL"] = "https://test.apexracers.gg/" })
            .Build();
        var journal = new TestJournal();
        var proof = new SyntheticProof();
        var store = new DriverAuthorityStore(db, clock);
        var authority = new DriverAuthorization(store, journal, proof, clock);
        return new Harness(provider, scope, db, users, clock, journal, proof, store, authority,
            new AccountDeletionService(db, users, tokens, devices, new ImmediateEmailQueue(new FakeEmailSender()), config, clock),
            new AccountDeletionCleanup(db, authority, clock));
    }

    private sealed record Harness(
        ServiceProvider Provider,
        AsyncServiceScope Scope,
        AppDbContext Db,
        UserManager<ApplicationUser> Users,
        SettableClock Clock,
        TestJournal Journal,
        SyntheticProof Proof,
        DriverAuthorityStore Store,
        DriverAuthorization Authority,
        AccountDeletionService Service,
        AccountDeletionCleanup Cleanup) : IAsyncDisposable
    {
        public Task<AccountDeletionProgress> RunCleanupAsync() =>
            Cleanup.RunAsync(new EvidenceCopyLifecycle(Db, Clock), Ct);

        /// <summary>A User with a current personal grant for <paramref name="customerId"/>, made
        /// through the actual grant path with controlled synthetic proof.</summary>
        public async Task<ApplicationUser> UserAsync(string name)
        {
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(), DisplayName = name, UserName = $"{name}@example.test",
                Email = $"{name}@example.test", EmailConfirmed = true,
            };
            Assert.True((await Users.CreateAsync(user, Password)).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, "Standard")).Succeeded);
            return user;
        }

        public async Task<(ApplicationUser User, DriverScope Scope)> LinkedUserAsync(string name, int customerId)
        {
            var user = await UserAsync(name);
            var scope = new DriverScope(user.Id, customerId, DataProvenance.Demo);
            Proof.Receipt = new VerifiedDriverProof(Guid.NewGuid(), scope, Clock.GetUtcNow().AddDays(-1),
                "synthetic-test-only", "Synthetic Driver");
            await Authority.GrantAsync(scope, Personal, Ct);
            return (user, scope);
        }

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

    private sealed class SyntheticProof : IDriverOwnershipProof
    {
        public VerifiedDriverProof? Receipt { get; set; }
        public Task<VerifiedDriverProof?> VerifyAsync(DriverScope scope, CancellationToken ct = default) =>
            Task.FromResult(Receipt?.Scope == scope ? Receipt : null);
    }

    /// <summary>A journal that can be made unavailable. A User's deletion veto, once appended,
    /// is never reconciled away, as the independent journal behaves.</summary>
    private sealed class TestJournal : IDriverEnforcementJournal
    {
        public bool Available { get; set; } = true;
        /// <summary>False fails only completion, after an intent has been recorded.</summary>
        public bool ReconcileAvailable { get; set; } = true;
        /// <summary>Appends fail without writing, while reads still answer.</summary>
        public bool RefuseAppends { get; set; }
        /// <summary>The next append is written, then fails as if its response was lost.</summary>
        public bool LoseNextAppendResponse { get; set; }
        /// <summary>A User read throws rather than reporting the journal unavailable.</summary>
        public bool ThrowOnUserRead { get; set; }
        public Dictionary<Guid, DriverLifecycleIntent> Intents { get; } = [];
        // Per operation, as the independent journal keeps them per scope: one User's reconcile
        // never raises another's minimum revision.
        private Dictionary<Guid, (DriverScope Scope, long Revision)> Reconciled { get; } = [];

        public Task<DriverUserEnforcement> ReadUserAsync(Guid userId, CancellationToken ct = default) =>
            ThrowOnUserRead
                ? Task.FromException<DriverUserEnforcement>(new InvalidOperationException("The journal read failed."))
                : Task.FromResult(new DriverUserEnforcement(Available, Intents.Values.FirstOrDefault(i =>
                    i.Scope.UserId == userId && i.Kind == DriverLifecycleKind.DeleteUser)));

        public Task<DriverJournalState> ReadAsync(DriverScope scope, CancellationToken ct = default) =>
            Task.FromResult(new DriverJournalState(Available,
                Reconciled.Values.Where(r => r.Scope == scope).Select(r => r.Revision).DefaultIfEmpty().Max(),
                Intents.Values.Where(i => i.Scope == scope && !Reconciled.ContainsKey(i.OperationId)).ToList()));

        public Task<DriverLifecycleIntent> AppendAsync(DriverLifecycleIntent intent, CancellationToken ct = default)
        {
            if (!Available || RefuseAppends) throw new InvalidOperationException("Driver enforcement is unavailable.");
            if (!Intents.TryGetValue(intent.OperationId, out var previous))
                Intents.Add(intent.OperationId, previous = intent);
            if (previous.Scope != intent.Scope || previous.GrantId != intent.GrantId || previous.Kind != intent.Kind)
                throw new InvalidOperationException("Driver enforcement operation identity conflict.");
            if (LoseNextAppendResponse)
            {
                LoseNextAppendResponse = false;
                throw new TimeoutException("The journal write's response was lost.");
            }
            return Task.FromResult(previous);
        }

        public Task ReconcileAsync(DriverLifecycleIntent intent, long revision, CancellationToken ct = default)
        {
            if (!Available || !ReconcileAvailable)
                return Task.FromException(new InvalidOperationException("Driver enforcement is unavailable."));
            Reconciled[intent.OperationId] = (intent.Scope, revision);
            return Task.CompletedTask;
        }
    }
}
