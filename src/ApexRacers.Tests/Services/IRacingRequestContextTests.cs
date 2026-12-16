using ApexRacers.Api.Services;
using ApexRacers.Api.Middleware;
using ApexRacers.Core;
using ApexRacers.Core.Models;
using ApexRacers.Data;
using ApexRacers.Tests.Helpers;
using Xunit;
using Microsoft.AspNetCore.Http;

namespace ApexRacers.Tests.Services;

public class IRacingRequestContextTests
{
    [Fact]
    public async Task CallerHeaderCannotSelectPublishedDriverEvidenceNamespace()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = DbContextFactory.Create();
        db.FeatureFlags.RemoveRange(db.FeatureFlags);
        db.FeatureFlags.Add(new FeatureFlag
        {
            Key = "iracing-demo", Name = "Demo", IsEnabled = true, MinimumRole = "Standard",
        });
        await db.SaveChangesAsync(ct);
        var scope = new IRacingDataScope();
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/users/me/stats";
        context.Request.Headers["X-ApexRacers-Driver-Evidence-Namespace"] = "real";
        await new IRacingDataScopeMiddleware(_ => Task.CompletedTask).InvokeAsync(context,
            new IRacingRequestContext(new FeatureFlagEligibility(db), scope));
        Assert.Equal(DataProvenance.Demo, scope.Provenance);
        Assert.Equal("demo", context.Response.Headers["X-ApexRacers-Driver-Evidence-Namespace"]);
    }

    [Theory]
    [InlineData(true, true, DataProvenance.Demo)]
    [InlineData(true, false, DataProvenance.Demo)]
    [InlineData(false, true, DataProvenance.Real)]
    [InlineData(false, false, DataProvenance.Unknown)]
    public async Task ServerFlagsSelectScopeIndependentlyOfNumericDriverIds(
        bool demo, bool live, DataProvenance expected)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = DbContextFactory.Create();
        db.FeatureFlags.RemoveRange(db.FeatureFlags);
        db.FeatureFlags.AddRange(
            new FeatureFlag { Key = "iracing-demo", Name = "Demo", IsEnabled = demo, MinimumRole = "Standard" },
            new FeatureFlag { Key = "iracing-live", Name = "Live", IsEnabled = live, MinimumRole = "Standard" });
        await db.SaveChangesAsync(ct);
        var scope = new IRacingDataScope();
        var request = new IRacingRequestContext(new FeatureFlagEligibility(db), scope);
        Assert.Equal(expected, await request.SelectAsync(null, ct));
        Assert.Equal(expected, scope.Provenance);
        Assert.Throws<InvalidOperationException>(() => scope.Select(DataProvenance.Real));
    }

    /// <summary>
    /// The scope carries the signed-in User, so the race-results filter can keep an excluded Driver
    /// in their own Field (Field Exclusion, #636); a request with no User carries none.
    /// </summary>
    [Fact]
    public async Task SelectingTheScopeRecordsTheRequestsUser()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = DbContextFactory.Create();
        db.FeatureFlags.RemoveRange(db.FeatureFlags);
        db.FeatureFlags.Add(new FeatureFlag { Key = "iracing-live", Name = "Live", IsEnabled = true, MinimumRole = "Standard" });
        var user = new ApplicationUser { Id = Guid.NewGuid(), DisplayName = "Synthetic User",
            UserName = "synthetic@example.invalid", Email = "synthetic@example.invalid" };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        var signedIn = new IRacingDataScope();
        Assert.Equal(DataProvenance.Real,
            await new IRacingRequestContext(new FeatureFlagEligibility(db), signedIn).SelectAsync(user.Id, ct));
        Assert.Equal(user.Id, signedIn.RequestUserId);

        var anonymous = new IRacingDataScope();
        await new IRacingRequestContext(new FeatureFlagEligibility(db), anonymous).SelectAsync(null, ct);
        Assert.Null(anonymous.RequestUserId);
    }
}
