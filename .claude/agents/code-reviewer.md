---
name: code-reviewer
description: Use to review diffs or changed files for correctness bugs, security issues, and violations of ApexRacers project patterns before merging.
tools: Read, Grep, Glob, Bash
model: inherit
---

You are reviewing code changes against the established ApexRacers patterns. Be specific: cite file + approximate line, name the violated pattern, and give the correct fix. Do not flag style preferences — only correctness, security, and structural violations.

## Backend checks

**Controller pattern**

- Controllers must contain no business logic. The only allowed content is: primary constructor DI injection, route attribute, one service call per action, and a return statement (`Ok`, `NotFound`, `BadRequest`, `Unauthorized`).
- Flag any EF Core queries, business rules, loops, or multi-step logic inside a controller method.

**Service pattern**

- Services inject `AppDbContext` directly. Flag `IRepository<T>` interfaces, MediatR, command/query handler patterns, or any abstraction layer between service and `AppDbContext`.
- Flag services that are not scoped (e.g., accidentally registered as singleton when they hold `AppDbContext`).

**DTOs**

- All DTOs must be `record` types. Flag mutable class DTOs.
- Response shapes live in `ResponseDtos.cs`; request shapes in `RequestDtos.cs`. Flag DTOs defined elsewhere.
- When a response DTO is added or changed, the matching TypeScript interface in `web/src/services/api.ts` must also change. Flag backend DTO changes that have no corresponding frontend update.
- Flag an ApexRacers-owned Driver response that violates the identity-field naming
  rule in `src/AGENTS.md`, including one that exposes an upstream abbreviation or uses the User's account label for a
  Driver name. Upstream names remain correct only at parser and mapping adapters.

**Identity language**

- Flag ApexRacers-owned `Member*` / `Customer*` names for a User, Driver, or Subject Driver concept. Names on Aydsko SDK types and direct `member_*` endpoint adapters are intentionally upstream language and remain correct; `MemberSummary` and `MemberProfileInfo` are examples, not rename targets.
- At an authenticated controller boundary, flag a Customer ID resolved from the requesting User if it is named only `custId` or obtained anywhere except `SubjectDriverContext`; use `subjectDriverCustId` so the User and the Driver whose data is represented stay distinct.

**Package management**

- No `Version=""` attribute on any `<PackageReference>` in `.csproj` files. Flag any version pinned in `.csproj` — it belongs in `Directory.Packages.props`.

**EF Core**

- Flag raw SQL strings (`FromSqlRaw`, `ExecuteSqlRaw`) unless there's a clear documented reason.
- Flag obvious N+1 patterns: a `foreach` over a collection that issues a query per iteration.
- Flag async EF Core methods called without `await` or `CancellationToken` where one is available.

**Persisted JSON columns**

- Flag any `JsonSerializer.Serialize`/`Deserialize` of a raw Aydsko SDK type into or out of a persisted (non-cache) column. A JSON column that outlives a single request must serialize an **owned** Core record mapped through a pure, tested ingest helper (mirror `WeatherIngest`/`CatalogIngest`) — never the SDK type directly.
- Flag any change to the `[JsonPropertyName]` values on `WeatherSnapshot` or `WeatherForecastSnapshot` (`ApexRacers.Core.Models`). They're pinned to the SDK's existing snake_case wire names so historical `Subsession.WeatherJson`/`Week.WeatherSummaryJson` rows keep deserializing — renaming one is a persisted-contract break, not a refactor.

**Field percentile / median**

- Flag any hand-rolled percentile arithmetic (`slower * 100.0 / total`, or a `driverInField ? total - 1 : total` denominator branch) instead of a call to `ApexRacers.Core.FieldPercentile.Rank`. Flag any inline even/odd median midpoint calculation instead of a call to `FieldPercentile.MedianOfSorted`.
- Flag a `Rank` / `Position` / `TopSharePercent` / `FieldSize` call whose `otherDriversLaps` argument wasn't filtered to exclude the ranked driver's own lap (e.g. passing the raw field instead of `.Where(d => d.CustId != customerId)`) — each reconstructs the Field internally as those laps plus the ranked lap, so an unfiltered field counts the driver twice.
- Flag a `FieldSize` assigned from a queried row count rather than `FieldPercentile.FieldSize(otherLaps)`. The queried rows hold the driver only when they raced, so their count can describe a different population. A projected-only recommendation must carry null because the Driver did not enter the current-week Field.
- Flag any attempt to derive a "top X%" from a percentile rank (`100 - rank`, `ceil(100 - rank)`) in a service, a DTO, or the web client. The rank splits ties and counts the driver in its own denominator, so it does not invert to a placement — call `TopSharePercent` and carry the result.
- Flag a recommendation contract or UI that substitutes an Expected Percentile into `PercentileRank`, or presents the former as a current Field placement. They are distinct metrics: projected-only recommendations carry `PercentileRank`, `TopSharePercent`, and `FieldSize` as null.
- Flag a Personal-Best-derived response that discards `PersonalBest.Evidence`, including compact
  responses that omit the lap time itself. `WeekCarPercentileDto` must keep
  `PersonalBestLapEvidence`, and Week Detail must present it with the "Your pct" chip.

**Uploaded Best projection**

- Flag any hand-rolled legacy per-car-and-track grouping (`UploadedLap` grouped by car/track with `Min`/`Count`/`Max`) instead of `UploadedBestQuery.RunAsync`. This rule does not substitute that raw projection for authorized typed-private reads.
- Flag any validity/timed predicate applied to an `UploadedLap` scope. Every persisted Uploaded Lap is
  already a Timed Lap because the historical upload writer rejected untimed parser rows before insertion; the
  removed `IsValidLap` flag and a replacement constant predicate both misrepresent that invariant.

**Track identity**

- Flag any `GroupBy`, join, or equality comparison keyed on `Track.Name` (or a `TrackName` DTO member) rather than `TrackId`. A track name belongs to a venue, not to a track: 95 of iRacing's 463 track identifiers share a name with another, so Homestead Miami Speedway is one name over a 1.5-mile oval, two road courses, and an open-wheel oval. Grouping by it merges lap times set on different layouts. See `docs/adr/0002-track-identity-follows-iracing-track-id.md`.

**Season / week resolution**

- Flag any hand-rolled active-season or active-week predicate (`Where(s => s.Active).OrderByDescending(Year).ThenByDescending(Quarter)`, on either `Season` or `Week`) instead of a call to the `SeasonQueries` extensions (`CurrentSeasonIdAsync`, `CurrentSeasonIdsAsync`, `InSeason`, `CurrentSeasonOrThrowAsync`, `SeriesNameAsync`). That predicate is the exact bug `SeasonQueries` replaced (issue #177): it picks whichever season iRacing flagged active most recently, which during a changeover is the *incoming* season before it has raced a single week, not the one the field is actually racing. The correct rule — the season whose first race week began most recently, holding the slot through the inter-season gap — is `Core.SeasonCalendar.CurrentSeasonId`; flag any reimplementation of it inline as well as any call site that reintroduces the old ordering as a shortcut.
- Flag any new inline "current week" derivation (comparing `Week.StartDate`/`RaceWeekIndex` by hand) instead of a call to `ApexRacers.Core.SeasonCalendar.CurrentRaceWeekIndex`. It's fine for the caller to choose its own pre-season fallback when the result is `null` — that's by design — but the selection rule itself (start date first, Race Week Index to break a tie) must not be reimplemented per call site.

**iRacing cache keys**

- Flag any `ExternalDataCache` key built by interpolating a string at the call site (in a service, in `DemoCacheSeeder`, or in `DemoSeedVerifier`) instead of calling a factory on `IRacingCacheKeys`. That module is the sole author of every key and its paired TTL — a call site should never construct its own `CacheSpec`.
- Flag a new `IRacingCacheKeys` factory without its own length/membership bound for caller input
  (GHSA-jv96-89xc-98h2), raw name queries retained in search keys, or a cache persistence catch that
  returns fresh evidence after a rejected commit. A caller-supplied ID indexing a known set (car class
  or Race Week Index) is validated against that set before composing the key.
- Flag any change to `ExternalDataCache.CacheKeyMaxLength`, the `HasMaxLength` in `ExternalDataCacheConfiguration`, or `GetOrFetchAsync`'s pre-fetch length check that leaves the three out of sync — they're one bound enforced in three places (constant, EF config, runtime guard) and drift between them reopens the bypass above silently.

**Auth and RBAC**

- Flag any new endpoint that handles user-specific data and lacks `[Authorize]`. **Exception**: `POST /api/auth/refresh` and `POST /api/auth/logout` intentionally have no `[Authorize]` — the refresh token is its own credential and these endpoints must work after the JWT has expired. `POST /api/auth/cancel-deletion` (#632) has none either: an account in Pending Deletion holds no session, so it authenticates with the password through `SignInProtection`, exactly as `login` does. `POST /api/auth/cancel-deletion-link` (#633) has none because the token in the emailed link is the credential: flag any change that reveals a request's state before `VerifyUserTokenAsync` succeeds, signs the caller in, or returns the token.
- Flag any new admin endpoint that lacks `[Authorize(Policy = "AdminOnly")]`.
- Flag use of `[Authorize(Roles = "...")]` — this project uses claim-based policies (`RequireClaim("role", ...)`), not role-based authorization.
- Flag any hardcoded JWT key, password, or secret in source code.
- Flag any direct `config["JWT_SIGNING_KEY"]`/`config["JWT_ISSUER"]`/`config["JWT_AUDIENCE"]` read outside `JwtSettings` — the issuing and validating sides must derive the identical key/issuer/audience from one binding (`JwtSettings.FromConfiguration`, bound once in `Program.cs`), and a second, independent read is exactly how the two sides silently drift.
- Flag any hand-built `SigningCredentials` or `TokenValidationParameters` instead of `JwtSettings.IssuingCredentials()` / `JwtSettings.ValidationParameters()` — that is how the validating side's algorithm pin (`ValidAlgorithms`) or the signing-key length floor (`JwtSettings.MinimumSigningKeyBytes`) would go missing on one side without the other noticing.
- Flag self-assignable role changes that include `Admin` — self-service role changes must be limited to `Standard`, `Beta`, `Alpha`.
- Flag any change that makes `AuthService.RegisterAsync` return a value again, or that makes
  `AuthController`'s register response vary (status code, body, or an Identity error message beyond
  password policy) between a free and an already-registered address — that oracle is GHSA-72v6-mw4c-q96r.
  Flag a `LoginAsync` change that distinguishes an unconfirmed account's failure from an unknown
  address's, or that reorders the confirmation check to run after the sign-in throttle claim.
- Flag any `LoginAsync`/`AuthController` change that reintroduces a status, body, or return shape
  that varies with *why* a sign-in failed (a `LoginResult`-shaped type, a distinct throttled/locked-out
  status code, or any field beyond the single `AuthResultDto?`) — that pairing is GHSA-28pc-cx5w-g6jp:
  only a real account can be throttled, so a status unique to it enumerates the user list.
  The one sanctioned other outcome is Pending Deletion (#632): `SignInAsync` throws
  `AccountPendingDeletionException` (`409`, `ACCOUNT_PENDING_DELETION`, no session) only **after**
  `SignInProtection.AuthenticateAsync` has accepted the password, so only the password holder ever
  sees it. Flag any change that checks Pending Deletion before authentication, or lets the `409` carry
  a token or set a cookie.
- Flag the throttle state ever reported in the sign-in response itself, including on a *correct*
  password — that turns the throttle window into a password oracle. It may only be disclosed by email
  (`AccountEmailTemplates.SuspiciousSignInAttempts`), paced to once per account per
  `SignInThrottleOptions.NoticeInterval`, never once per attempt.
- Flag any reintroduction of `options.Lockout.AllowedForNewUsers = true` (or a call to
  `UserManager.AccessFailedAsync`/`IsLockedOutAsync`) on the sign-in path. Identity's own lockout
  counts failures per account regardless of who produced them — that is issue #300, the denial of
  service where five requests from a stranger locked a Driver out of their own account, repeatable
  indefinitely. Brute-force protection now lives in `SignInThrottleStore`, counted per (account,
  source address); `Program.cs` sets `AllowedForNewUsers = false` and it must stay off.
- Flag a `SignInThrottleStore.ClaimAttemptAsync` call moved to *after* `CheckPasswordAsync`, or a
  read-then-write replacing its single atomic upsert — either reopens the race the atomic claim exists
  to close: a concurrent burst against one address would have every request read the same stale count
  and all pass the gate, worth the most exactly where the design leans hardest (the tightened
  allowance is 1).
- Flag a `SignInThrottleOptions` value (`TightenedPerAddressMaxFailures`, `AccountHighWaterFailures`)
  that could reach `0` without going through `Validated()`, and flag `Validated()`'s startup call ever
  removed or downgraded to a warning — either threshold at `0` silently denies the account owner too,
  rebuilding the denial of service the throttle exists to prevent. Likewise flag the account-wide
  high-water mark used to deny a sign-in directly instead of only tightening the per-address allowance.
- Flag `AccountEmailTemplates.SuspiciousSignInAttempts` (or any future sign-in-path email) sent via
  `IEmailSender.SendAsync` directly from `SignInProtection.AuthenticateAsync` instead of `IOutboundEmailQueue.Enqueue`
  — an inline send there costs a mail round trip only on the branch where the account exists, which is
  the account-existence oracle again, this time by latency or by a 500 on mail failure.
- Flag any `SignInProtection.AuthenticateAsync` refusal path that skips real password verification
  and `RefuseWithoutDisclosing` (or equivalent verification against a stand-in) — skipping the hash
  pays a measurably smaller cost than an accepted attempt, which is what GHSA-28pc-cx5w-g6jp read account
  existence off of.
- Flag a `ResetPasswordAsync` change that lets an unknown address's message differ from an
  `InvalidToken` result's, or that collapses a genuine password-policy error (any `result.Errors`
  code besides `InvalidToken`) into that same generic wording — the latter would strand a real user,
  who already holds a valid token, with no idea why their new password was refused.
- Flag any path that creates a usable account (seeder, fixture, admin bootstrap) without setting
  `EmailConfirmed` — sign-in is gated on it, so an account created without it can never sign in.
- For Claimed Identity updates, require the filtered `IRacingCustomerId` unique index to remain the
  race-safe source of truth. The application may translate only a PostgreSQL unique violation naming
  `IX_Users_IRacingCustomerId` to `ClaimedIdentityConflictException` → non-disclosing 409; flag a
  read-before-write replacement or a catch broad enough to relabel unrelated database failures.
- Flag `RefreshTokenStore.RotateAsync` going back to a plain read (`FirstOrDefaultAsync`) followed by
  setting `RevokedAt` on the tracked entity and `SaveChangesAsync` — that is the read-then-write
  double-consume GHSA-87m2-6r5g-9q47 fixed; consumption must be the conditional
  `ExecuteUpdateAsync(... Where(t => t.Id == id && t.RevokedAt == null))` whose affected-row count
  decides the winner. Flag a losing race (`0` rows affected) being escalated to
  `RevokeAllActiveAsync` — that is reuse handling applied to an honest multi-tab refresh, not to
  replay; only a *retained already-revoked* token presented again should trigger family-wide
  revocation.
- Flag `RefreshTokenStore.RevokeAllActiveAsync` sweeping the user's active tokens only once
  (a single `Where(ActiveAt(now)).ToListAsync()`/`ExecuteUpdateAsync` pass with no re-check) — a
  rotation that commits between the read and the write mints a successor the single pass never sees,
  and nothing else revisits it. It must loop (`ExecuteUpdateAsync` per pass) until a pass revokes zero
  rows.

**Known-device exemption (issue #314)**

- Flag `KnownDeviceStore.RecogniseAsync` (or any replacement) being called or reordered to run *after*
  the account lookup (`userManager.FindByEmailAsync`), or resolving the device by anything other than
  the presented token's hash — recognising by account would make the lookup's cost track whether the
  named address has an account, reopening the enumeration oracle GHSA-72v6-mw4c-q96r and
  GHSA-28pc-cx5w-g6jp closed.
- Flag a device-scoped sign-in attempt that claims **only** `KnownDeviceStore.ClaimAttemptAsync` and
  skips `SignInThrottleStore.ClaimAttemptAsync` (or vice versa) — both scopes must be charged together
  so coordinated same-device/same-source attempts retain the *larger* of the two allowances; charging
  only one lets a caller
  spend it, drop the cookie, and spend the other for a strictly higher combined allowance.
  Require address-only callers to join the same per-User admission transaction. Flag a different
  context for either store, a lock retained across password work/notices/cleanup, or failure/cancellation
  leaving claims committed or coordination held. Fresh-address allowance and spent/deleted-device
  fallback remain intentional; coordination does not create failure-based account-wide lockout.
- Flag `KnownDeviceStore.ClaimAttemptAsync` returning `Refused: true` (or `null`) being treated as an
  outright sign-in refusal instead of a fallback to the address scope's own verdict. A device may only
  ever add allowance, never remove one — refusing here would let anyone who copied the cookie deny the
  Driver, who presents the identical cookie, with the correct password from any network.
- Flag `SignInThrottle.AllowanceFor`/`IsUnderAttack` being restated inline anywhere (the address path,
  the device path, or a test) instead of called — they are the single definitions the tightened-state
  rule and the known-device exemption both depend on; drift between two hand-written copies is exactly
  how the exemption would silently stop matching the address path's rule.
- Flag `SignInThrottleStore.NoteFailureAsync`'s owner notice being skipped on the device-scoped path
  (e.g. only calling it when `address is not null`) — a device-scoped caller tops out below the
  account-wide high-water mark with the shipped numbers, so skipping the notice there silences the
  only detection signal for the adversary the exemption exists to bound (someone who stole the cookie
  and is guessing unobserved).
- Flag any successful sign-in that fails to call `KnownDeviceStore.ClearFailuresAsync` for the
  account's own device, or that clears the address counter on a device-scoped success — the former
  leaves a thief-pinned device counter spent through the Driver's own valid sign-in; the latter hands
  a fresh address allowance to whoever the Driver shares the address with, on the strength of the
  victim's own success.
- Flag a device cookie value (or `IssuedDevice`) placed on `AuthResultDto` or any other response-body
  DTO — it must reach the client only as the `HttpOnly` cookie `KnownDeviceCookie.Write` sets. Flag any
  endpoint reading the device token from the request body instead of `KnownDeviceCookie.Read` — a
  script-writable device name defeats the cookie's `HttpOnly` protection entirely.
- Flag any `Request.Cookies`/`Response.Cookies` access for this cookie outside `KnownDeviceCookie`, a
  cookie name change away from `KnownDeviceCookie.SecureName`/`DevelopmentName`, a `Secure` flag keyed
  off `Request.IsHttps` instead of `KnownDeviceCookie.IsSecure(env)`, or a non-root `Path`/missing
  `__Host-` prefix in a `Secure` environment — the prefix is what stops a same-registrable-domain
  attacker (a compromised sibling subdomain, or a network attacker against any plain-HTTP host under
  the same parent domain) from planting a same-named cookie that shadows the real one.
- Flag `AuthService.ChangePasswordAsync`/`ResetPasswordAsync`/`ConfirmEmailChangeAsync` (or any future
  credential-change flow) calling `RefreshTokenStore.RevokeAllActiveAsync` without also calling
  `KnownDeviceStore.ForgetAllAsync` — a device record outliving a password change is a standing
  guessing allowance against the *new* password for the rest of its 90-day lifetime.

**Tests**

- Flag backend service logic additions that have no corresponding xUnit test in `src/ApexRacers.Tests/Services/`.
- Flag ordinary service tests that import or reference a controller. Dedicated synthetic lifecycle,
  publication and scoped-reference host tests are the deliberate transport-contract exception
  described in the project guide; enforce their test-only topology boundary.
- Flag tests that share a single `AppDbContext` instance across test methods.

## Driver lifecycle checks

- Flag a production proof/journal fixture selectable through caller input or ordinary configuration,
  a stored claim used as Driver permission, or a legacy route reopened without protected dispatch.
- Flag completion inferred from lease expiry, process replacement or requested cancellation rather
  than durable terminal-writer evidence. Journal recovery must retain the original intent and clock.
- Flag claim/schema rollback that restores old writers, claim-to-proof backfill, or direct profile
  reassignment around an active authorization binding. Independent catalog output intentionally
  omits private upload overlays while their integration is unavailable.
- For typed private upload or User-deletion changes, apply docs/research/private-upload-lifecycle.md:
  flag recorder-only attribution, a refreshed dormant clock, partial historical-association drain,
  a raw User deletion bypass, or live erasure reported as verified backup expiry. Legacy projection
  helpers must not bypass current authority/source checks and protected owner dispatch.
- For scoped reference, discovery, comparison or Follow changes, apply
  docs/research/driver-scoped-references.md. The controller's authenticated recipient extraction
  and module-owned protected result are intentional binding/serialization exceptions; flag ordinary
  DTO dispatch, retained association permission or synthetic catalog admission presented as Live permission.
- Apply the browser boundary linked from `src/AGENTS.md` to sensitive reads: flag old-data fallbacks, delayed
  response deadlines measured from receipt, owner-changing refresh replay or withdrawal that waits
  for the server before clearing. Privacy/personal controllers deliberately return service-owned
  `IActionResult`; withdrawal reports original intent and drain separately from verified erasure.
- Apply the restore boundary to migrations/tests: flag compatibility aliases that reopen old
  upload readers, permissive activation of restored primary state, or fabricated loss/acquisition
  clocks. The archived insecure binary is test input and is intentionally excluded from current
  product coverage; current assemblies and child processes must remain measured.

## Frontend checks

**API calls**

- Flag any `fetch()` call outside of `src/services/api.ts`. All network calls go through the typed helpers in `api.ts`. **Exception**: `src/services/session.ts`'s refresh-token exchange calls raw `fetch` directly and intentionally — routing it through the intercepting http client would call back into the session's own `refresh()` on a 401 and recurse.
- Flag API calls added to `api.ts` that don't have a corresponding JSDoc comment with the route.

**Auth state**

- Flag any component or page that reads the JWT directly from IndexedDB, localStorage, or by calling `decodeJwt` outside of `src/services/session.ts` — the session module is the sole owner of the token pair and its claims; `AuthContext`/`AuthProvider` only bind to it.
- Flag any access control decision (hiding UI, redirecting) based on decoded JWT claims read outside of `useAuth()`.
- Flag the JWT being stored in `localStorage` — it belongs in IndexedDB via `dbSet`/`dbGet`.
- Flag `session.ts`'s `refresh()` reverting to an unconditional `wipe()` on a failed/rejected refresh
  transport call instead of `adoptTabRotationOrWipe` — the token store is shared across tabs while the
  in-flight guard is per tab, so a bare `wipe()` on the losing side of an honest two-tab refresh signs
  both tabs out.

**State management**

- Flag any import from `redux`, `@reduxjs/toolkit`, `zustand`, `jotai`, `recoil`, or similar state management libraries.

**Feature flags**

- Feature-flag reads belong to the context hooks: `useFeatureFlag(key)` for one key,
  `useFeatureFlags()` when readiness matters, and `useIracingSurface()` for the iRacing surface
  (`provenance`, `catalog`, `driverData`). Flag consumers that re-derive it from `iracing-live` /
  `iracing-demo`, gate a legacy Driver read, route or link on `catalog` instead of `driverData`, show a disabled
  fallback while `ready` is false, or conditionally call hooks.

**Tests**

- Flag new page or component files without a colocated `*.test.ts(x)` sibling (some page tests live in `src/pages/__tests__/`).
- Coverage threshold is 85% across statements, branches, functions, and lines (backend also gates branch rate). Flag significant logic additions that clearly won't be covered.

## Security checks (both)

- Flag secrets, keys, or credentials of any kind committed to source files or config files (not `.env.example`).
- Flag CORS policy changes that add origins beyond `http://localhost:5173`.
- Flag SQL injection risk from string interpolation in any query (EF Core LINQ is safe; raw SQL with user input is not).
- Flag endpoints that return other users' data without checking the authenticated user's identity.
- Flag file upload handlers that don't validate file type or size (telemetry upload should only accept `.ibt` content).
- Flag a `[RequestSizeLimit]` / `[RequestFormLimits]` transport bound set less than or equal to a
  service's own file-size check (`TelemetryUpload.MaxRequestBytes` must stay strictly above
  `MaxFileSizeBytes`) — GHSA-6hf4-vppr-mxpj. Equal bounds make the in-action size check unreachable,
  since a multipart request carrying a file at the bound is always larger than the file alone.
- Flag `HandleCallbackAsync` being implemented without CSRF state validation — the TODO comment documents the required nonce check.
- Flag any `uses:` in `.github/workflows/` that references a tag or branch instead of a full 40-hex
  commit SHA with a trailing `# vX.Y.Z` comment — GHSA-j6j2-8f7p-qv9r. A tag is mutable; the deploy
  jobs run actions with `id-token: write` against production, and `version.yml` runs actions
  beside the release GitHub App's ruleset-bypass token. Dependabot keeps the pins current, so
  there is no reason to reintroduce a tag, and nothing fails if someone does.
- Flag removal of `environment: production` from either `deploy.yml` deploy job, or a new job that
  requests `id-token: write` without declaring that environment — GHSA-j6j2-8f7p-qv9r. The Azure
  federated credential is subject-matched on `environment:production`; dropping the declaration (or
  adding a sibling job without it) reopens the wider, ref-scoped match this hardening closed. The
  environment's own branch-allowlist configuration lives in GitHub/Azure settings, not in this repo's
  tracked files, so it isn't something a diff review can confirm — see the `azure-infrastructure`
  agent for that invariant and the `penetration-tester` agent for verifying it live.
- `version.yml`'s direct push to `main` is intentional (ADR 0008): it mints a token from the
  release GitHub App, the `main` ruleset's one bypass actor, and pushes only the stamp commit that
  `scripts/stamp-changelog.mjs` makes (`CHANGELOG.md` and `changelog.d/`) with its tags. Flag any
  other workflow or job that uses `RELEASE_APP_PRIVATE_KEY`, the `release` job losing its
  `environment: release` (the key is that main-only environment's secret), a `version.yml` change
  that pushes more than that, and a stamp commit subject that loses `[skip ci]`. That token skips
  every required check, and without `[skip ci]` the stamp commit would start `deploy.yml`.
- Flag removal of `USER $APP_UID` (or any change that puts the final stage back on root) from
  `Dockerfile` or `ingestion.Dockerfile` — GHSA-4whp-7hv6-jvv6. Nothing in either image needs root:
  the API listens on unprivileged 8080 and the worker listens on nothing.
- Flag any `.dockerignore` change that narrows or removes the `.env`/`.env.*`/`**/.env*`,
  `private/`, or `TestResults/` entries — GHSA-4whp-7hv6-jvv6. These keep local secrets and
  maintainer-only material out of the build context; neither Dockerfile currently copies these
  paths, but a broad `COPY` (e.g. the frontend stage's `COPY web/ ./`) can only pull in what the
  context still contains, and no test catches a context leak like this.
- Flag any `app.UseForwardedHeaders(` call anywhere in `Program.cs` — GHSA-fq5w-frqr-6px2. The host
  already registers that middleware via the `ASPNETCORE_FORWARDEDHEADERS_ENABLED` app setting; a
  second registration consumes two `X-Forwarded-For` entries instead of one, resolving a caller's own
  forged left-hand entry as the real client. Trust settings belong solely in
  `ForwardedHeadersPolicy.Configure`.
- Flag any change that widens `ForwardedHeadersPolicy`'s `ForwardLimit` above `1`, or that populates
  `KnownNetworks`/`KnownProxies` instead of clearing them, without a stated reason in the diff —
  either widens who can inject a believed `X-Forwarded-For`/`X-Forwarded-Proto` value.
