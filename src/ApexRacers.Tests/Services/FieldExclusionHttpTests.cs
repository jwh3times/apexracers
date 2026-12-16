using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApexRacers.Api.Dtos;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>
/// The Field Exclusion Admin routes (#636) through the actual ordinary API: only an Admin can apply
/// an exclusion or list them, and applying the same one again changes nothing.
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
    public async Task Only_an_Admin_can_apply_and_list_Field_Exclusions_and_applying_one_twice_changes_nothing()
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

        AdminFieldExclusionAppliedDto first;
        using (var request = Authorized(HttpMethod.Post, admin.Token, body))
        using (var applied = await host.Client.SendAsync(request, Ct))
        {
            Assert.Equal(HttpStatusCode.OK, applied.StatusCode);
            first = (await applied.Content.ReadFromJsonAsync<AdminFieldExclusionAppliedDto>(Ct))!;
            Assert.False(first.AlreadyApplied);
        }
        using (var request = Authorized(HttpMethod.Post, admin.Token, body with { Note = "A second request." }))
        using (var again = await host.Client.SendAsync(request, Ct))
        {
            Assert.Equal(HttpStatusCode.OK, again.StatusCode);
            var second = (await again.Content.ReadFromJsonAsync<AdminFieldExclusionAppliedDto>(Ct))!;
            Assert.Equal((first.Id, first.AppliedAt, true), (second.Id, second.AppliedAt, second.AlreadyApplied));
        }

        using (var request = Authorized(HttpMethod.Get, admin.Token))
        using (var listed = await host.Client.SendAsync(request, Ct))
        {
            Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
            var entry = Assert.Single((await listed.Content.ReadFromJsonAsync<List<AdminFieldExclusionDto>>(Ct))!);
            Assert.Equal((first.Id, 7777L, AdminEmail, "Emailed request."),
                (entry.Id, entry.CustomerId, entry.AppliedByAdminEmail, entry.Note));
        }

        // An invalid request is a 400 and records nothing.
        using (var request = Authorized(HttpMethod.Post, admin.Token, body with { CustomerId = 8888, Note = " " }))
        using (var invalid = await host.Client.SendAsync(request, Ct))
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    private async Task<AuthResultDto> SignInAsync(OrdinaryApiHost host, string email)
    {
        using var response = await host.LoginAsync(email, Password, null, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResultDto>(Ct))!;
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
