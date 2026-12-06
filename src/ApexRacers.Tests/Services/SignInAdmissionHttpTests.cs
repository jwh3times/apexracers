using System.Net;
using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>
/// Actual ordinary Program/controller/limiter over disposable loopback PostgreSQL. A fixture-only
/// trigger holds the fifth paired admission; no production registration or limiter is replaced.
/// Account failure accounting witnesses checked wrong passwords, rather than claimed attempts.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public sealed class SignInAdmissionHttpTests(PostgreSqlFixture postgres)
{
    private const string Email = "http-admission@example.com";
    private const string Password = "SyntheticPass1234!";
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OwnedDeviceConcurrentFallbackCannotAddPasswordChecksBelowDefaultTransportLimit()
    {
        await using var host = await StartAsync();
        var cookie = await LoginCookieAsync(host, Email);
        for (var i = 0; i < 4; i++) await RefusalAsync(host, cookie);
        await using var control = new NpgsqlConnection(host.Connection);
        await control.OpenAsync(Ct);
        await ExecuteAsync(control, "SELECT pg_advisory_lock(453510)", Ct);
        await ExecuteAsync(control, """
            CREATE FUNCTION identity.hold_fifth_device_admission() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF EXISTS (SELECT 1 FROM identity."KnownDevices"
                           WHERE "UserId" = NEW."UserId" AND "FailureCount" = 5) THEN
                    PERFORM pg_advisory_xact_lock(453510);
                END IF;
                RETURN NEW;
            END $$;
            CREATE TRIGGER hold_fifth_device_admission BEFORE INSERT ON identity."SignInAddressFailures"
            FOR EACH ROW EXECUTE FUNCTION identity.hold_fifth_device_admission();
            """, Ct);
        var a = RefusalAsync(host, cookie);
        Task? b = null;
        try
        {
            await WaitAsync(async () => await WaitingAsync(control, "advisory"), Ct);
            b = RefusalAsync(host, cookie);
            // The repaired path waits for A's User row. The vulnerable path instead completes B's
            // address fallback while A's address claim is held; both are observed without a delay
            // masquerading as evidence of admission serialization.
            await WaitAsync(async () => b.IsCompleted || await WaitingAsync(control, "transactionid", "FOR UPDATE"), Ct);
        }
        finally
        {
            await ExecuteAsync(control, "SELECT pg_advisory_unlock(453510)", CancellationToken.None);
        }
        await a;
        Assert.NotNull(b);
        await b;
        await AssertCheckedFailuresAsync(host, 5);
        await AssertNoticeAsync(host);
        // One successful cookie mint + six refusals consumed seven default auth permits.
        for (var request = 8; request <= 10; request++) await RefusalAsync(host, cookie);
        using var capped = await host.LoginAsync(Email, "WrongPassword", cookie, Ct);
        Assert.Equal(HttpStatusCode.TooManyRequests, capped.StatusCode);
        await AssertCheckedFailuresAsync(host, 5);
        await AssertNoticeAsync(host);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("arbitrary")]
    [InlineData("unowned")]
    [InlineData("owned-sequential")]
    public async Task CookieControlsRetainDefaultFiveChecksAndEleventhRequestCap(string mode)
    {
        await using var host = await StartAsync();
        string? cookie = mode switch
        {
            "unowned" => await LoginCookieAsync(host, "other-http-admission@example.com"),
            "owned-sequential" => await LoginCookieAsync(host, Email),
            "arbitrary" => "synthetic-unrecognised-device",
            _ => null,
        };
        for (var i = 0; i < 6; i++) await RefusalAsync(host, cookie);
        await AssertCheckedFailuresAsync(host, 5);
        await AssertNoticeAsync(host);
        var consumed = mode is "unowned" or "owned-sequential" ? 7 : 6;
        for (var i = consumed; i < 10; i++) await RefusalAsync(host, cookie);
        using var capped = await host.LoginAsync(Email, "WrongPassword", cookie, Ct);
        Assert.Equal(HttpStatusCode.TooManyRequests, capped.StatusCode);
        await AssertCheckedFailuresAsync(host, 5);
        await AssertNoticeAsync(host);
    }

    private async Task RefusalAsync(OrdinaryApiHost host, string? cookie)
    {
        using var response = await host.LoginAsync(Email, "WrongPassword", cookie, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        using var body = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal("Invalid email or password.", body.RootElement.GetProperty("detail").GetString());
        Assert.Equal(401, body.RootElement.GetProperty("status").GetInt32());
        Assert.False(body.RootElement.TryGetProperty("token", out _));
        Assert.False(body.RootElement.TryGetProperty("refreshToken", out _));
    }

    private async Task AssertCheckedFailuresAsync(OrdinaryApiHost host, int count)
    {
        await using var db = new AppDbContext(host.Options);
        Assert.Equal(count, (await db.SignInAccountFailures.SingleAsync(Ct)).FailureCount);
    }

    private async Task AssertNoticeAsync(OrdinaryApiHost host)
    {
        await using var db = new AppDbContext(host.Options);
        Assert.NotNull((await db.SignInAccountFailures.SingleAsync(Ct)).NoticeSentAt);
        await WaitAsync(() => Task.FromResult(Directory.GetFiles(host.MailDrop, "*.json").Length == 1), Ct);
        Assert.Single(Directory.GetFiles(host.MailDrop, "*.json"));
    }

    private async Task<bool> WaitingAsync(NpgsqlConnection control, string wait, string? query = null)
    {
        await using var command = new NpgsqlCommand("""
            SELECT EXISTS (SELECT 1 FROM pg_stat_activity
            WHERE application_name = 'signin-http-synthetic' AND wait_event = @wait
            AND (@query::text IS NULL OR query LIKE '%' || @query || '%'))
            """, control);
        command.Parameters.AddWithValue("wait", wait);
        command.Parameters.AddWithValue("query", (object?)query ?? DBNull.Value);
        return (bool)(await command.ExecuteScalarAsync(Ct))!;
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static Task WaitAsync(Func<Task<bool>> predicate, CancellationToken ct) =>
        OrdinaryApiHost.WaitAsync(predicate, ct);

    private async Task<OrdinaryApiHost> StartAsync()
    {
        var host = await OrdinaryApiHost.StartAsync(postgres, "signin-http-synthetic", Ct);
        try
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddScoped(_ => new AppDbContext(host.Options));
            services.AddIdentityCore<ApplicationUser>().AddEntityFrameworkStores<AppDbContext>();
            await using var provider = services.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var email in new[] { Email, "other-http-admission@example.com" })
                Assert.True((await users.CreateAsync(new ApplicationUser
                {
                    Id = Guid.NewGuid(), UserName = email, Email = email, EmailConfirmed = true,
                    DisplayName = "Synthetic HTTP User",
                }, Password)).Succeeded);
            return host;
        }
        catch { await host.DisposeAsync(); throw; }
    }

    private async Task<string> LoginCookieAsync(OrdinaryApiHost host, string email)
    {
        using var response = await host.LoginAsync(email, Password, null, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';')[0].Split('=', 2)[1];
    }
}
