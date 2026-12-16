namespace ApexRacers.Core;

/// <summary>Server-selected request/acquisition origin. Selection is immutable once established.</summary>
public sealed class IRacingDataScope
{
    public DataProvenance Provenance { get; private set; }
    public bool IsSelected { get; private set; }

    /// <summary>
    /// The authenticated User the request is for, or null for an anonymous request, ingestion and
    /// the Seeder. Field reads use it for one thing: a Driver under a Field Exclusion stays in a
    /// Field read for their own request, when this User holds that Driver's verified grant with
    /// Personal Analytics Consent.
    /// </summary>
    public Guid? RequestUserId { get; private set; }

    public IRacingDataScope() { }
    public IRacingDataScope(DataProvenance provenance, Guid? requestUserId = null) => Select(provenance, requestUserId);

    public void Select(DataProvenance provenance, Guid? requestUserId = null)
    {
        if (IsSelected)
            throw new InvalidOperationException("The acquisition scope is already selected.");
        if (!Enum.IsDefined(provenance))
            throw new ArgumentOutOfRangeException(nameof(provenance));
        Provenance = provenance;
        RequestUserId = requestUserId;
        IsSelected = true;
    }
}

public interface IProvenancedData
{
    DataProvenance Provenance { get; set; }
}
