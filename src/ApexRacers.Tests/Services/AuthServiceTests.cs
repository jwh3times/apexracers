using System.IdentityModel.Tokens.Jwt;
using System.Data.Common;
using System.Security.Claims;
using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using ApexRacers.Api.Services.Email;
using ApexRacers.Core;
using ApexRacers.Core.Models;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace ApexRacers.Tests.Services;

[Collection(PostgreSqlCollection.Name)]
public class AuthServiceTests(PostgreSqlFixture postgres)
{
    // ── Shared setup ─────────────────────────────────────────────────────────

    private ServiceProvider BuildProvider(
        DbContextOptions<AppDbContext>? options = null,
        IPasswordHasher<ApplicationUser>? passwordHasher = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        // Password reset tokens are produced by DataProtectorTokenProvider, which needs
        // data-protection services + the default token providers registered.
        services.AddDataProtection();
        var dbOptions = options ?? postgres.CreateOptions();
        services.AddScoped(_ => new AppDbContext(dbOptions));
        services.AddIdentityCore<ApplicationUser>(o =>
        {
            o.Password.RequireDigit = false;
            o.Password.RequiredLength = 4;
            o.Password.RequireNonAlphanumeric = false;
            o.Password.RequireUppercase = false;
            o.User.RequireUniqueEmail = true;
            // Identity's account-wide lockout stays off here exactly as it is in Program.cs.
            // Throttling is SignInThrottleStore's job now, and it counts per source address.
            o.Lockout.AllowedForNewUsers = false;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders()
        .AddAccountDeletionCancelTokens();
        // Registered after Identity so it replaces the default, letting a test observe how much
        // password work a request actually does.
        if (passwordHasher is not null)
            services.AddSingleton(passwordHasher);
        return services.BuildServiceProvider();
    }

    private static AuthService BuildService(
        ServiceProvider provider,
        IEmailSender? emailSender = null,
        TimeProvider? timeProvider = null,
        SignInThrottleOptions? throttleOptions = null)
    {
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = provider.GetRequiredService<AppDbContext>();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT_SIGNING_KEY"] = "unit-test-signing-key-minimum-32-bytes-long!",
                ["APP_BASE_URL"] = "https://test.apexracers.gg"
            })
            .Build();
        // Bound the same way production binds it, so the tests exercise the real defaults rather
        // than a second set invented here.
        var jwt = JwtSettings.FromConfiguration(config);
        var refreshTokens = new RefreshTokenStore(db, TimeProvider.System, NullLogger<RefreshTokenStore>.Instance);
        var throttle = new SignInThrottleStore(
            db,
            timeProvider ?? TimeProvider.System,
            throttleOptions ?? TestThrottleOptions,
            NullLogger<SignInThrottleStore>.Instance);
        var sender = emailSender ?? new FakeEmailSender();
        var devices = new KnownDeviceStore(
            db,
            timeProvider ?? TimeProvider.System,
            throttleOptions ?? TestThrottleOptions);
        return new AuthService(
            userManager, config, jwt, refreshTokens, sender,
            new SignInProtection(userManager, db, config, throttle, devices, new ImmediateEmailQueue(sender), NullLogger<SignInProtection>.Instance),
            devices, new DriverAuthorityStore(db, timeProvider ?? TimeProvider.System),
            new AccountDeletionService(db, userManager, refreshTokens, devices, new ImmediateEmailQueue(sender), config, timeProvider ?? TimeProvider.System));
    }

    /// <summary>
    /// The throttle policy the sign-in tests run under. Three failures per address rather than the
    /// production five, so a test that needs an exhausted allowance stays short; every other number
    /// is production's, because the rules under test are about which counter moves, not how far.
    /// </summary>
    private static readonly SignInThrottleOptions TestThrottleOptions =
        SignInThrottle.Defaults with { PerAddressMaxFailures = 3 };

    /// <summary>A stranger's address, and the account owner's. Distinct so a test can show that
    /// exhausting one leaves the other untouched.</summary>
    private const string Guesser = "203.0.113.7";
    private const string Owner = "198.51.100.20";

    private static async Task SeedRolesAsync(ServiceProvider provider)
    {
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in new[] { "Standard", "Beta", "Alpha", "Admin" })
            await roleManager.CreateAsync(new IdentityRole<Guid>(role));
    }

    /// <summary>
    /// Registers, confirms the address, and signs in — the whole path an account now takes to become
    /// usable. Tests that only need an established user call this instead of reading a token straight
    /// out of <c>RegisterAsync</c>, which no longer returns one.
    /// </summary>
    private static async Task<AuthResultDto> RegisterAndSignInAsync(
        ServiceProvider provider, AuthService svc, string email, string password, CancellationToken ct)
    {
        await svc.RegisterAsync(new RegisterRequest(email, password), ct);
        await ConfirmRegisteredEmailAsync(provider, svc, email, ct);

        return await svc.LoginAsync(new LoginRequest(email, password), null, ct)
            ?? throw new InvalidOperationException($"Sign-in failed for {email} after confirmation.");
    }

    /// <summary>
    /// Follows the confirmation link the way a recipient would, by minting the same token the email
    /// carries. Reading it out of the <see cref="FakeEmailSender"/> would tie every caller to the
    /// template's link format for no added coverage.
    /// </summary>
    private static async Task ConfirmRegisteredEmailAsync(
        ServiceProvider provider, AuthService svc, string email, CancellationToken ct)
    {
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException($"Registration did not create an account for {email}.");
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        await svc.ConfirmEmailAsync(user.Id, token, ct);
    }

    // ── RegisterAsync ─────────────────────────────────────────────────────────
    //
    // Registration is enumeration-safe (GHSA-72v6-mw4c-q96r): every reachable outcome has to look
    // the same to the caller. Two things carry that, and both are asserted below — the call returns
    // nothing whether the address was free or taken, and the account it creates cannot sign in until
    // the emailed link is followed, so a follow-up sign-in does not leak the answer either.

    [Fact]
    public async Task RegisterAsync_NewAddress_CreatesUnconfirmedAccountAndEmailsTheConfirmationLink()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);

        await svc.RegisterAsync(new RegisterRequest("jerry@example.com", "Pass1234"), TestContext.Current.CancellationToken);

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync("jerry@example.com");
        Assert.NotNull(user);
        Assert.Equal("jerry", user.DisplayName);
        Assert.False(user.EmailConfirmed);

        var sent = Assert.Single(emails.Sent);
        Assert.Equal("jerry@example.com", sent.To);
        Assert.Contains("Confirm your ApexRacers email", sent.Subject);
        Assert.Contains("/verify-email?userId=", sent.TextBody);
    }

    [Fact]
    public async Task RegisterAsync_NewAddress_IssuesNoSession()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await svc.RegisterAsync(new RegisterRequest("jerry@example.com", "Pass1234"), TestContext.Current.CancellationToken);

        // The method returns nothing, so the only way a session could still leak out is a refresh
        // token left behind in the store. There must be none: the account is not usable yet.
        var db = provider.GetRequiredService<AppDbContext>();
        Assert.Empty(await db.RefreshTokens.ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RegisterAsync_TakenAddress_DoesNotThrowAndCreatesNoSecondAccount()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await RegisterAndSignInAsync(provider, svc, "dup@example.com", "Pass1234", TestContext.Current.CancellationToken);

        // The whole point: indistinguishable from the free-address path. This used to throw with
        // Identity's "Email 'dup@example.com' is already taken."
        await svc.RegisterAsync(new RegisterRequest("dup@example.com", "Different9"), TestContext.Current.CancellationToken);

        var db = provider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Users.CountAsync(u => u.Email == "dup@example.com", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RegisterAsync_TakenAddress_LeavesTheExistingPasswordIntact()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await RegisterAndSignInAsync(provider, svc, "dup@example.com", "Pass1234", TestContext.Current.CancellationToken);
        await svc.RegisterAsync(new RegisterRequest("dup@example.com", "Attacker9"), TestContext.Current.CancellationToken);

        // Silence must not mean "quietly took the new password" — that would trade a disclosed
        // error for account takeover.
        Assert.NotNull(await svc.LoginAsync(new LoginRequest("dup@example.com", "Pass1234"), null, TestContext.Current.CancellationToken));
        Assert.Null(await svc.LoginAsync(new LoginRequest("dup@example.com", "Attacker9"), null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RegisterAsync_TakenConfirmedAddress_NotifiesTheOwnerInstead()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);

        await RegisterAndSignInAsync(provider, svc, "owner@example.com", "Pass1234", TestContext.Current.CancellationToken);
        emails.Clear();

        await svc.RegisterAsync(new RegisterRequest("owner@example.com", "Pass1234"), TestContext.Current.CancellationToken);

        var sent = Assert.Single(emails.Sent);
        Assert.Equal("owner@example.com", sent.To);
        Assert.Contains("Someone tried to create an ApexRacers account", sent.Subject);
    }

    [Fact]
    public async Task RegisterAsync_TakenUnconfirmedAddress_ResendsTheConfirmationLink()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);

        await svc.RegisterAsync(new RegisterRequest("retry@example.com", "Pass1234"), TestContext.Current.CancellationToken);
        emails.Clear();

        // Almost always the same person retrying because the first email never arrived. Telling
        // them to reset a password they already know would be useless.
        await svc.RegisterAsync(new RegisterRequest("retry@example.com", "Pass1234"), TestContext.Current.CancellationToken);

        var sent = Assert.Single(emails.Sent);
        Assert.Contains("Confirm your ApexRacers email", sent.Subject);
    }

    [Fact]
    public async Task RegisterAsync_WeakPassword_SurfacesIdentityErrorDescription()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        // "ab" is shorter than the configured RequiredLength of 4.
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.RegisterAsync(new RegisterRequest("weak@example.com", "ab"), TestContext.Current.CancellationToken));

        // The message must carry Identity's descriptive reason, not a generic fallback.
        Assert.Contains("least", ex.Message);
    }

    [Fact]
    public async Task RegisterAsync_WeakPassword_FailsIdenticallyForATakenAndAFreeAddress()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await RegisterAndSignInAsync(provider, svc, "taken@example.com", "Pass1234", TestContext.Current.CancellationToken);

        // Password errors still surface, so they must not become the oracle the duplicate message
        // used to be: rejecting a weak password has to read the same either way.
        var onTaken = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.RegisterAsync(new RegisterRequest("taken@example.com", "ab"), TestContext.Current.CancellationToken));
        var onFree = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.RegisterAsync(new RegisterRequest("free@example.com", "ab"), TestContext.Current.CancellationToken));

        Assert.Equal(onFree.Message, onTaken.Message);
        Assert.DoesNotContain("taken@example.com", onTaken.Message);
    }

    [Fact]
    public async Task RegisterAsync_SignedInToken_ContainsEmailNameAndRoleClaims()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var result = await RegisterAndSignInAsync(provider, svc, "driver@example.com", "Pass1234", TestContext.Current.CancellationToken);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Sub && Guid.TryParse(c.Value, out _));
        Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "driver@example.com");
        Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Name && c.Value == "driver");
        Assert.Contains(jwt.Claims, c => c.Type == "role" && c.Value == "Standard");
    }

    // ── ConfirmEmailAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task ConfirmEmailAsync_ValidToken_EnablesSignIn()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await svc.RegisterAsync(new RegisterRequest("new@example.com", "Pass1234"), TestContext.Current.CancellationToken);
        Assert.Null(await svc.LoginAsync(new LoginRequest("new@example.com", "Pass1234"), null, TestContext.Current.CancellationToken));

        await ConfirmRegisteredEmailAsync(provider, svc, "new@example.com", TestContext.Current.CancellationToken);

        Assert.NotNull(await svc.LoginAsync(new LoginRequest("new@example.com", "Pass1234"), null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ConfirmEmailAsync_AlreadyConfirmed_SucceedsWithoutThrowing()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await RegisterAndSignInAsync(provider, svc, "twice@example.com", "Pass1234", TestContext.Current.CancellationToken);

        // A second click on the same link — a mail client prefetching it is enough — is not an error.
        await ConfirmRegisteredEmailAsync(provider, svc, "twice@example.com", TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task ConfirmEmailAsync_InvalidToken_ThrowsWithoutConfirming()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await svc.RegisterAsync(new RegisterRequest("bad@example.com", "Pass1234"), TestContext.Current.CancellationToken);
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync("bad@example.com");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ConfirmEmailAsync(user!.Id, "not-a-real-token", TestContext.Current.CancellationToken));

        Assert.Null(await svc.LoginAsync(new LoginRequest("bad@example.com", "Pass1234"), null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ConfirmEmailAsync_UnknownUser_Throws()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ConfirmEmailAsync(Guid.NewGuid(), "any-token", TestContext.Current.CancellationToken));
    }

    // ── LoginAsync ────────────────────────────────────────────────────────────
    //
    // Sign-in has exactly two observable outcomes: an AuthResultDto, or null. Unknown address,
    // unconfirmed address, locked account, and wrong password all produce the same null
    // (GHSA-28pc-cx5w-g6jp, GHSA-72v6-mw4c-q96r). The lockout used to be a third outcome, and it was
    // reachable only for accounts that exist — five wrong passwords against a registered address
    // returned 423 while an unregistered one returned 401 forever.

    [Fact]
    public async Task LoginAsync_CorrectCredentials_ReturnsAuthResult()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await RegisterAndSignInAsync(provider, svc, "user@example.com", "Pass1234", TestContext.Current.CancellationToken);

        var result = await svc.LoginAsync(new LoginRequest("user@example.com", "Pass1234"), null, TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Token);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_IsRefused()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await RegisterAndSignInAsync(provider, svc, "user@example.com", "Pass1234", TestContext.Current.CancellationToken);

        Assert.Null(await svc.LoginAsync(new LoginRequest("user@example.com", "WrongPassword"), null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_IsRefused()
    {
        await using var provider = BuildProvider();
        var svc = BuildService(provider);

        Assert.Null(await svc.LoginAsync(new LoginRequest("nobody@example.com", "Pass1234"), null, TestContext.Current.CancellationToken));
    }

    // ── Known devices (issue #314) ────────────────────────────────────────────

    /// <summary>
    /// Signs in and returns the known-device cookie value the response would carry, which is how a
    /// browser becomes recognised. Goes through <see cref="AuthService.SignInAsync"/> rather than a
    /// back door, so the tests below exercise the path the controller actually drives.
    /// </summary>
    private static async Task<string> RememberedDeviceAsync(
        AuthService svc, string email, string password, CancellationToken ct)
    {
        var outcome = await svc.SignInAsync(new LoginRequest(email, password), Owner, null, ct)
            ?? throw new InvalidOperationException($"Sign-in failed for {email}.");
        return outcome.Device?.Token
            ?? throw new InvalidOperationException("Sign-in did not mint a known device.");
    }

    /// <summary>
    /// Changing a password is the documented remedy for a machine the Driver no longer trusts, so it
    /// has to end that machine's recognition too. Revoking the sessions alone would leave the holder
    /// a standing guessing allowance against the <em>new</em> password for the rest of the 90 days.
    /// </summary>
    [Fact]
    public async Task ChangePasswordAsync_ForgetsEveryKnownDevice()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var ct = TestContext.Current.CancellationToken;

        var signedIn = await RegisterAndSignInAsync(provider, svc, "rotate@example.com", "Pass1234", ct);
        var device = await RememberedDeviceAsync(svc, "rotate@example.com", "Pass1234", ct);

        await svc.ChangePasswordAsync(
            signedIn.UserId, new ChangePasswordRequest("Pass1234", "Brand9New"), ct);

        // The cookie is no longer recognised, so it buys no exemption: exhausting the address alone
        // now refuses it, which it would not have done while the device was still remembered.
        for (var i = 0; i < 3; i++)
            await svc.LoginAsync(new LoginRequest("rotate@example.com", "WrongPassword"), Guesser, device, ct);

        Assert.Null(await svc.LoginAsync(new LoginRequest("rotate@example.com", "Brand9New"), Guesser, device, ct));
        // ...while a clean address is unaffected, proving the refusal above was the throttle and not
        // the password change.
        Assert.NotNull(await svc.LoginAsync(new LoginRequest("rotate@example.com", "Brand9New"), Owner, device, ct));
    }

    // ── UpdateProfileAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateProfileAsync_ActiveVerifiedAssociationRequiresLifecycleBeforeClaimChange()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var ct = TestContext.Current.CancellationToken;
        var reg = await RegisterAndSignInAsync(provider, svc, "lifecycle-profile@example.com", "Pass1234", ct);
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await userManager.FindByIdAsync(reg.UserId.ToString()))!;
        user.IRacingCustomerId = 100;
        Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        var originalName = user.DisplayName;
        var db = provider.GetRequiredService<AppDbContext>();
        var proofId = Guid.NewGuid();
        db.DriverProofReceipts.Add(new ApexRacers.Core.Models.DriverProofReceipt
        {
            Id = proofId,
            UserId = user.Id,
            CustomerId = 100,
            Provenance = DataProvenance.Demo,
            VerifiedAt = DateTimeOffset.UtcNow,
            Authority = "controlled-synthetic-proof",
        });
        db.DriverAuthorizationGrants.Add(new ApexRacers.Core.Models.DriverAuthorizationGrant
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CustomerId = 100,
            Provenance = DataProvenance.Demo,
            ProofReceiptId = proofId,
            ProofValid = true,
            PersonalConsentVersion = DriverAuthorizationPolicy.PersonalConsentVersion,
        });
        await db.SaveChangesAsync(ct);

        await Assert.ThrowsAsync<IRacingNotConfiguredException>(() => svc.UpdateProfileAsync(
            reg.UserId, new UpdateProfileRequest("Changed", 200L, "dark", "Pass1234"), ct));

        var unchanged = await userManager.FindByIdAsync(reg.UserId.ToString());
        Assert.Equal(100L, unchanged!.IRacingCustomerId);
        Assert.Equal(originalName, unchanged.DisplayName);
        Assert.Equal("auto", unchanged.ThemePreference);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdateProfileAsync_ConcurrentVerifiedGrantSerializesBeforeProfileMutation(bool grantFirst)
    {
        var ct = TestContext.Current.CancellationToken;
        var options = postgres.CreateOptions();
        Guid userId;
        string originalName;
        await using (var setup = BuildProvider(options))
        {
            await SeedRolesAsync(setup);
            var registered = await RegisterAndSignInAsync(setup, BuildService(setup), "grant-profile@example.com", "Pass1234", ct);
            userId = registered.UserId;
            var manager = setup.GetRequiredService<UserManager<ApplicationUser>>();
            var user = (await manager.FindByIdAsync(userId.ToString()))!;
            user.IRacingCustomerId = 100;
            originalName = user.DisplayName;
            Assert.True((await manager.UpdateAsync(user)).Succeeded);
        }

        var journal = new ControlledGrantJournal(grantFirst);
        var saveGate = new ProfileSaveGate(200);
        var lockAttempt = new CoordinationLockAttempt();
        await using var profileProvider = BuildProvider(postgres.WithInterceptors(options, grantFirst ? lockAttempt : saveGate));
        await using var grantDb = new AppDbContext(grantFirst ? options : postgres.WithInterceptors(options, lockAttempt));
        var grantStore = new DriverAuthorityStore(grantDb, TimeProvider.System);
        var profile = BuildService(profileProvider);
        var scope = new DriverScope(userId, 100, DataProvenance.Demo);
        var proof = new VerifiedDriverProof(Guid.NewGuid(), scope, DateTimeOffset.UtcNow.AddMinutes(-1),
            "controlled-synthetic-proof", "Synthetic Driver");
        Task<DriverAccess> grantTask;
        Task<Exception?> profileTask;
        if (grantFirst)
        {
            grantTask = grantStore.GrantAsync(proof, new(DriverAuthorizationPolicy.PersonalConsentVersion), journal, ct);
            await journal.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            profileTask = CaptureAsync(() => profile.UpdateProfileAsync(userId, new("Changed", 200, "dark", "Pass1234"), ct));
        }
        else
        {
            profileTask = CaptureAsync(() => profile.UpdateProfileAsync(userId, new("Changed", 200, "dark", "Pass1234"), ct));
            await saveGate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            grantTask = grantStore.GrantAsync(proof, new(DriverAuthorizationPolicy.PersonalConsentVersion), journal, ct);
        }
        try { await AssertWaitingForCoordinationAsync(options, lockAttempt); }
        finally
        {
            journal.Release.TrySetResult();
            saveGate.Release.TrySetResult();
        }
        var access = await grantTask;
        var error = await profileTask;
        if (grantFirst) Assert.IsType<IRacingNotConfiguredException>(error);
        else Assert.Null(error);
        await using var verification = new AppDbContext(options);
        var current = await verification.Users.AsNoTracking().SingleAsync(u => u.Id == userId, ct);
        Assert.Equal(grantFirst ? 100L : 200L, current.IRacingCustomerId);
        Assert.Equal(grantFirst ? originalName : "Changed", current.DisplayName);
        Assert.Equal(grantFirst ? "auto" : "dark", current.ThemePreference);
        var binding = Assert.Single(await verification.DriverAuthorizationGrants.AsNoTracking().ToListAsync(ct));
        Assert.Equal(access.GrantId, binding.Id);
        Assert.Equal(scope.CustomerId, binding.CustomerId);
        Assert.True(binding.BindingActive);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "")]
    [InlineData(null, "wrong")]
    [InlineData(100L, null)]
    [InlineData(100L, "")]
    [InlineData(100L, "wrong")]
    public async Task UpdateProfileAsync_ChangedClaimWithoutCorrectPassword_RejectsBeforeAnyProfileMutation(
        long? existingCustomerId, string? currentPassword)
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var ct = TestContext.Current.CancellationToken;
        var reg = await RegisterAndSignInAsync(provider, svc, "profile@example.com", "Pass1234", ct);
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await userManager.FindByIdAsync(reg.UserId.ToString()))!;
        user.IRacingCustomerId = existingCustomerId;
        Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        var originalName = user.DisplayName;

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.UpdateProfileAsync(
            reg.UserId, new UpdateProfileRequest("Changed", 200L, "dark", currentPassword), ct));

        Assert.Equal("Current password is incorrect.", ex.Message);
        Assert.Equal(originalName, user.DisplayName);
        Assert.Equal(existingCustomerId, user.IRacingCustomerId);
        Assert.Equal("auto", user.ThemePreference);
        var stored = await provider.GetRequiredService<AppDbContext>().Users.AsNoTracking()
            .SingleAsync(u => u.Id == reg.UserId, ct);
        Assert.Equal(originalName, stored.DisplayName);
        Assert.Equal(existingCustomerId, stored.IRacingCustomerId);
        Assert.Equal("auto", stored.ThemePreference);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(100L)]
    public async Task UpdateProfileAsync_ChangedClaimWithCorrectPassword_UpdatesProfile(long? existingCustomerId)
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var ct = TestContext.Current.CancellationToken;
        var reg = await RegisterAndSignInAsync(provider, svc, "profile@example.com", "Pass1234", ct);
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await userManager.FindByIdAsync(reg.UserId.ToString()))!;
        user.IRacingCustomerId = existingCustomerId;
        Assert.True((await userManager.UpdateAsync(user)).Succeeded);

        await svc.UpdateProfileAsync(reg.UserId, new UpdateProfileRequest("Changed", 200L, "dark", "Pass1234"), ct);

        var stored = await provider.GetRequiredService<AppDbContext>().Users.AsNoTracking()
            .SingleAsync(u => u.Id == reg.UserId, ct);
        Assert.Equal("Changed", stored.DisplayName);
        Assert.Equal(200L, stored.IRacingCustomerId);
        Assert.Equal("dark", stored.ThemePreference);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(100L)]
    public async Task UpdateProfileAsync_UnchangedClaim_UpdatesNameAndThemeWithoutPassword(long? requestedCustomerId)
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var ct = TestContext.Current.CancellationToken;
        var reg = await RegisterAndSignInAsync(provider, svc, "profile@example.com", "Pass1234", ct);
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await userManager.FindByIdAsync(reg.UserId.ToString()))!;
        user.IRacingCustomerId = 100L;
        Assert.True((await userManager.UpdateAsync(user)).Succeeded);

        await svc.UpdateProfileAsync(reg.UserId, new UpdateProfileRequest("Changed", requestedCustomerId, "dark"), ct);

        var stored = await provider.GetRequiredService<AppDbContext>().Users.AsNoTracking()
            .SingleAsync(u => u.Id == reg.UserId, ct);
        Assert.Equal("Changed", stored.DisplayName);
        Assert.Equal(100L, stored.IRacingCustomerId);
        Assert.Equal("dark", stored.ThemePreference);
    }

    [Fact]
    public async Task UpdateProfileAsync_UpdatesDisplayName()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var result = await svc.UpdateProfileAsync(reg.UserId, new UpdateProfileRequest("New Name"), TestContext.Current.CancellationToken);

        Assert.Equal("New Name", result.DisplayName);
    }

    [Fact]
    public async Task UpdateProfileAsync_SavesIRacingCustomerId_WhenProvided()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var result = await svc.UpdateProfileAsync(reg.UserId, new UpdateProfileRequest("Name", 123456789L, CurrentPassword: "Pass1234"), TestContext.Current.CancellationToken);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(result.Token);
        Assert.Contains(jwt.Claims, c => c.Type == "iracing_id" && c.Value == "123456789");
    }

    [Fact]
    public async Task UpdateProfileAsync_CustomerIdClaimedByAnotherUser_ThrowsClaimedIdentityConflict()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var first = await RegisterAndSignInAsync(provider, svc, "first@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var second = await RegisterAndSignInAsync(provider, svc, "second@example.com", "Pass1234", TestContext.Current.CancellationToken);
        await svc.UpdateProfileAsync(
            first.UserId,
            new UpdateProfileRequest("First Driver", 123456L, CurrentPassword: "Pass1234"),
            TestContext.Current.CancellationToken);

        var ex = await Assert.ThrowsAsync<ClaimedIdentityConflictException>(() =>
            svc.UpdateProfileAsync(
                second.UserId,
                new UpdateProfileRequest("Second Driver", 123456L, CurrentPassword: "Pass1234"),
                TestContext.Current.CancellationToken));

        Assert.Equal(ClaimedIdentityConflictException.DefaultMessage, ex.Message);
    }

    [Fact]
    public async Task UpdateProfileAsync_ConcurrentClaims_OneUserWinsAndOneReceivesClaimedIdentityConflict()
    {
        const long customerId = 123456L;
        var options = postgres.CreateOptions();

        Guid firstUserId;
        Guid secondUserId;
        await using (var setupProvider = BuildProvider(options))
        {
            await SeedRolesAsync(setupProvider);
            var setupService = BuildService(setupProvider);
            firstUserId = (await RegisterAndSignInAsync(setupProvider, setupService, "first@example.com", "Pass1234", TestContext.Current.CancellationToken)).UserId;
            secondUserId = (await RegisterAndSignInAsync(setupProvider, setupService, "second@example.com", "Pass1234", TestContext.Current.CancellationToken)).UserId;
        }

        var saveGate = new ProfileSaveGate(customerId);
        var lockAttempt = new CoordinationLockAttempt();
        await using var firstProvider = BuildProvider(postgres.WithInterceptors(options, saveGate));
        await using var secondProvider = BuildProvider(postgres.WithInterceptors(options, lockAttempt));
        var firstService = BuildService(firstProvider);
        var secondService = BuildService(secondProvider);

        var first = CaptureAsync(() => firstService.UpdateProfileAsync(
                firstUserId,
                new UpdateProfileRequest("First Driver", customerId, CurrentPassword: "Pass1234"),
                TestContext.Current.CancellationToken));
        await saveGate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        var second = CaptureAsync(() => secondService.UpdateProfileAsync(
                secondUserId,
                new UpdateProfileRequest("Second Driver", customerId, CurrentPassword: "Pass1234"),
                TestContext.Current.CancellationToken));
        try
        {
            await AssertWaitingForCoordinationAsync(options, lockAttempt);
        }
        finally { saveGate.Release.TrySetResult(); }
        var outcomes = await Task.WhenAll(first, second);

        Assert.Single(outcomes, outcome => outcome is null);
        var conflict = Assert.Single(outcomes.OfType<ClaimedIdentityConflictException>());
        Assert.Equal(ClaimedIdentityConflictException.DefaultMessage, conflict.Message);

        await using var verificationDb = new AppDbContext(options);
        Assert.Single(await verificationDb.Users
            .Where(user => user.IRacingCustomerId == customerId)
            .Select(user => user.Id)
            .ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UpdateProfileAsync_EmptyDisplayName_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.UpdateProfileAsync(reg.UserId, new UpdateProfileRequest("   "), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UpdateProfileAsync_UnknownUser_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.UpdateProfileAsync(Guid.NewGuid(), new UpdateProfileRequest("Name"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UpdateProfileAsync_ValidThemePreference_SetsThemeClaim()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var result = await svc.UpdateProfileAsync(reg.UserId, new UpdateProfileRequest("Name", ThemePreference: "dark"), TestContext.Current.CancellationToken);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Contains(jwt.Claims, c => c.Type == "theme_preference" && c.Value == "dark");
    }

    [Fact]
    public async Task UpdateProfileAsync_InvalidThemePreference_LeavesDefaultTheme()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);
        // "neon" is not a valid theme — the second condition is false, so the default "auto" is preserved.
        var result = await svc.UpdateProfileAsync(reg.UserId, new UpdateProfileRequest("Name", ThemePreference: "neon"), TestContext.Current.CancellationToken);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Contains(jwt.Claims, c => c.Type == "theme_preference" && c.Value == "auto");
    }

    [Fact]
    public async Task UpdateProfileAsync_DoesNotClearIRacingCustomerId_WhenNotProvided()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);
        await svc.UpdateProfileAsync(reg.UserId, new UpdateProfileRequest("Name", 100042L, CurrentPassword: "Pass1234"), TestContext.Current.CancellationToken);

        // Second update without IRacingCustomerId — should not clear the first one
        var result = await svc.UpdateProfileAsync(reg.UserId, new UpdateProfileRequest("Name Two"), TestContext.Current.CancellationToken);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(result.Token);
        Assert.Contains(jwt.Claims, c => c.Type == "iracing_id" && c.Value == "100042");
    }

    [Fact]
    public async Task RegisterAsync_Token_DoesNotContainIRacingIdClaim_ForNewUser()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var result = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(result.Token);
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "iracing_id");
    }

    // ── UpdateRoleAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateRoleAsync_ToBeta_ReturnsTokenWithBetaRole()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var result = await svc.UpdateRoleAsync(reg.UserId, "Beta", TestContext.Current.CancellationToken);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Contains(jwt.Claims, c => c.Type == "role" && c.Value == "Beta");
    }

    [Fact]
    public async Task UpdateRoleAsync_BackToStandard_ReturnsTokenWithStandardRole()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);
        await svc.UpdateRoleAsync(reg.UserId, "Alpha", TestContext.Current.CancellationToken);
        var result = await svc.UpdateRoleAsync(reg.UserId, "Standard", TestContext.Current.CancellationToken);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Contains(jwt.Claims, c => c.Type == "role" && c.Value == "Standard");
    }

    [Fact]
    public async Task UpdateRoleAsync_ToAdmin_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.UpdateRoleAsync(reg.UserId, "Admin", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UpdateRoleAsync_AdminCannotSelfDemote()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        var reg = await RegisterAndSignInAsync(provider, svc, "admin@example.com", "Pass1234", TestContext.Current.CancellationToken);

        // Promote to Admin via UserManager directly (as the startup seed would)
        var user = await userManager.FindByIdAsync(reg.UserId.ToString());
        var roles = await userManager.GetRolesAsync(user!);
        await userManager.RemoveFromRolesAsync(user!, roles);
        await userManager.AddToRoleAsync(user!, "Admin");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.UpdateRoleAsync(reg.UserId, "Standard", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UpdateRoleAsync_UnknownUser_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        // "Beta" is a valid role, so the role-validation check passes and the
        // failure must come from the missing user lookup.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.UpdateRoleAsync(Guid.NewGuid(), "Beta", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UpdateRoleAsync_UnsupportedRole_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.UpdateRoleAsync(reg.UserId, "Superuser", TestContext.Current.CancellationToken));
    }

    // ── UpdateThemeAsync ──────────────────────────────────────────────────────

    [Theory]
    [InlineData("auto")]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task UpdateThemeAsync_ValidTheme_SetsThemePreferenceClaim(string theme)
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var result = await svc.UpdateThemeAsync(reg.UserId, theme, TestContext.Current.CancellationToken);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Contains(jwt.Claims, c => c.Type == "theme_preference" && c.Value == theme);
    }

    [Fact]
    public async Task UpdateThemeAsync_InvalidTheme_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "u@example.com", "Pass1234", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.UpdateThemeAsync(reg.UserId, "neon", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UpdateThemeAsync_UnknownUser_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        // "dark" is valid, so the failure must come from the missing user lookup.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.UpdateThemeAsync(Guid.NewGuid(), "dark", TestContext.Current.CancellationToken));
    }

    // ── HandleCallbackAsync ───────────────────────────────────────────────────

    [Fact]
    public async Task HandleCallbackAsync_ThrowsNotImplementedException()
    {
        await using var provider = BuildProvider();
        var svc = BuildService(provider);

        await Assert.ThrowsAsync<NotImplementedException>(() =>
            svc.HandleCallbackAsync("code", "state", TestContext.Current.CancellationToken));
    }

    // ── RefreshAsync / RevokeAsync ────────────────────────────────────────────

    [Fact]
    public async Task RegisterAsync_ReturnsRefreshToken()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var result = await RegisterAndSignInAsync(provider, svc, "driver@example.com", "Pass1234", TestContext.Current.CancellationToken);

        Assert.NotNull(result.RefreshToken);
        Assert.NotEmpty(result.RefreshToken!);
    }

    [Fact]
    public async Task LoginAsync_CorrectCredentials_ReturnsRefreshToken()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await RegisterAndSignInAsync(provider, svc, "driver@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var result = await svc.LoginAsync(new LoginRequest("driver@example.com", "Pass1234"), null, TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.NotNull(result!.RefreshToken);
        Assert.NotEmpty(result.RefreshToken!);
    }

    [Fact]
    public async Task RefreshAsync_ValidToken_ReturnsNewAccessAndRefreshTokens()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "driver@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var originalRefresh = reg.RefreshToken!;

        var refreshed = await svc.RefreshAsync(originalRefresh, TestContext.Current.CancellationToken);

        // Access token must be non-empty
        Assert.NotEmpty(refreshed.Token);
        // New refresh token must be non-empty and different from the one that was rotated out
        Assert.NotNull(refreshed.RefreshToken);
        Assert.NotEmpty(refreshed.RefreshToken!);
        Assert.NotEqual(originalRefresh, refreshed.RefreshToken);
    }

    [Fact]
    public async Task RefreshAsync_RotatesToken_OldTokenIsRevoked()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "driver@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var oldRefresh = reg.RefreshToken!;

        // Rotate once — this revokes oldRefresh
        await svc.RefreshAsync(oldRefresh, TestContext.Current.CancellationToken);

        // Re-using the old token must throw
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.RefreshAsync(oldRefresh, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RefreshAsync_PendingDeletion_RefusesAndRevokesTheRotatedToken()
    {
        // A request normally revokes every token itself; this one is written straight to the table,
        // so the token is still live and only the refresh path's own Pending Deletion check stands
        // between it and a fresh session.
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var ct = TestContext.Current.CancellationToken;
        var reg = await RegisterAndSignInAsync(provider, svc, "leaving@example.com", "Pass1234", ct);
        var db = provider.GetRequiredService<AppDbContext>();
        var now = DateTimeOffset.UtcNow;
        db.AccountDeletionRequests.Add(new AccountDeletionRequest
        {
            UserId = reg.UserId,
            RequestedAt = now,
            DueAt = now.AddDays(7),
            Source = AccountDeletionSource.SelfService,
        });
        await db.SaveChangesAsync(ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.RefreshAsync(reg.RefreshToken!, ct));

        Assert.False(await db.RefreshTokens.AnyAsync(
            t => t.UserId == reg.UserId && t.RevokedAt == null, ct));
    }

    [Fact]
    public async Task RefreshAsync_InvalidToken_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.RefreshAsync("this-token-does-not-exist", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RevokeAsync_ValidToken_SubsequentRefreshThrows()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var login = await RegisterAndSignInAsync(
            provider, svc, "driver@example.com", "Pass1234", TestContext.Current.CancellationToken);

        var refreshToken = login.RefreshToken!;

        await svc.RevokeAsync(refreshToken, TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.RefreshAsync(refreshToken, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RevokeAsync_UnknownToken_IsIgnoredAndLeavesValidTokensUsable()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await RegisterAndSignInAsync(provider, svc, "driver@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var login = await svc.LoginAsync(
            new LoginRequest("driver@example.com", "Pass1234"), null, TestContext.Current.CancellationToken);
        var refreshToken = login!.RefreshToken!;

        // Unknown tokens are silently ignored. Holding a live session across the call is
        // what gives that meaning: without it the test asserted only "did not throw", and
        // would have passed against a RevokeAsync that revoked every token it could find.
        await svc.RevokeAsync("garbage", TestContext.Current.CancellationToken);

        Assert.NotNull(await svc.RefreshAsync(refreshToken, TestContext.Current.CancellationToken));
    }

    // ── PurgeExpiredRefreshTokensAsync ────────────────────────────────────────

    [Fact]
    public async Task PurgeExpiredRefreshTokensAsync_RemovesTokensExpiredBeyondRetention()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var db = provider.GetRequiredService<AppDbContext>();

        await RegisterAndSignInAsync(provider, svc, "driver@example.com", "Pass1234", TestContext.Current.CancellationToken);

        // Age the issued token so it expired 40 days ago (> 30-day retention).
        var token = db.RefreshTokens.Single();
        token.ExpiresAt = DateTimeOffset.UtcNow.AddDays(-40);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var removed = await svc.PurgeExpiredRefreshTokensAsync(TimeSpan.FromDays(30), TestContext.Current.CancellationToken);

        Assert.Equal(1, removed);
        Assert.Empty(db.RefreshTokens);
    }

    [Fact]
    public async Task PurgeExpiredRefreshTokensAsync_KeepsTokensExpiredWithinRetention()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var db = provider.GetRequiredService<AppDbContext>();

        await RegisterAndSignInAsync(provider, svc, "driver@example.com", "Pass1234", TestContext.Current.CancellationToken);

        // Expired 10 days ago — within the 30-day retention window, so it stays.
        var token = db.RefreshTokens.Single();
        token.ExpiresAt = DateTimeOffset.UtcNow.AddDays(-10);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        var removed = await svc.PurgeExpiredRefreshTokensAsync(TimeSpan.FromDays(30), TestContext.Current.CancellationToken);

        Assert.Equal(0, removed);
        Assert.Single(db.RefreshTokens);
    }

    [Fact]
    public async Task PurgeExpiredRefreshTokensAsync_NoTokens_ReturnsZero()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var removed = await svc.PurgeExpiredRefreshTokensAsync(TimeSpan.FromDays(30), TestContext.Current.CancellationToken);

        Assert.Equal(0, removed);
    }

    // ── ChangePasswordAsync (T4) ──────────────────────────────────────────────

    [Fact]
    public async Task ChangePasswordAsync_Success_RevokesAllPriorRefreshTokensOnlyForTheUser()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var ct = TestContext.Current.CancellationToken;
        var reg = await RegisterAndSignInAsync(provider, svc, "change@example.com", "OldPass1", ct);
        var firstLogin = await svc.LoginAsync(new LoginRequest("change@example.com", "OldPass1"), null, ct);
        var secondLogin = await svc.LoginAsync(new LoginRequest("change@example.com", "OldPass1"), null, ct);
        var otherUser = await RegisterAndSignInAsync(provider, svc, "other@example.com", "OtherPass1", ct);
        var priorTokens = new[] { reg.RefreshToken!, firstLogin!.RefreshToken!, secondLogin!.RefreshToken! };

        await svc.ChangePasswordAsync(reg.UserId, new ChangePasswordRequest("OldPass1", "NewPass2"), ct);

        var db = provider.GetRequiredService<AppDbContext>();
        var rows = await db.RefreshTokens.AsNoTracking().Where(t => t.UserId == reg.UserId).ToListAsync(ct);
        Assert.Equal(3, rows.Count);
        Assert.All(rows, token => Assert.NotNull(token.RevokedAt));
        foreach (var token in priorTokens)
            await Assert.ThrowsAsync<InvalidOperationException>(() => svc.RefreshAsync(token, ct));

        var otherRow = await db.RefreshTokens.AsNoTracking().SingleAsync(t => t.UserId == otherUser.UserId, ct);
        Assert.Null(otherRow.RevokedAt);
        Assert.Equal(otherUser.UserId, (await svc.RefreshAsync(otherUser.RefreshToken!, ct)).UserId);
    }

    [Theory]
    [InlineData("WrongOld", "NewPass2")]
    [InlineData("OldPass1", "ab")]
    public async Task ChangePasswordAsync_Failure_PreservesPriorRefreshTokens(string currentPassword, string newPassword)
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var ct = TestContext.Current.CancellationToken;
        var reg = await RegisterAndSignInAsync(provider, svc, "unchanged@example.com", "OldPass1", ct);
        var login = await svc.LoginAsync(new LoginRequest("unchanged@example.com", "OldPass1"), null, ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ChangePasswordAsync(reg.UserId, new ChangePasswordRequest(currentPassword, newPassword), ct));

        var rows = await provider.GetRequiredService<AppDbContext>().RefreshTokens.AsNoTracking()
            .Where(t => t.UserId == reg.UserId).ToListAsync(ct);
        Assert.Equal(2, rows.Count);
        Assert.All(rows, token => Assert.Null(token.RevokedAt));
        Assert.Equal(reg.UserId, (await svc.RefreshAsync(reg.RefreshToken!, ct)).UserId);
        Assert.Equal(reg.UserId, (await svc.RefreshAsync(login!.RefreshToken!, ct)).UserId);
    }

    [Fact]
    public async Task ChangePasswordAsync_CorrectCurrentPassword_SwapsTheLoginPassword()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "chg@example.com", "OldPass1", TestContext.Current.CancellationToken);
        await svc.ChangePasswordAsync(reg.UserId, new ChangePasswordRequest("OldPass1", "NewPass2"), TestContext.Current.CancellationToken);

        Assert.NotNull(await svc.LoginAsync(new LoginRequest("chg@example.com", "NewPass2"), null, TestContext.Current.CancellationToken));
        Assert.Null(await svc.LoginAsync(new LoginRequest("chg@example.com", "OldPass1"), null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "chg2@example.com", "OldPass1", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ChangePasswordAsync(reg.UserId, new ChangePasswordRequest("WrongOld", "NewPass2"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ChangePasswordAsync_WeakNewPassword_SurfacesIdentityErrorDescription()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        var reg = await RegisterAndSignInAsync(provider, svc, "chg3@example.com", "OldPass1", TestContext.Current.CancellationToken);

        // "ab" is shorter than the configured RequiredLength of 4.
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ChangePasswordAsync(reg.UserId, new ChangePasswordRequest("OldPass1", "ab"), TestContext.Current.CancellationToken));

        Assert.Contains("least", ex.Message);
    }

    [Fact]
    public async Task ChangePasswordAsync_UnknownUser_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ChangePasswordAsync(Guid.NewGuid(), new ChangePasswordRequest("OldPass1", "NewPass2"), TestContext.Current.CancellationToken));
    }

    // ── Password reset (T4) ───────────────────────────────────────────────────

    [Fact]
    public async Task RequestPasswordResetAsync_ExistingUser_EmailsAUsableToken()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);

        await RegisterAndSignInAsync(provider, svc, "forgot@example.com", "Pass1234", TestContext.Current.CancellationToken);
        await svc.RequestPasswordResetAsync("forgot@example.com", TestContext.Current.CancellationToken);

        // The emailed link is the only place the token appears — the method returns nothing.
        Assert.False(string.IsNullOrEmpty(EmailLinks.TokenFrom(emails.Last!)));
    }

    [Fact]
    public async Task RequestPasswordResetAsync_KnownUser_SendsEmailWithTokenLink()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);
        await RegisterAndSignInAsync(provider, svc, "reset@example.com", "Pass1234", TestContext.Current.CancellationToken);

        await svc.RequestPasswordResetAsync("reset@example.com", TestContext.Current.CancellationToken);

        Assert.NotNull(emails.Last);
        Assert.Equal("reset@example.com", emails.Last!.To);
        Assert.Contains("https://test.apexracers.gg/reset-password", emails.Last.HtmlBody);
        Assert.Contains(Uri.EscapeDataString(EmailLinks.TokenFrom(emails.Last)), emails.Last.HtmlBody);
    }

    [Fact]
    public async Task RequestPasswordResetAsync_UnknownUser_SendsNothing()
    {
        await using var provider = BuildProvider();
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);

        await svc.RequestPasswordResetAsync("nobody@example.com", TestContext.Current.CancellationToken);

        Assert.Empty(emails.Sent);
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidToken_SwapsTheLoginPassword()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);

        await RegisterAndSignInAsync(provider, svc, "reset@example.com", "OldPass1", TestContext.Current.CancellationToken);
        await svc.RequestPasswordResetAsync("reset@example.com", TestContext.Current.CancellationToken);
        var token = EmailLinks.TokenFrom(emails.Last!);

        await svc.ResetPasswordAsync(new ResetPasswordRequest("reset@example.com", token, "NewPass99"), TestContext.Current.CancellationToken);

        Assert.NotNull(await svc.LoginAsync(new LoginRequest("reset@example.com", "NewPass99"), null, TestContext.Current.CancellationToken));
        Assert.Null(await svc.LoginAsync(new LoginRequest("reset@example.com", "OldPass1"), null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidToken_ConfirmsAnUnconfirmedAddress()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);

        // Registered but never confirmed — the confirmation email went astray.
        await svc.RegisterAsync(new RegisterRequest("lost@example.com", "OldPass1"), TestContext.Current.CancellationToken);
        await svc.RequestPasswordResetAsync("lost@example.com", TestContext.Current.CancellationToken);
        var token = EmailLinks.TokenFrom(emails.Last!);

        await svc.ResetPasswordAsync(new ResetPasswordRequest("lost@example.com", token, "NewPass99"), TestContext.Current.CancellationToken);

        // Following the reset link proves control of the mailbox just as the confirmation link does,
        // so it has to leave the account usable. Without this, a reset would succeed and sign-in
        // would still be refused, with no self-service way out.
        Assert.NotNull(await svc.LoginAsync(new LoginRequest("lost@example.com", "NewPass99"), null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ResetPasswordAsync_BadToken_ReadsIdenticallyToAnUnknownEmail()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var ct = TestContext.Current.CancellationToken;

        await RegisterAndSignInAsync(provider, svc, "known@example.com", "OldPass1", ct);

        // The finding: an unknown address answered "Invalid or expired password reset request." while
        // a registered one surfaced Identity's "Invalid token.", so the pair enumerated accounts
        // (GHSA-28pc-cx5w-g6jp). Neither caller holds a credential, so neither may learn anything.
        var onKnown = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ResetPasswordAsync(new ResetPasswordRequest("known@example.com", "not-a-real-token", "NewPass99"), ct));
        var onUnknown = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ResetPasswordAsync(new ResetPasswordRequest("ghost@example.com", "not-a-real-token", "NewPass99"), ct));

        Assert.Equal(onUnknown.Message, onKnown.Message);
        Assert.DoesNotContain("token", onKnown.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidTokenWeakPassword_StillExplainsWhy()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);
        var ct = TestContext.Current.CancellationToken;

        await RegisterAndSignInAsync(provider, svc, "weak@example.com", "OldPass1", ct);
        await svc.RequestPasswordResetAsync("weak@example.com", ct);
        var token = EmailLinks.TokenFrom(emails.Last!);

        // Password-policy errors are only reachable once a valid token has been presented, i.e. by
        // someone who already controls the mailbox, so collapsing them into the generic wording would
        // strand a real user with no idea why their new password was refused.
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ResetPasswordAsync(new ResetPasswordRequest("weak@example.com", token, "ab"), ct));

        Assert.Contains("least", ex.Message);
    }

    [Fact]
    public async Task ResetPasswordAsync_InvalidToken_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await RegisterAndSignInAsync(provider, svc, "badtoken@example.com", "Pass1234", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ResetPasswordAsync(new ResetPasswordRequest("badtoken@example.com", "not-a-real-token", "NewPass99"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ResetPasswordAsync_UnknownEmail_ThrowsInvalidOperationException()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ResetPasswordAsync(new ResetPasswordRequest("ghost@example.com", "tok", "NewPass99"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidToken_RevokesActiveRefreshTokens()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);

        await RegisterAndSignInAsync(provider, svc, "revoke@example.com", "OldPass1", TestContext.Current.CancellationToken);
        var login = await svc.LoginAsync(new LoginRequest("revoke@example.com", "OldPass1"), null, TestContext.Current.CancellationToken);
        var refreshToken = login!.RefreshToken!;

        await svc.RequestPasswordResetAsync("revoke@example.com", TestContext.Current.CancellationToken);
        var token = EmailLinks.TokenFrom(emails.Last!);
        await svc.ResetPasswordAsync(new ResetPasswordRequest("revoke@example.com", token, "NewPass99"), TestContext.Current.CancellationToken);

        // Every refresh token issued before the reset is now revoked, so it can't be exchanged.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.RefreshAsync(refreshToken, TestContext.Current.CancellationToken));
    }

    // ── RequestEmailChangeAsync (C1) ─────────────────────────────────────────

    [Theory]
    [InlineData(null, "new@example.com")]
    [InlineData("", "new@example.com")]
    [InlineData("wrong", "new@example.com")]
    [InlineData(null, "taken@example.com")]
    [InlineData("", "taken@example.com")]
    [InlineData("wrong", "taken@example.com")]
    public async Task RequestEmailChangeAsync_WithoutCorrectPassword_RejectsAndSendsNothing(
        string? currentPassword, string newEmail)
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);
        var ct = TestContext.Current.CancellationToken;
        var reg = await RegisterAndSignInAsync(provider, svc, "old@example.com", "Pass1234", ct);
        await RegisterAndSignInAsync(provider, svc, "taken@example.com", "Pass1234", ct);
        // Registration emails a confirmation link, so drop the setup traffic before asserting
        // on what this call sends.
        emails.Clear();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.RequestEmailChangeAsync(reg.UserId, newEmail, currentPassword, ct));

        Assert.Equal("Current password is incorrect.", ex.Message);
        Assert.Empty(emails.Sent);
        var stored = await provider.GetRequiredService<AppDbContext>().Users.AsNoTracking()
            .SingleAsync(u => u.Id == reg.UserId, ct);
        Assert.Equal("old@example.com", stored.Email);
        Assert.Equal("old@example.com", stored.UserName);
    }

    [Fact]
    public async Task RequestEmailChangeAsync_NewAddress_SendsVerificationToNewEmail()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);
        var reg = await RegisterAndSignInAsync(provider, svc, "old@example.com", "Pass1234", TestContext.Current.CancellationToken);

        await svc.RequestEmailChangeAsync(reg.UserId, "new@example.com", "Pass1234", TestContext.Current.CancellationToken);

        var verification = Assert.Single(emails.Sent, e => e.To == "new@example.com");
        Assert.Contains("https://test.apexracers.gg/verify-email", verification.HtmlBody);
        Assert.Contains(reg.UserId.ToString(), verification.HtmlBody);

        var link = new Uri(Assert.Single(verification.TextBody.Split('\n'), line => line.StartsWith("https://")));
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(link.Query);
        await svc.ConfirmEmailChangeAsync(reg.UserId, "new@example.com", query["token"].ToString(), TestContext.Current.CancellationToken);

        var stored = await provider.GetRequiredService<AppDbContext>().Users.AsNoTracking()
            .SingleAsync(u => u.Id == reg.UserId, TestContext.Current.CancellationToken);
        Assert.Equal("new@example.com", stored.Email);
        Assert.Equal("new@example.com", stored.UserName);
    }

    [Fact]
    public async Task RequestEmailChangeAsync_NewAddress_AlsoNotifiesOldAddress()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);
        var reg = await RegisterAndSignInAsync(provider, svc, "old@example.com", "Pass1234", TestContext.Current.CancellationToken);
        // Registration emails a confirmation link, so drop the setup traffic before asserting
        // on what this call sends.
        emails.Clear();

        await svc.RequestEmailChangeAsync(reg.UserId, "new@example.com", "Pass1234", TestContext.Current.CancellationToken);

        var notice = Assert.Single(emails.Sent, e => e.To == "old@example.com");
        Assert.Contains("new@example.com", notice.HtmlBody);
        Assert.Contains("https://test.apexracers.gg/forgot-password", notice.HtmlBody);
    }

    [Fact]
    public async Task RequestEmailChangeAsync_AddressUsedByAnother_SendsNothing()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);
        await RegisterAndSignInAsync(provider, svc, "taken@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var reg = await RegisterAndSignInAsync(provider, svc, "me@example.com", "Pass1234", TestContext.Current.CancellationToken);
        // Registration emails a confirmation link, so drop the setup traffic before asserting
        // on what this call sends.
        emails.Clear();

        await svc.RequestEmailChangeAsync(reg.UserId, "taken@example.com", "Pass1234", TestContext.Current.CancellationToken);

        Assert.Empty(emails.Sent);
    }

    // ── ConfirmEmailChangeAsync (C2) ─────────────────────────────────────────

    [Fact]
    public async Task ConfirmEmailChangeAsync_ValidToken_ChangesEmailAndUsername()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var emails = new FakeEmailSender();
        var svc = BuildService(provider, emails);
        var reg = await RegisterAndSignInAsync(provider, svc, "old@example.com", "Pass1234", TestContext.Current.CancellationToken);
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(reg.UserId.ToString());
        var token = await userManager.GenerateChangeEmailTokenAsync(user!, "new@example.com");

        await svc.ConfirmEmailChangeAsync(reg.UserId, "new@example.com", token, TestContext.Current.CancellationToken);

        var updated = await userManager.FindByIdAsync(reg.UserId.ToString());
        Assert.Equal("new@example.com", updated!.Email);
        Assert.Equal("new@example.com", updated.UserName);
    }

    [Fact]
    public async Task ConfirmEmailChangeAsync_BadToken_Throws()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var reg = await RegisterAndSignInAsync(provider, svc, "old@example.com", "Pass1234", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.ConfirmEmailChangeAsync(reg.UserId, "new@example.com", "not-a-real-token", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ConfirmEmailChangeAsync_ValidToken_RevokesActiveRefreshTokens()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var db = provider.GetRequiredService<AppDbContext>();

        await RegisterAndSignInAsync(provider, svc, "revoke-email@example.com", "OldPass1", TestContext.Current.CancellationToken);
        var login = await svc.LoginAsync(new LoginRequest("revoke-email@example.com", "OldPass1"), null, TestContext.Current.CancellationToken);
        var refreshToken = login!.RefreshToken!;

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync("revoke-email@example.com");
        var token = await userManager.GenerateChangeEmailTokenAsync(user!, "revoke-email-new@example.com");
        await svc.ConfirmEmailChangeAsync(user!.Id, "revoke-email-new@example.com", token, TestContext.Current.CancellationToken);

        // Every refresh token issued before the email change is now revoked, so it can't be exchanged.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.RefreshAsync(refreshToken, TestContext.Current.CancellationToken));
    }

    // ── Active refresh-token cap (T5) ─────────────────────────────────────────

    private static int CountActiveTokens(AppDbContext db) =>
        db.RefreshTokens.Count(t => t.RevokedAt == null && t.ExpiresAt > DateTimeOffset.UtcNow);

    private static async Task<Exception?> CaptureAsync(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    private sealed class ProfileSaveGate(long customerId) : SaveChangesInterceptor
    {
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.Context?.ChangeTracker.Entries<ApplicationUser>()
                    .Any(entry => entry.State == EntityState.Modified &&
                        entry.Property(user => user.IRacingCustomerId).CurrentValue == customerId) is not true)
                return result;
            Entered.TrySetResult();
            await Release.Task.WaitAsync(cancellationToken);
            return result;
        }
    }

    private sealed class CoordinationLockAttempt : DbCommandInterceptor
    {
        public TaskCompletionSource<int> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("pg_advisory_xact_lock", StringComparison.Ordinal))
                Entered.TrySetResult(((NpgsqlConnection)command.Connection!).ProcessID);
            return ValueTask.FromResult(result);
        }
    }

    private static async Task AssertWaitingForCoordinationAsync(DbContextOptions<AppDbContext> options,
        CoordinationLockAttempt attempt)
    {
        var ct = TestContext.Current.CancellationToken;
        var pid = await attempt.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
        await using var db = new AppDbContext(options);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        while (!await db.Database.SqlQuery<int>($"SELECT COUNT(*)::integer AS \"Value\" FROM pg_locks WHERE pid = {pid} AND locktype = 'advisory' AND NOT granted")
            .AnyAsync(count => count > 0, deadline.Token))
            await Task.Delay(10, deadline.Token);
    }

    private sealed class ControlledGrantJournal(bool hold) : IDriverEnforcementJournal
    {
        public Task<DriverUserEnforcement> ReadUserAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult(new DriverUserEnforcement(true));
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<DriverJournalState> ReadAsync(DriverScope scope, CancellationToken ct = default)
        {
            Entered.TrySetResult();
            if (hold) await Release.Task.WaitAsync(ct);
            return new(true, 0, []);
        }
        public Task<DriverLifecycleIntent> AppendAsync(DriverLifecycleIntent intent, CancellationToken ct = default) =>
            throw new InvalidOperationException("This controlled fixture only gates grants.");
        public Task ReconcileAsync(DriverLifecycleIntent intent, long revision, CancellationToken ct = default) =>
            throw new InvalidOperationException("This controlled fixture only gates grants.");
    }

    [Fact]
    public async Task IssuingRefreshToken_BeyondCap_KeepsActiveCountAtTheCap()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var db = provider.GetRequiredService<AppDbContext>();

        // Register issues one token; six more logins is seven issuances total,
        // two past the cap of five.
        await RegisterAndSignInAsync(provider, svc, "capped@example.com", "Pass1234", TestContext.Current.CancellationToken);
        for (var i = 0; i < 6; i++)
            await svc.LoginAsync(new LoginRequest("capped@example.com", "Pass1234"), null, TestContext.Current.CancellationToken);

        // Active count is clamped to the cap; the surplus rows are revoked, not deleted.
        Assert.Equal(5, CountActiveTokens(db));
        Assert.Equal(7, db.RefreshTokens.Count());
    }

    [Fact]
    public async Task IssuingRefreshToken_UnderCap_RevokesNothing()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var db = provider.GetRequiredService<AppDbContext>();

        // One register + three logins = four active tokens, one under the cap.
        await RegisterAndSignInAsync(provider, svc, "under@example.com", "Pass1234", TestContext.Current.CancellationToken);
        for (var i = 0; i < 3; i++)
            await svc.LoginAsync(new LoginRequest("under@example.com", "Pass1234"), null, TestContext.Current.CancellationToken);

        Assert.Equal(4, CountActiveTokens(db));
        Assert.All(db.RefreshTokens, t => Assert.Null(t.RevokedAt));
    }

    [Fact]
    public async Task IssuingRefreshToken_BeyondCap_RevokesTheOldestActiveToken()
    {
        await using var provider = BuildProvider();
        await SeedRolesAsync(provider);
        var svc = BuildService(provider);
        var db = provider.GetRequiredService<AppDbContext>();

        // Get to exactly the cap (five active tokens).
        await RegisterAndSignInAsync(provider, svc, "oldest@example.com", "Pass1234", TestContext.Current.CancellationToken);
        for (var i = 0; i < 4; i++)
            await svc.LoginAsync(new LoginRequest("oldest@example.com", "Pass1234"), null, TestContext.Current.CancellationToken);

        // Give the five rows strictly increasing creation times so "oldest" is unambiguous.
        var rows = db.RefreshTokens.OrderBy(t => t.CreatedAt).ToList();
        Assert.Equal(5, rows.Count);
        var baseTime = DateTimeOffset.UtcNow.AddMinutes(-10);
        for (var i = 0; i < rows.Count; i++)
            rows[i].CreatedAt = baseTime.AddSeconds(i);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var oldestId = rows[0].Id;

        // The sixth issuance trips the cap and must revoke the oldest active token.
        await svc.LoginAsync(new LoginRequest("oldest@example.com", "Pass1234"), null, TestContext.Current.CancellationToken);

        var oldest = db.RefreshTokens.Single(t => t.Id == oldestId);
        Assert.NotNull(oldest.RevokedAt);
        Assert.Equal(5, CountActiveTokens(db));
    }
    private sealed class RejectDeviceInsert(bool cancellation) : SaveChangesInterceptor
    {
        public bool Enabled { get; set; }
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Enabled && eventData.Context!.ChangeTracker.Entries<ApexRacers.Core.Models.KnownDevice>()
                .Any(entry => entry.State == EntityState.Added))
            {
                if (cancellation) throw new OperationCanceledException(cancellationToken);
                throw new InvalidOperationException("device persistence unavailable");
            }
            return ValueTask.FromResult(result);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SignInAsync_DeviceInsertFailureDoesNotPoisonCredentialIssuanceButCancellationPropagates(bool cancellation)
    {
        var ct = TestContext.Current.CancellationToken;
        var fault = new RejectDeviceInsert(cancellation);
        await using var provider = BuildProvider(postgres.CreateOptions(fault));
        await SeedRolesAsync(provider);
        var service = BuildService(provider);
        await service.RegisterAsync(new RegisterRequest("device-fault@example.com", "Pass1234"), ct);
        await ConfirmRegisteredEmailAsync(provider, service, "device-fault@example.com", ct);
        var db = provider.GetRequiredService<AppDbContext>();
        // The failed device insertion shares this tracker with unrelated work and refresh issuance.
        var unrelated = new ApplicationUser
        {
            Id = Guid.NewGuid(), UserName = "unrelated@example.com", Email = "unrelated@example.com",
            DisplayName = "Unrelated", EmailConfirmed = true,
        };
        db.Users.Add(unrelated);
        fault.Enabled = true;
        var attempt = () => service.SignInAsync(new LoginRequest("device-fault@example.com", "Pass1234"), Owner, null, ct);
        if (cancellation)
        {
            await Assert.ThrowsAsync<OperationCanceledException>(attempt);
            Assert.Empty(await db.RefreshTokens.ToListAsync(ct));
        }
        else
        {
            var outcome = Assert.IsType<SignInOutcome>(await attempt());
            Assert.Null(outcome.Device);
            Assert.NotEmpty(outcome.Result.Token);
            Assert.NotNull(outcome.Result.RefreshToken);
            Assert.Single(await db.RefreshTokens.ToListAsync(ct));
            Assert.NotNull(await db.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == unrelated.Id, ct));
        }
        Assert.Empty(db.ChangeTracker.Entries<ApexRacers.Core.Models.KnownDevice>());
    }
}
