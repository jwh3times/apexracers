using ApexRacers.Core;
using Xunit;

namespace ApexRacers.Tests.IndependentJournal;

/// <summary>
/// How the Field Exclusion journal's records fold into the exclusions in force (#637). Both adapters
/// refuse a bad lift when it is appended, so these records can only reach the fold from a writer
/// bug or a tampered store: whatever the cause, the whole state is unavailable and Real Field output
/// stays closed, rather than an exclusion being dropped or a stray lift being ignored.
/// </summary>
public sealed class FieldExclusionJournalStateTests
{
    private static readonly DateTimeOffset Requested = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid First = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Second = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly Guid Third = Guid.Parse("00000000-0000-0000-0000-000000000003");

    [Fact]
    public void Applies_are_in_force_in_the_order_they_were_recorded_until_a_lift_of_the_same_Driver_ends_one()
    {
        var state = FieldExclusionJournalState.Fold(
        [
            FieldExclusionRecord.Apply(Second, 222, Requested, Requested.AddHours(2)),
            FieldExclusionRecord.Apply(First, 111, Requested, Requested.AddHours(1)),
            Lift(Third, 222, Second),
        ]);

        Assert.True(state.Available);
        Assert.Equal([(First, 111L)], state.Active.Select(r => (r.OperationId, r.CustomerId)));
    }

    public static TheoryData<string> Unfoldable => ["lift of another Driver's apply", "lift of nothing recorded",
        "operation recorded twice", "no Customer ID", "no operation ID", "apply naming a lift", "lift naming itself"];

    [Theory]
    [MemberData(nameof(Unfoldable))]
    public void A_record_the_journal_should_never_hold_makes_every_exclusion_unavailable(string record)
    {
        var apply = FieldExclusionRecord.Apply(First, 111, Requested, Requested);
        FieldExclusionRecord stray = record switch
        {
            "lift of another Driver's apply" => Lift(Second, 222, First),
            "lift of nothing recorded" => Lift(Second, 111, Third),
            "operation recorded twice" => FieldExclusionRecord.Apply(First, 222, Requested, Requested),
            "no Customer ID" => FieldExclusionRecord.Apply(Second, 0, Requested, Requested),
            "no operation ID" => FieldExclusionRecord.Apply(Guid.Empty, 222, Requested, Requested),
            "apply naming a lift" => FieldExclusionRecord.Apply(Second, 222, Requested, Requested) with { LiftsOperationId = First },
            "lift naming itself" => Lift(Second, 111, Second),
            _ => throw new ArgumentOutOfRangeException(nameof(record)),
        };

        var state = FieldExclusionJournalState.Fold([apply, stray]);

        Assert.False(state.Available);
        Assert.Empty(state.Active);
    }

    private static FieldExclusionRecord Lift(Guid operationId, long customerId, Guid lifts) =>
        new(operationId, customerId, FieldExclusionRecordKind.Lift, Requested, Requested.AddDays(1), lifts);
}
