using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>
/// Pending Deletion (#632) through the actual ordinary API: a request signs every session out,
/// refresh and token renewal are refused, a correct sign-in gets only the cancel-only result, and
/// cancelling through the sign-in path restores normal sign-in. Every call here goes through the
/// per-address <c>auth</c> limiter (10 a minute by default), which bounds how much one test asks.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public sealed class AccountDeletionHttpTests(PostgreSqlFixture postgres)
{
    private const string Email = "http-deletion@example.com";
    private const string Password = "SyntheticPass1234!";
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Pending_Deletion_signs_out_refuses_sessions_and_cancelling_through_sign_in_restores_them()
    {
        await using var host = await OrdinaryApiHost.StartAsync(postgres, "deletion-http-synthetic", Ct);
        await SeedUserAsync(host);
        var session = await SignInAsync(host);

        using (var request = Authorized(HttpMethod.Post, "/api/auth/request-deletion", session.Token,
            new RequestAccountDeletionRequest(Password, Email)))
        using (var requested = await host.Client.SendAsync(request, Ct))
        {
            Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
            var body = await requested.Content.ReadFromJsonAsync<AccountDeletionRequestedDto>(Ct);
            Assert.InRange(body!.DeletionDueAt - DateTimeOffset.UtcNow, TimeSpan.FromDays(7) - TimeSpan.FromMinutes(5), TimeSpan.FromDays(7));
        }

        using (var refresh = await host.Client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(session.RefreshToken!), Ct))
            Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);

        // The access token still has its 15 minutes, but it can't be renewed through an account update.
        using (var request = Authorized(HttpMethod.Put, "/api/auth/theme", session.Token, new UpdateThemeRequest("dark")))
        using (var renewed = await host.Client.SendAsync(request, Ct))
            Assert.Equal(HttpStatusCode.Unauthorized, renewed.StatusCode);

        using (var pending = await host.LoginAsync(Email, Password, null, Ct))
        {
            Assert.Equal(HttpStatusCode.Conflict, pending.StatusCode);
            Assert.False(pending.Headers.Contains("Set-Cookie"));
            Assert.True(pending.Headers.CacheControl?.NoStore);
            using var body = JsonDocument.Parse(await pending.Content.ReadAsStringAsync(Ct));
            Assert.Equal(AccountPendingDeletionException.Code, body.RootElement.GetProperty("code").GetString());
            Assert.True(body.RootElement.TryGetProperty("deletionDueAt", out _));
            Assert.False(body.RootElement.TryGetProperty("token", out _));
            Assert.False(body.RootElement.TryGetProperty("refreshToken", out _));
        }

        // A wrong password still gets the one generic refusal: Pending Deletion is never disclosed
        // to anyone who couldn't sign in.
        using (var wrong = await host.LoginAsync(Email, "WrongPassword", null, Ct))
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        using (var wrongCancel = await host.Client.PostAsJsonAsync("/api/auth/cancel-deletion", new LoginRequest(Email, "WrongPassword"), Ct))
            Assert.Equal(HttpStatusCode.Unauthorized, wrongCancel.StatusCode);

        using (var cancelled = await host.Client.PostAsJsonAsync("/api/auth/cancel-deletion", new LoginRequest(Email, Password), Ct))
        {
            Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
            var restored = await cancelled.Content.ReadFromJsonAsync<AuthResultDto>(Ct);
            Assert.False(string.IsNullOrEmpty(restored!.Token));
            Assert.False(string.IsNullOrEmpty(restored.RefreshToken));
        }

        await SignInAsync(host);
    }

    [Fact]
    public async Task The_emailed_link_cancels_through_the_anonymous_route_and_the_cancellation_is_emailed()
    {
        await using var host = await OrdinaryApiHost.StartAsync(postgres, "deletion-link-synthetic", Ct);
        await SeedUserAsync(host);
        var session = await SignInAsync(host);
        using (var request = Authorized(HttpMethod.Post, "/api/auth/request-deletion", session.Token,
            new RequestAccountDeletionRequest(Password, Email)))
        using (var requested = await host.Client.SendAsync(request, Ct))
            Assert.Equal(HttpStatusCode.OK, requested.StatusCode);

        // The email is queued, so it reaches the drop after the response.
        var scheduled = await DroppedAsync(host, "Your ApexRacers account is scheduled for deletion");
        var link = new Uri(scheduled.TextBody.Split('\n').Single(l => l.Contains("/cancel-deletion?", StringComparison.Ordinal)).Trim());
        Assert.Equal("/cancel-deletion", link.AbsolutePath);
        var query = System.Web.HttpUtility.ParseQueryString(link.Query);
        var requestId = Guid.Parse(query["request"]!);
        var token = query["token"]!;

        Assert.Equal("invalid", await CancelByLinkAsync(host, requestId, token + "x"));
        Assert.Equal("cancelled", await CancelByLinkAsync(host, requestId, token));
        Assert.Equal("alreadyCancelled", await CancelByLinkAsync(host, requestId, token));

        await DroppedAsync(host, "Your ApexRacers account deletion was cancelled");
        await SignInAsync(host);
        Assert.Single(Dropped(host), e => e.Subject == "Your ApexRacers account deletion was cancelled");
    }

    [Fact]
    public async Task Only_an_Admin_can_start_a_deletion_for_another_User_and_list_pending_deletions()
    {
        const string adminEmail = "http-deletion-admin@example.com";
        await using var host = await OrdinaryApiHost.StartAsync(postgres, "deletion-admin-synthetic", Ct);
        var userId = await SeedUserAsync(host);
        await SeedUserAsync(host, adminEmail, "Admin");
        var standard = await SignInAsync(host);
        var admin = await SignInAsync(host, adminEmail);
        var start = $"/api/admin/users/{userId:D}/deletion";
        var body = new AdminRequestAccountDeletionRequest("Asked by email from the account's address.");

        using (var request = Authorized(HttpMethod.Post, start, standard.Token, body))
        using (var refused = await host.Client.SendAsync(request, Ct))
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        using (var request = Authorized(HttpMethod.Get, "/api/admin/pending-deletions", standard.Token))
        using (var refused = await host.Client.SendAsync(request, Ct))
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        using (var request = Authorized(HttpMethod.Post, start, admin.Token, body))
        using (var started = await host.Client.SendAsync(request, Ct))
        {
            Assert.Equal(HttpStatusCode.OK, started.StatusCode);
            var result = (await started.Content.ReadFromJsonAsync<AdminAccountDeletionStartedDto>(Ct))!;
            Assert.False(result.AlreadyPending);
            Assert.InRange(result.DeletionDueAt - DateTimeOffset.UtcNow, TimeSpan.FromDays(7) - TimeSpan.FromMinutes(5), TimeSpan.FromDays(7));
        }

        using (var request = Authorized(HttpMethod.Get, "/api/admin/pending-deletions", admin.Token))
        using (var listed = await host.Client.SendAsync(request, Ct))
        {
            Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
            var entry = Assert.Single((await listed.Content.ReadFromJsonAsync<List<AdminPendingDeletionDto>>(Ct))!);
            Assert.Equal((userId, Email, "admin", adminEmail, body.Reason),
                (entry.UserId, entry.Email, entry.Source, entry.RequestedByAdminEmail, entry.Reason));
        }

        // The User is emailed the same cancel link a self-service request sends.
        await DroppedAsync(host, "Your ApexRacers account is scheduled for deletion");
    }

    private async Task<string?> CancelByLinkAsync(OrdinaryApiHost host, Guid requestId, string token)
    {
        using var response = await host.Client.PostAsJsonAsync(
            "/api/auth/cancel-deletion-link", new CancelDeletionLinkRequest(requestId, token), Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AccountDeletionLinkResultDto>(Ct))!.Outcome;
    }

    private async Task<Api.Services.Email.DroppedEmail> DroppedAsync(OrdinaryApiHost host, string subject)
    {
        await OrdinaryApiHost.WaitAsync(() => Task.FromResult(Dropped(host).Any(e => e.Subject == subject)), Ct);
        return Dropped(host).Single(e => e.Subject == subject);
    }

    private static List<Api.Services.Email.DroppedEmail> Dropped(OrdinaryApiHost host) =>
        Directory.GetFiles(host.MailDrop, "*.json")
            .Select(path => JsonSerializer.Deserialize<Api.Services.Email.DroppedEmail>(
                File.ReadAllText(path), JsonSerializerOptions.Web)!)
            .ToList();

    private async Task<AuthResultDto> SignInAsync(OrdinaryApiHost host, string email = Email)
    {
        using var response = await host.LoginAsync(email, Password, null, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResultDto>(Ct))!;
    }

    private static HttpRequestMessage Authorized<T>(HttpMethod method, string path, string token, T body)
    {
        var request = Authorized(method, path, token);
        request.Content = JsonContent.Create(body);
        return request;
    }

    private static HttpRequestMessage Authorized(HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    /// <summary>Creates a confirmed account, in <paramref name="role"/> when one is named (the
    /// API seeds the roles at startup).</summary>
    private async Task<Guid> SeedUserAsync(OrdinaryApiHost host, string email = Email, string? role = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped(_ => new AppDbContext(host.Options));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AppDbContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), UserName = email, Email = email, EmailConfirmed = true, DisplayName = "Synthetic Deletion User",
        };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        if (role is not null)
            Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
        return user.Id;
    }
}
