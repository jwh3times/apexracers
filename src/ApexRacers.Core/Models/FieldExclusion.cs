namespace ApexRacers.Core.Models;

/// <summary>
/// A <b>Field Exclusion</b> (CONTEXT.md, ADR 0010): a Driver's request to be left out of every
/// Field. While it is active (<see cref="LiftedAt"/> is null) the race-results query filter drops
/// that Customer ID's rows whenever a Field is read, past races included. Ingestion still stores
/// them, and values iRacing awards are not recomputed. The one exception is the Driver's own
/// request, when they are a Verified User with Personal Analytics Consent: they are still measured
/// in their own Field. At most one active exclusion exists per Customer ID.
/// </summary>
public class FieldExclusion
{
    public Guid Id { get; set; }

    public long CustomerId { get; set; }

    /// <summary>When the Driver asked, as the request email shows.</summary>
    public DateTimeOffset RequestedAt { get; set; }

    public DateTimeOffset AppliedAt { get; set; }

    /// <summary>The Admin who applied it. Not a foreign key, so the record outlives that Admin's
    /// own account.</summary>
    public Guid AppliedByAdminId { get; set; }

    /// <summary>The Admin's note on the request.</summary>
    public string Note { get; set; } = string.Empty;

    /// <summary>When the exclusion was lifted. Always null for now: lifting needs the Driver's
    /// Verified Identity, which doesn't exist yet, so there is no way to set it.</summary>
    public DateTimeOffset? LiftedAt { get; set; }

    /// <summary>What proved the lift came from the Driver. Empty until lifting exists.</summary>
    public string? LiftEvidence { get; set; }
}
