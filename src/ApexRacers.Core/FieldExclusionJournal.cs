namespace ApexRacers.Core;

public enum FieldExclusionRecordKind { Apply = 1, Lift = 2 }

/// <summary>
/// One Field Exclusion fact in the independent journal (ADR 0010, #637): an exclusion applied for a
/// Customer ID, or a lift of one. It holds the minimum the ADR keeps, and no User, grant, Admin or
/// note: the journal is write-once and outlives the exclusion. <see cref="LiftsOperationId"/> names
/// the applied operation a lift ends, and is null on an apply.
/// </summary>
public sealed record FieldExclusionRecord(Guid OperationId, long CustomerId, FieldExclusionRecordKind Kind,
    DateTimeOffset RequestedAt, DateTimeOffset RecordedAt, Guid? LiftsOperationId = null)
{
    public static FieldExclusionRecord Apply(Guid operationId, long customerId, DateTimeOffset requestedAt, DateTimeOffset appliedAt) =>
        new(operationId, customerId, FieldExclusionRecordKind.Apply, requestedAt, appliedAt);

    /// <summary>Whether <paramref name="other"/> is the same operation, whatever its clocks: a retried
    /// append may only confirm it, and the first record's clocks stand.</summary>
    public bool SameOperation(FieldExclusionRecord other) => OperationId == other.OperationId
        && CustomerId == other.CustomerId && Kind == other.Kind && LiftsOperationId == other.LiftsOperationId;

    /// <summary>An apply names nothing to lift; a lift names the apply it ends. Whether that apply is
    /// recorded, for the same Driver, is checked against the journal: on append, and in the fold.</summary>
    public bool WellFormed => CustomerId > 0 && OperationId != Guid.Empty
        && (Kind == FieldExclusionRecordKind.Apply ? LiftsOperationId is null
            : Kind == FieldExclusionRecordKind.Lift && LiftsOperationId is not null);
}

/// <summary>The applies no lift has ended, or unavailable when the journal couldn't be read whole.</summary>
public sealed record FieldExclusionJournalState(bool Available, IReadOnlyList<FieldExclusionRecord> Active)
{
    public static FieldExclusionJournalState Unavailable { get; } = new(false, []);

    /// <summary>Folds every record into the active applies. Returns unavailable when a record is
    /// malformed, or a lift names no apply of the same Customer ID: records were lost or moved.</summary>
    public static FieldExclusionJournalState Fold(IEnumerable<FieldExclusionRecord> records)
    {
        var all = records.ToList();
        if (all.Any(r => !r.WellFormed) || all.Select(r => r.OperationId).Distinct().Count() != all.Count) return Unavailable;
        var applies = all.Where(r => r.Kind == FieldExclusionRecordKind.Apply).ToDictionary(r => r.OperationId);
        var lifted = new HashSet<Guid>();
        foreach (var lift in all.Where(r => r.Kind == FieldExclusionRecordKind.Lift))
        {
            if (!applies.TryGetValue(lift.LiftsOperationId!.Value, out var apply) || apply.CustomerId != lift.CustomerId)
                return Unavailable;
            lifted.Add(apply.OperationId);
        }
        return new(true, [.. applies.Values.Where(a => !lifted.Contains(a.OperationId))
            .OrderBy(a => a.RecordedAt).ThenBy(a => a.OperationId)]);
    }
}

/// <summary>
/// The write-once record of Field Exclusions, kept where a primary-database restore can't reach it,
/// so a restore can't silently undo one. Like the enforcement journal it only withholds: no record
/// puts a Driver back into a Field except a lift, which needs Verified Identity.
/// </summary>
public interface IFieldExclusionJournal
{
    Task<FieldExclusionJournalState> ReadFieldExclusionsAsync(CancellationToken ct = default);

    /// <summary>Appends <paramref name="record"/>, or returns the stored record when the operation is
    /// already there. Throws <see cref="InvalidOperationException"/> when the journal is unavailable,
    /// or holds a different operation under the same ID.</summary>
    Task<FieldExclusionRecord> AppendFieldExclusionAsync(FieldExclusionRecord record, CancellationToken ct = default);
}

/// <summary>
/// Whether this process has reconciled the database's Field Exclusions with the journal (#637). A
/// restored database can lack exclusions the journal holds, so until a reconciliation succeeds Real
/// Field readers refuse output. Each reconciliation pass records its outcome: a pass that can't read
/// the journal closes Field output again, since the database can't be shown current.
/// </summary>
public sealed class FieldExclusionGuard
{
    private volatile bool current;

    public bool Current => current;

    public void Record(bool reconciled) => current = reconciled;
}

/// <summary>A Field Exclusion workflow that can't go ahead because the journal can't confirm it:
/// an apply the journal can't record, or a Real Field read before reconciliation. Answered with 503.</summary>
public sealed class FieldExclusionUnavailableException(string message) : Exception(message)
{
    public const string ApplyRefused =
        "Field Exclusion is unavailable: the journal couldn't confirm it, so it isn't in force yet. Retry later.";
    public const string ReadRefused =
        "Field statistics are unavailable until Field Exclusions are reconciled. Retry later.";
}

public sealed class UnavailableFieldExclusionJournal : IFieldExclusionJournal
{
    public Task<FieldExclusionJournalState> ReadFieldExclusionsAsync(CancellationToken ct = default) =>
        Task.FromResult(FieldExclusionJournalState.Unavailable);

    public Task<FieldExclusionRecord> AppendFieldExclusionAsync(FieldExclusionRecord record, CancellationToken ct = default) =>
        Task.FromException<FieldExclusionRecord>(new InvalidOperationException("The Field Exclusion journal is unavailable."));
}
