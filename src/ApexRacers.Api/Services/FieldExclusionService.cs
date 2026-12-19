using ApexRacers.Api.Dtos;
using ApexRacers.Core;
using ApexRacers.Data;
using ApexRacers.Data.EntityConfigurations;
using Microsoft.EntityFrameworkCore;

namespace ApexRacers.Api.Services;

/// <summary>
/// The Admin's side of Field Exclusion (#636, ADR 0010). A Driver without an account emails a
/// request; an Admin who accepts it applies an exclusion for that Customer ID here, and the Driver
/// leaves every Real Field from the next read (Demo Drivers are synthetic, so Demo Fields are never
/// touched). Applying it again changes nothing. There is no lift:
/// lifting needs the Driver's Verified Identity. The journal records each exclusion before the
/// database does (#637); when it can't, the apply is refused with 503 and nothing is recorded.
/// </summary>
public class FieldExclusionService(AppDbContext db, TimeProvider clock, IFieldExclusionJournal journal)
{
    public const string CustomerIdInvalid = "Enter the Driver's iRacing Customer ID.";
    public const string RequestedAtRequired = "Enter the date the Driver asked.";
    public const string RequestedInFuture = "The request date can't be in the future.";
    public const string NoteRequired = "Record a note on the request.";
    public static readonly string NoteTooLong =
        $"The note can be at most {FieldExclusionConfiguration.TextMaxLength} characters.";

    /// <exception cref="ArgumentException">The Customer ID, request date or note is invalid; nothing
    /// is recorded.</exception>
    public async Task<AdminFieldExclusionAppliedDto> ApplyAsync(Guid adminId, AdminApplyFieldExclusionRequest request,
        CancellationToken ct = default)
    {
        if (request.CustomerId is <= 0 or > int.MaxValue)
            throw new ArgumentException(CustomerIdInvalid, nameof(request));
        if (request.RequestedAt == default)
            throw new ArgumentException(RequestedAtRequired, nameof(request));
        if (request.RequestedAt > clock.GetUtcNow())
            throw new ArgumentException(RequestedInFuture, nameof(request));
        var note = request.Note?.Trim();
        if (string.IsNullOrEmpty(note))
            throw new ArgumentException(NoteRequired, nameof(request));
        if (note.Length > FieldExclusionConfiguration.TextMaxLength)
            throw new ArgumentException(NoteTooLong, nameof(request));

        var (exclusion, applied) = await new FieldExclusionStore(db, clock, journal)
            .ApplyAsync(request.CustomerId, request.RequestedAt, adminId, note, ct);
        return new AdminFieldExclusionAppliedDto(exclusion.Id, exclusion.AppliedAt, AlreadyApplied: !applied);
    }

    /// <summary>Every active Field Exclusion, most recently applied first.</summary>
    public async Task<IReadOnlyList<AdminFieldExclusionDto>> ListAsync(CancellationToken ct = default) =>
        await (
            from e in db.FieldExclusions.AsNoTracking()
            where e.LiftedAt == null
            join admin in db.Users on e.AppliedByAdminId equals admin.Id into admins
            from admin in admins.DefaultIfEmpty()
            orderby e.AppliedAt descending, e.Id
            select new AdminFieldExclusionDto(e.Id, e.CustomerId, e.RequestedAt, e.AppliedAt,
                admin == null ? null : admin.Email, e.Note)).ToListAsync(ct);
}
