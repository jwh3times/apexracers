using ApexRacers.Api.Telemetry;
using ApexRacers.Core.Models;
using ApexRacers.Tests.Helpers;
using ApexRacers.Tests.PrivacyContract;
using Xunit;

namespace ApexRacers.Tests.Telemetry;

/// <summary>Keeps <c>web/e2e/fixtures/demo-session.ibt</c> byte-for-byte equal to what
/// <see cref="FakeIbtBuilder"/> emits, so the committed fixture follows the builder's format. To regenerate
/// it after a deliberate builder change, run this class with <c>APEXRACERS_WRITE_IBT_FIXTURE=1</c>.</summary>
public class E2eIbtFixtureTests
{
    private const string FixturePath = "web/e2e/fixtures/demo-session.ibt";

    // Car 9911 and Track 9951 match CiCatalogSeeder's synthetic catalog (--ci); web/e2e/telemetry.spec.ts
    // rewrites "DriverUserID: 12345" in place, so the recorder ID keeps its width.
    private static byte[] Expected() => FakeIbtBuilder.Build(laps: 2, lapTime: 90.5f, trackId: 9951,
        trackName: "Cypress International Circuit", configName: "Grand Prix", carId: 9911,
        carName: "Apex GT3 Falcon", carNameShort: "GT3-1", customerId: 12345, driverName: "Jerry Holland").ToArray();

    [Fact]
    public void CommittedFixture_MatchesTheBuilder()
    {
        var path = Path.Combine(CatalogAdmission.RepositoryRoot, FixturePath);
        if (Environment.GetEnvironmentVariable("APEXRACERS_WRITE_IBT_FIXTURE") == "1")
            File.WriteAllBytes(path, Expected());

        Assert.Equal(Expected(), File.ReadAllBytes(path));
    }

    [Fact]
    public void CommittedFixture_CarriesAPracticeSimSession()
    {
        using var stream = File.OpenRead(Path.Combine(CatalogAdmission.RepositoryRoot, FixturePath));

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap =>
        {
            Assert.Equal(0, lap.SimSessionNumber);
            Assert.Equal(LapSessionType.Practice, lap.SimSessionType);
        });
    }
}
