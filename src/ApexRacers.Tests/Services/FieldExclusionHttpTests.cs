using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApexRacers.Api.Dtos;
using ApexRacers.Core;
using ApexRacers.Core.Models;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>
/// The Field Exclusion Admin routes (#636) through the actual ordinary API: only an Admin can apply
/// an exclusion or list them, and applying the same one again changes nothing. The ordinary API
/// has no independent journal configured, so a new exclusion is refused with 503 and nothing is
/// recorded (#637): it is never written to the database alone.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public sealed class FieldExclusionHttpTests(PostgreSqlFixture postgres)
{
    private const string Password = "SyntheticPass1234!";
    private const string StandardEmail = "http-exclusion-user@example.com";
    private const string AdminEmail = "http-exclusion-admin@example.com";
    private const string Route = "/api/admin/field-exclusions";
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Only_an_Admin_can_apply_and_list_Field_Exclusions_and_with_no_journal_a_new_one_is_refused()
    {
        await using var host = await OrdinaryApiHost.StartAsync(postgres, "field-exclusion-synthetic", Ct);
        await SeedUserAsync(host, StandardEmail);
        await SeedUserAsync(host, AdminEmail, "Admin");
        var standard = await SignInAsync(host, StandardEmail);
        var admin = await SignInAsync(host, AdminEmail);
        var body = new AdminApplyFieldExclusionRequest(7777, DateTimeOffset.UtcNow.AddDays(-1), "Emailed request.");

        using (var request = Authorized(HttpMethod.Post, standard.Token, body))
        using (var refused = await host.Client.SendAsync(request, Ct))
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        using (var request = Authorized(HttpMethod.Get, standard.Token))
        using (var refused = await host.Client.SendAsync(request, Ct))
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);

        // With no journal to record it, a new exclusion is refused, uncacheably, and nothing is written.
        using (var request = Authorized(HttpMethod.Post, admin.Token, body))
        using (var refused = await host.Client.SendAsync(request, Ct))
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, refused.StatusCode);
            Assert.True(refused.Headers.CacheControl?.NoStore);
            var problem = (await refused.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(Ct))!;
            Assert.Equal((503, FieldExclusionUnavailableException.ApplyRefused), (problem.Status, problem.Detail));
        }
        await using (var db = new AppDbContext(host.Options))
            Assert.Empty(await db.FieldExclusions.ToListAsync(Ct));

        // One already in force (as an earlier apply left it) is answered without the journal.
        var existing = await SeedExclusionAsync(host, 7777, AdminEmail);
        using (var request = Authorized(HttpMethod.Post, admin.Token, body with { Note = "A second request." }))
        using (var again = await host.Client.SendAsync(request, Ct))
        {
            Assert.Equal(HttpStatusCode.OK, again.StatusCode);
            var second = (await again.Content.ReadFromJsonAsync<AdminFieldExclusionAppliedDto>(Ct))!;
            Assert.Equal((existing.Id, true), (second.Id, second.AlreadyApplied));
        }

        using (var request = Authorized(HttpMethod.Get, admin.Token))
        using (var listed = await host.Client.SendAsync(request, Ct))
        {
            Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
            var entry = Assert.Single((await listed.Content.ReadFromJsonAsync<List<AdminFieldExclusionDto>>(Ct))!);
            Assert.Equal((existing.Id, 7777L, AdminEmail, "Emailed request."),
                (entry.Id, entry.CustomerId, entry.AppliedByAdminEmail, entry.Note));
        }

        // An invalid request is a 400 and records nothing.
        using (var request = Authorized(HttpMethod.Post, admin.Token, body with { CustomerId = 8888, Note = " " }))
        using (var invalid = await host.Client.SendAsync(request, Ct))
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    /// <summary>
    /// The actual API process holds Real Field output closed until it has reconciled Field
    /// Exclusions with the journal. It has none here, so its startup pass can't, and the Real Series
    /// list, whose counts come from Fields, is refused, uncacheably, rather than counting a Driver a
    /// restore may have put back. This is the process's own context and guard, not a test's.
    /// </summary>
    [Fact]
    public async Task With_no_journal_to_reconcile_against_the_API_refuses_the_Real_Series_list()
    {
        await using var host = await OrdinaryApiHost.StartAsync(postgres, "field-exclusion-guard", Ct);
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3);
        await using (var db = new AppDbContext(host.Options))
        {
            var live = await db.FeatureFlags.SingleAsync(f => f.Key == "iracing-live", Ct);
            live.IsEnabled = true;
            live.MinimumRole = "Standard";
            db.Series.Add(new Series { Id = 1, Name = "Synthetic Series" });
            db.Seasons.Add(new Season { Id = 10, SeriesId = 1, Year = 2026, Quarter = 4, Active = true });
            db.Tracks.Add(new Track { Id = 101, Name = "Synthetic venue", ConfigName = "Full" });
            db.Weeks.Add(new Week { Id = Guid.NewGuid(), SeasonId = 10, RaceWeekIndex = 0, TrackId = 101, StartDate = start,
                EndTime = new DateTimeOffset(start.AddDays(7).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) });
            await db.SaveChangesAsync(Ct);
        }

        using var refused = await host.Client.GetAsync("/api/series", Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, refused.StatusCode);
        Assert.True(refused.Headers.CacheControl?.NoStore);
        var problem = (await refused.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(Ct))!;
        Assert.Equal(FieldExclusionUnavailableException.ReadRefused, problem.Detail);
    }

    private async Task<AuthResultDto> SignInAsync(OrdinaryApiHost host, string email)
    {
        using var response = await host.LoginAsync(email, Password, null, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResultDto>(Ct))!;
    }

    private async Task<FieldExclusion> SeedExclusionAsync(OrdinaryApiHost host, long customerId, string adminEmail)
    {
        await using var db = new AppDbContext(host.Options);
        var adminId = await db.Users.Where(u => u.Email == adminEmail).Select(u => u.Id).SingleAsync(Ct);
        var exclusion = new FieldExclusion
        {
            Id = Guid.NewGuid(), CustomerId = customerId, RequestedAt = DateTimeOffset.UtcNow.AddDays(-2),
            AppliedAt = DateTimeOffset.UtcNow.AddDays(-1), AppliedByAdminId = adminId, Note = "Emailed request.",
        };
        db.FieldExclusions.Add(exclusion);
        await db.SaveChangesAsync(Ct);
        return exclusion;
    }

    private static HttpRequestMessage Authorized(HttpMethod method, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, Route);
        if (body is not null) request.Content = JsonContent.Create(body);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    /// <summary>Creates a confirmed account, in <paramref name="role"/> when one is named (the API
    /// seeds the roles at startup).</summary>
    private async Task SeedUserAsync(OrdinaryApiHost host, string email, string? role = null)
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
            Id = Guid.NewGuid(), UserName = email, Email = email, EmailConfirmed = true, DisplayName = "Synthetic Exclusion User",
        };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        if (role is not null)
            Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
    }
}
