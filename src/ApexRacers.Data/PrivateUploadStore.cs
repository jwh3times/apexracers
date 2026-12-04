using ApexRacers.Core.PercentileHistory;
using System.Security.Cryptography;
using System.Text;
using ApexRacers.Core;
using ApexRacers.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ApexRacers.Data;

/// <summary>Owns typed upload persistence and recovery within Driver/copy coordination.
/// Caller-provided identifiers, claims, file names and recorder names never establish authority.</summary>
public sealed class PrivateUploadStore(AppDbContext db, TimeProvider clock, IDriverEnforcementJournal journal)
{
    public async Task<PrivateUploadReceipt> CaptureAsync(DriverAccess owner, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(ct);
        await CheckOwnerAsync(owner, ct);
        var purpose = await db.EvidencePurposes.AsNoTracking().FirstOrDefaultAsync(p => p.GrantId == owner.GrantId
            && p.Kind == EvidencePurposeKind.Personal && p.OriginalEndedAt == null && p.GrantRevision == owner.Revision, ct);
        if (purpose is null)
        {
            purpose = new EvidencePurpose
            {
                Id = Guid.NewGuid(),
                Provenance = DataProvenance.Demo,
                Kind = EvidencePurposeKind.Personal,
                GrantId = owner.GrantId,
                GrantRevision = owner.Revision,
                CreatedAt = Now
            };
            db.EvidencePurposes.Add(purpose);
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return new(owner, purpose.Id, purpose.Generation, purpose.EvidenceVersion, Now);
    }

    public async Task<Guid> CommitAsync(PrivateUploadReceipt receipt, PrivateUploadData data, CancellationToken ct = default) =>
        (await CommitAsync(receipt, [data], ct))[0];

    /// <summary>Commits every Sim Session of one recording as its own source, atomically, under one
    /// receipt (#193). Returns each source's copy marker in order; a Sim Session already stored
    /// returns its existing marker.</summary>
    public async Task<IReadOnlyList<Guid>> CommitAsync(PrivateUploadReceipt receipt, IReadOnlyList<PrivateUploadData> uploads,
        CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await LockAsync(ct);
            await CheckOwnerAsync(receipt.Owner, ct);
            var purpose = await db.EvidencePurposes.AsNoTracking().SingleOrDefaultAsync(p => p.Id == receipt.PurposeId, ct);
            if (purpose is null || purpose.Kind != EvidencePurposeKind.Personal || purpose.Provenance != DataProvenance.Demo
                || purpose.GrantId != receipt.Owner.GrantId || purpose.GrantRevision != receipt.Owner.Revision
                || purpose.Generation != receipt.Generation || purpose.EvidenceVersion != receipt.PurposeVersion
                || purpose.OriginalEndedAt is not null || receipt.OriginalAcquiredAt < purpose.CreatedAt || receipt.OriginalAcquiredAt > Now)
                throw new EvidenceCopyUnavailableException();
            if (uploads.Count == 0 || uploads.Any(data => !Enum.IsDefined(data.SessionType) || data.Laps.Count == 0
                    || data.Laps.Any(l => l.LapNumber <= 0 || !double.IsFinite(l.LapTimeSeconds) || l.LapTimeSeconds <= 0)
                    || data.Laps.Select(l => l.LapNumber).Distinct().Count() != data.Laps.Count)
                || uploads.Select(d => (d.CarId, d.TrackId, d.RecordedAt, d.SimSessionNumber)).Distinct().Count() != uploads.Count)
                throw new ArgumentException("A valid timed upload is required.");
            foreach (var (carId, trackId) in uploads.Select(d => (d.CarId, d.TrackId)).Distinct())
                if (!await db.Cars.AnyAsync(c => c.Id == carId, ct) || !await db.Tracks.AnyAsync(t => t.Id == trackId, ct))
                    throw new InvalidOperationException("This telemetry's car or track is not in the catalog yet.");
            var scope = receipt.Owner.Scope;
            var carIds = uploads.Select(d => d.CarId).Distinct().ToArray();
            var trackIds = uploads.Select(d => d.TrackId).Distinct().ToArray();
            var recordedAts = uploads.Select(d => d.RecordedAt).Distinct().ToArray();
            var candidates = await db.PrivateUploadSessions.AsNoTracking().Where(s => s.Provenance == scope.Provenance
                && s.UserId == scope.UserId && s.CustomerId == scope.CustomerId && carIds.Contains(s.CarId)
                && trackIds.Contains(s.TrackId) && recordedAts.Contains(s.RecordedAt)).ToListAsync(ct);
            var markers = new List<Guid>(uploads.Count);
            var added = new List<PrivateUploadData>();
            foreach (var data in uploads)
            {
                var existing = candidates.SingleOrDefault(s => s.CarId == data.CarId && s.TrackId == data.TrackId
                    && s.RecordedAt == data.RecordedAt && s.SimSessionNumber == data.SimSessionNumber);
                if (existing is not null)
                {
                    if (!await AvailableSessions(receipt.Owner).AnyAsync(s => s.Id == existing.Id, ct)) throw new EvidenceCopyUnavailableException();
                    markers.Add(existing.EvidenceCopyId);
                    continue;
                }
                // A recording with no SessionNum channel keeps the key it had before Sim Sessions were stored.
                var simSessionKey = data.SimSessionNumber is int number ? FormattableString.Invariant($":{number}") : "";
                var marker = new EvidenceCopyMarker
                {
                    Id = Guid.NewGuid(),
                    PurposeId = purpose.Id,
                    Generation = purpose.Generation,
                    Kind = EvidenceCopyKind.PrivateUpload,
                    Provenance = scope.Provenance,
                    Version = 1,
                    KeyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                        $"private-upload:{scope.UserId}:{scope.CustomerId}:{data.CarId}:{data.TrackId}:{data.RecordedAt.UtcTicks}{simSessionKey}"))),
                    OriginalAcquiredAt = receipt.OriginalAcquiredAt
                };
                db.EvidenceCopyMarkers.Add(marker);
                db.PrivateUploadSessions.Add(new PrivateUploadSession
                {
                    Id = Guid.NewGuid(),
                    UserId = scope.UserId,
                    CustomerId = scope.CustomerId,
                    Provenance = scope.Provenance,
                    EvidenceCopyId = marker.Id,
                    CarId = data.CarId,
                    TrackId = data.TrackId,
                    RecordedAt = data.RecordedAt,
                    SessionType = data.SessionType,
                    SimSessionNumber = data.SimSessionNumber,
                    Laps = data.Laps.Select(l => new PrivateUploadedLap
                    {
                        Id = Guid.NewGuid(),
                        LapNumber = l.LapNumber,
                        LapTimeSeconds = l.LapTimeSeconds
                    }).ToList()
                });
                markers.Add(marker.Id);
                added.Add(data);
            }
            if (added.Count == 0) return markers;
            // A newly contributed lap can change every owner summary for this car/track.
            // Invalidate derivatives while keeping the earlier private sources available,
            // and advance preparation version so delayed writers cannot publish old input sets.
            var copies = new EvidenceCopyLifecycle(db, clock, journal);
            foreach (var (carId, trackId) in added.Select(d => (d.CarId, d.TrackId)).Distinct())
            {
                var priorSources = await AvailableSessions(receipt.Owner).Where(s => s.CarId == carId && s.TrackId == trackId)
                    .Select(s => s.EvidenceCopyId).ToArrayAsync(ct);
                foreach (var source in priorSources) await copies.InvalidateDependentsAsync(source, Now, ct);
            }
            var currentPurpose = await db.EvidencePurposes.SingleAsync(p => p.Id == receipt.PurposeId, ct);
            await db.Entry(currentPurpose).ReloadAsync(ct);
            currentPurpose.EvidenceVersion++;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return markers;
        }
        catch { db.ChangeTracker.Clear(); throw; }
    }

    public async Task<IReadOnlyList<PrivateUploadedBest>> ReadBestsAsync(DriverAccess owner, CancellationToken ct = default) =>
        (await ReadSnapshotAsync(owner, ct)).Bests;

    public async Task<PrivateUploadSnapshot> ReadSnapshotAsync(DriverAccess owner, CancellationToken ct = default)
    {
        var preparation = await CaptureAsync(owner, ct);
        var sources = await (from session in AvailableSessions(owner)
                             join marker in db.EvidenceCopyMarkers.AsNoTracking() on session.EvidenceCopyId equals marker.Id
                             select new EvidenceSourceVersion(marker.Id, marker.Version)).ToListAsync(ct);
        var sessions = await AvailableSessions(owner).Include(s => s.Laps).ToListAsync(ct);
        var cars = await db.Cars.Where(c => sessions.Select(s => s.CarId).Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);
        var tracks = await db.Tracks.Where(t => sessions.Select(s => s.TrackId).Contains(t.Id)).ToDictionaryAsync(t => t.Id, ct);
        if (sessions.Count != sources.Count || sessions.Any(s => !sources.Any(v => v.CopyId == s.EvidenceCopyId)))
            throw new EvidenceCopyUnavailableException();
        var snapshot = new PrivateUploadSnapshot(preparation, sessions.GroupBy(s => new { s.CarId, s.TrackId }).Select(g => new PrivateUploadedBest(g.Key.CarId,
            g.Key.TrackId, cars[g.Key.CarId].Name, tracks[g.Key.TrackId].Name,
            ConfigurationName.NullIfAbsent(tracks[g.Key.TrackId].ConfigName), g.SelectMany(s => s.Laps).Min(l => l.LapTimeSeconds),
            g.Sum(s => s.Laps.Count), g.Max(s => s.RecordedAt))).OrderByDescending(b => b.LastRecordedAt).ToList(), sources);
        if (!await SnapshotCurrentAsync(owner, snapshot, ct)) throw new EvidenceCopyUnavailableException();
        return snapshot;
    }

    public async Task<bool> SnapshotCurrentAsync(DriverAccess owner, PrivateUploadSnapshot snapshot,
        CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(ct);
        try { await CheckOwnerAsync(owner, ct); }
        catch (EvidenceCopyUnavailableException) { return false; }
        var receipt = snapshot.Preparation;
        if (receipt.Owner != owner || !await db.EvidencePurposes.AsNoTracking().AnyAsync(p => p.Id == receipt.PurposeId
            && p.GrantId == owner.GrantId && p.GrantRevision == owner.Revision && p.Kind == EvidencePurposeKind.Personal
            && p.Provenance == owner.Scope.Provenance && p.OriginalEndedAt == null
            && p.Generation == receipt.Generation && p.EvidenceVersion == receipt.PurposeVersion, ct)) return false;
        var current = await (from session in AvailableSessions(owner)
                             join marker in db.EvidenceCopyMarkers.AsNoTracking() on session.EvidenceCopyId equals marker.Id
                             select new EvidenceSourceVersion(marker.Id, marker.Version)).ToListAsync(ct);
        return snapshot.Sources.Count == current.Count && snapshot.Sources.All(s => current.Contains(s));
    }

    internal IQueryable<PrivateUploadSession> AvailableSessions(DriverAccess owner) => db.PrivateUploadSessions.AsNoTracking()
        .Where(s => s.UserId == owner.Scope.UserId && s.CustomerId == owner.Scope.CustomerId && s.Provenance == owner.Scope.Provenance
            && db.EvidenceCopyMarkers.Any(c => c.Id == s.EvidenceCopyId && c.Kind == EvidenceCopyKind.PrivateUpload
                && c.UnavailableAt == null && c.VerifiedRemovedAt == null && db.EvidencePurposes.Any(p => p.Id == c.PurposeId
                    && p.Kind == EvidencePurposeKind.Personal && p.OriginalEndedAt == null && p.Generation == c.Generation
                    && p.GrantId == owner.GrantId && p.GrantRevision == owner.Revision)));

    // Reviewed compatibility: the original typed calculator admitted every locally supported
    // upload type. This adapter names that selection explicitly; it never labels old stored rows.
    public Task<PrivateOwnerPercentile?> CalculatePercentileAsync(DriverAccess owner, Guid weekId, int carId,
        CancellationToken ct = default) =>
        CalculatePercentileAsync(owner, weekId, carId, PercentileSelection.FromRequest(true, null), ct);

    public async Task<PrivateOwnerPercentile?> CalculatePercentileAsync(DriverAccess owner, Guid weekId, int carId,
        PercentileSelection selection, CancellationToken ct = default)
    {
        await CheckOwnerAsync(owner, ct);
        var seriesId = await db.Weeks.Where(w => w.Id == weekId).Select(w => (int?)w.Season.SeriesId).SingleOrDefaultAsync(ct);
        if (seriesId is null) return null;
        var batch = await new PercentileRefresh(db, clock, journal).RefreshPersonalAsync(owner, selection, seriesId.Value, [weekId], [carId], ct);
        var reading = batch.Readings.Single();
        return reading.PersonalBest is { } best
            ? new(best.LapSeconds, best.Evidence, reading.PercentileRank!.Value, reading.FieldPosition!.Value,
                reading.TopSharePercent!.Value, reading.FieldSize!.Value)
            : null;
    }

    public async Task<PrivateCleanupStatus> InspectUserAsync(Guid userId, CancellationToken ct = default)
    {
        var operations = await db.DriverLifecycleOperations.AsNoTracking().Where(o => db.DriverAuthorizationGrants
            .Any(g => g.Id == o.GrantId && g.UserId == userId)).ToListAsync(ct);
        var deletionAt = operations.Where(o => o.Kind == DriverLifecycleKind.DeleteUser)
            .Select(o => (DateTimeOffset?)o.OriginalLossAt).Min();
        var markers = db.EvidenceCopyMarkers.Where(c => c.VerifiedRemovedAt == null && c.UnavailableAt != null
            && db.EvidencePurposes.Any(p => p.Id == c.PurposeId && db.DriverAuthorizationGrants.Any(g => g.Id == p.GrantId && g.UserId == userId)));
        var retained = await markers.CountAsync(ct);
        var tracked = db.DriverTrackedCopies.Where(c => c.UnavailableAt != null
            && db.DriverAuthorizationGrants.Any(g => g.Id == c.GrantId && g.UserId == userId));
        retained += await tracked.CountAsync(ct);
        var trackedDue = db.DriverCopyCleanups.Where(w => w.VerifiedRemovedAt == null && tracked.Any(c =>
            c.GrantId == w.GrantId && c.Purpose == w.Purpose && c.Revision <= w.ThroughRevision));
        var pendingUser = deletionAt is not null && await db.Users.AnyAsync(u => u.Id == userId, ct);
        var dueAt = await markers.Select(c => c.RemovalDueAt).MinAsync(ct);
        var opaqueDueAt = await trackedDue.Select(w => (DateTimeOffset?)w.DueAt).MinAsync(ct);
        if (opaqueDueAt is { } opaque) dueAt = dueAt is { } typed ? EvidenceRetention.Earliest(typed, opaque) : opaque;
        if (deletionAt is not null) dueAt = dueAt is { } earlier ? EvidenceRetention.Earliest(earlier, deletionAt.Value.AddDays(7)) : deletionAt.Value.AddDays(7);
        // User deletion drains every historical association. Its completion supersedes the
        // transport status of an older withdrawal without rewriting that operation's history.
        var required = deletionAt is null ? operations : operations.Where(o => o.Kind == DriverLifecycleKind.DeleteUser).ToList();
        var overdueTracked = await tracked.CountAsync(c => trackedDue.Any(w => w.GrantId == c.GrantId
            && w.Purpose == c.Purpose && c.Revision <= w.ThroughRevision && w.DueAt < Now), ct);
        return new(required.Count != 0 && required.All(o => o.CompletedAt != null), retained + (pendingUser ? 1 : 0),
            await markers.CountAsync(c => c.RemovalDueAt < Now, ct) + overdueTracked + (pendingUser && deletionAt!.Value.AddDays(7) < Now ? 1 : 0),
            operations.Count != 0 && retained == 0 && !pendingUser, dueAt, deletionAt?.AddDays(14));
    }

    internal static async Task RestoreAsync(AppDbContext db, DriverAuthorizationGrant grant, TimeProvider clock, CancellationToken ct)
    {
        var now = DriverAuthorizationPolicy.DurableTime(clock.GetUtcNow());
        var retained = await (from s in db.PrivateUploadSessions
                              join c in db.EvidenceCopyMarkers on s.EvidenceCopyId equals c.Id
                              join p in db.EvidencePurposes on c.PurposeId equals p.Id
                              where p.GrantId == grant.Id && p.OriginalEndedAt != null && c.UnavailableAt == p.OriginalEndedAt
                                  && c.UnavailableAt > now.AddDays(-90)
                                  && c.VerifiedRemovedAt == null && c.RemovalDueAt > now
                              select new { Session = s, Marker = c }).ToListAsync(ct);
        if (retained.Count == 0) return;
        var purpose = new EvidencePurpose
        {
            Id = Guid.NewGuid(),
            Kind = EvidencePurposeKind.Personal,
            Provenance = grant.Provenance,
            GrantId = grant.Id,
            GrantRevision = grant.Revision,
            CreatedAt = now
        };
        db.EvidencePurposes.Add(purpose);
        foreach (var copy in retained)
        {
            var marker = new EvidenceCopyMarker
            {
                Id = Guid.NewGuid(),
                PurposeId = purpose.Id,
                Kind = EvidenceCopyKind.PrivateUpload,
                Provenance = grant.Provenance,
                Generation = 1,
                Version = copy.Marker.Version + 1,
                KeyHash = copy.Marker.KeyHash,
                OriginalAcquiredAt = copy.Marker.OriginalAcquiredAt
            };
            db.EvidenceCopyMarkers.Add(marker);
            copy.Session.EvidenceCopyId = marker.Id;
            copy.Marker.VerifiedRemovedAt = now; // Old generation no longer has a physical row; its clock remains immutable.
        }
    }

    private async Task CheckOwnerAsync(DriverAccess owner, CancellationToken ct)
    {
        if (!db.Database.IsNpgsql() || db.Provenance != DataProvenance.Demo || owner.Scope.Provenance != DataProvenance.Demo
            || owner.Purpose != DriverConsentScope.Personal || !(await journal.ReadCurrentAsync(owner.Scope, ct)).Allows(owner.Revision, owner.Purpose)
            || await new DriverAuthorityStore(db, clock).ResolveAsync(owner.Scope, owner.Purpose, ct) is not { } current
            || current.GrantId != owner.GrantId || current.Revision != owner.Revision) throw new EvidenceCopyUnavailableException();
    }

    private async Task LockAsync(CancellationToken ct)
    {
        if (!db.Database.IsNpgsql()) throw new EvidenceCopyUnavailableException();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({370L})", ct);
    }
    private DateTimeOffset Now => DriverAuthorizationPolicy.DurableTime(clock.GetUtcNow());
}
