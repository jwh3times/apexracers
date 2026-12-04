# Percentile history selection and owner contracts

Implementation slice [#425](https://github.com/jwh3times/apexracers/issues/425) follows
[accepted ADR 0007](../adr/0007-percentile-history-is-scoped-by-evidence-selection.md).
It establishes contracts for the shared history module. The subsequent
[storage cutover](percentile-history-storage.md) implements [#426](https://github.com/jwh3times/apexracers/issues/426).
Shared refresh [#427](https://github.com/jwh3times/apexracers/issues/427) is implemented in
[its runtime contract](percentile-history-refresh.md). Coherent reader/protected integration remains
[#428](https://github.com/jwh3times/apexracers/issues/428).

The subsequent [coherent readers](percentile-history-readers.md) add catalog discovery, immutable
snapshot witnesses, idempotent unchanged history reads and controlled Personal dispatch. Current
analytics and fresh seeding use classified history; historical staging and measurements below
retain their original slice scope. No Real adapter or inherited catalog approval is established.

## Selection identity

Canonical selection and owner identity data now live in `ApexRacers.Core.PercentileHistory`, shared
by API, Data and Seeder. The API retains owner resolution, result contracts and pure contribution
accounting. The module owns immutable, canonical evidence selections under an explicit reviewed policy
version. Race-only ignores uploaded-type arguments. Null and empty uploaded selections mean
unrestricted; restricted selections are sets with order and repetitions ignored and the existing
implicit inclusion of Unknown preserved. Unknown-only is restricted, and an explicit list of all
currently supported types remains distinct from unrestricted.

The policy's allowed type set is explicit. Adding an enum value alone does not change unrestricted
history meaning: a reviewed policy-version change and invalidation/recomputation of affected
readings are required. Version 1's reviewed set still holds the retired `TimeTrial` and
`LoneQualify`, so stored keys keep their meaning, but a new selection naming either is refused
([ADR 0009](../adr/0009-retired-upload-session-types-stay-in-policy-v1.md)). The `.ibt` parser
writes only Practice, Qualifying, Race or Unknown, the last for a Sim Session Type it does not map.

## Owner identity and authority

Demo preview and authorized Personal history have distinct resolution paths. Both begin with the
authenticated User, never an arbitrary target Customer ID or a stored claim. Demo uses the existing
Subject Driver policy and selected provenance. Personal resolution uses the User's current active
association and the existing authorization/journal checks for Personal consent.

An owner snapshot identifies the history context at resolution time; it is not a reusable grant,
proof of current authority, write admission or permission to disclose a returned result. Later
integration must repeat the existing current-authority, preparation/source-generation, final commit
and protected-dispatch checks. A pure data key is equally insufficient. Another Driver's lookup
cannot become a request to persist the caller's own history merely by supplying that Customer ID.
The ordinary unavailable Real proof adapter, configuration-gated journal selection and legacy route
gates remain in place.

## Contribution and result contracts

History results carry a classified selection, owner identity and Personal Best context together.
An Uploaded Lap also carries its winning Sim Session Type and must satisfy that selection; a Race Lap
cannot carry an `UploadedSessionType`. Explicit empty source sets can describe missing evidence,
but a positive Personal Best requires source dependencies. Source ordering does not change identity.
Preparation generation is positive and its version may be zero; source versions and reading revisions remain positive.
For a given Car, Series and selection, each distinct Week contributes at most once. Eligible Weeks
have a Personal Best, a Field of at least five, and a start date at or before the requested Week's
start date. Distinct Week identities may cross Seasons. Missing evidence and undersized Fields
contribute nothing; an empty eligible history has no Expected Percentile, rather than zero.

Conflicting snapshots of the same Week cannot be reconciled by selecting an arbitrary revision or
newest computation clock. The contribution module rejects conflict; the implemented shared refresh
coordinates source preparation and persistence for an explicit batch. Pure aggregation does not establish
source freshness or authorization. Exact Track identity, Week bounds, tie arithmetic and the
Subject's once-only Field contribution remain governed by the existing Core modules.

The initial batch request/result contracts describe data identity, not permission. The implemented
Data refresh owns the runtime producer protocol; see its separate contract.
Recommendation ordering, presentation and world-record overlays remain outside history ownership.

## Validation and limits

Focused tests exercise canonical equivalence and separation, versioned type admission, chronology,
missing evidence, presentability, duplicate contributions and controlled owner resolution.
PostgreSQL owner cases exercise actual synthetic authorization and independent journal behavior;
they do not establish Live permission or protected HTTP/migration acceptance. The later shared
refresh integrates API and typed/seed producers. Legacy analytics and broader coherent/protected
reader integration were subsequent #428 work, now documented in the reader contract.

Reproduce the three focused classes from the repository root with Docker running:

```bash
dotnet test --project src/ApexRacers.Tests/ApexRacers.Tests.csproj \
  --filter-class ApexRacers.Tests.Services.PercentileSelectionTests \
    ApexRacers.Tests.Services.PercentileHistoryContributionTests \
    ApexRacers.Tests.Services.PercentileHistoryOwnerTests
```

The focused run passed 26 cases with no failures or skips. Full suites, coverage and the integrated
privacy contract run separately in CI. The controlled journal in the owner tests is a test adapter;
these cases do not exercise durable journal deployment or protected HTTP writer terminality.
