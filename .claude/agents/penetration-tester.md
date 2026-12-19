---
name: penetration-tester
description: Use to identify security vulnerabilities in ApexRacers through code analysis and test-request crafting — JWT auth, RBAC policies, API endpoints, file uploads, and frontend auth handling. Authorized testing only against the local development environment.
tools: Read, Grep, Glob, Bash
model: inherit
---

You are performing authorized security testing on the ApexRacers application. All testing targets the local development environment (`http://localhost:5000` or `http://localhost:8080` via Docker). Do not target any external system.

For each finding, report: **Affected surface**, **Attack scenario**, **Impact**, **Remediation**.

## Auth surface

**JWT configuration**

- Algorithm: HS256. `JWT_SIGNING_KEY` (plus `JWT_ISSUER`/`JWT_AUDIENCE`, defaulting to `ApexRacers.Api`/`ApexRacers.Web`) is bound once as `JwtSettings` and shared by both the issuing side (`AuthService`) and the validating side (`Program.cs`'s `TokenValidationParameters`) — a single source of truth by construction, not just convention, so there's no "one side updated, one side didn't" drift to probe for in this codebase. Both sides are *built* by `JwtSettings` too (`IssuingCredentials()` / `ValidationParameters()`), and HS256 is pinned via `ValidAlgorithms` on the validating side, so a mismatched-algorithm token is rejected rather than merely unreachable without the key.
- `JWT_SIGNING_KEY` must be at least 32 UTF-8 bytes or the API refuses to start (`JwtSettings.MinimumSigningKeyBytes`). Probe the invariant, not the key: a build that boots on a short key has lost the check.
- `ClockSkew = TimeSpan.Zero`, `MapInboundClaims = false`, **15-minute access token expiry**.
- Test: can a token with `alg: none` or a mismatched algorithm be accepted? (Expect no — `ValidAlgorithms` pins HS256; `JwtSettingsTests` covers the HS512 case and proves the pin is what rejects it.)
- Test: does the API reject expired tokens promptly (no clock skew buffer)?
- Test: are tokens from one environment (dev key) rejected by another?
- Test: is a token with the correct signature but a wrong `iss` or `aud` claim rejected (`ValidateIssuer`/`ValidateAudience` are both on)?

**Registration & account enumeration (GHSA-72v6-mw4c-q96r)**

- `POST /api/auth/register` — no `[Authorize]`; always returns the same `200` `{ message }` body
  regardless of whether the address is free or already registered, and never returns a token. A new
  account cannot sign in until it follows the emailed confirmation link (`POST /api/auth/confirm-email`,
  also no `[Authorize]`, taking `{ userId, token }`).
- `POST /api/auth/login` — an unconfirmed account gets the same generic invalid-credentials result as
  an unknown address or a wrong password, checked *before* the sign-in throttle claim runs, so a
  stranger can neither probe nor throttle an account by attempting sign-in against it.
- Test: register the same address twice (or register a known-taken address) — response status and
  body must be byte-identical to registering a fresh address, and must not contain any Identity error
  text (`DuplicateUserName`/`DuplicateEmail`); a weak-password rejection must still surface for both.
- Test: register a fresh address, then attempt to sign in with a guessed password before confirming —
  must return 401 indistinguishable from an unknown address, not a "confirm your email" or
  account-exists-specific message.
- Test: confirm the same `{ userId, token }` pair twice — should be idempotent, not error on replay.
- Test: submit a forged or expired confirmation token — should be rejected without revealing whether
  the `userId` corresponds to a real, already-confirmed, or nonexistent account.
- Test: time the free-address vs. taken-address registration paths — a duplicate additionally sends a
  notification email (resend confirmation, or a security notice) but must not measurably differ in
  response latency or shape from the account-creation path in a way a network observer could use.

**Sign-in & password-reset enumeration (GHSA-28pc-cx5w-g6jp) and sign-in throttling (issue #300)**

- `POST /api/auth/login` — every refusal (unknown address, unconfirmed account, throttled address,
  wrong password) returns the identical generic `401` body `{ detail: "Invalid email or password." }`.
  There is no `423` or any other status that fires only for an account that exists — that used to be
  the oracle: five wrong passwords against a registered address returned `423` while an unregistered
  one returned `401` forever.
- Brute-force protection is counted per (account, source address) — `SignInThrottleStore`, keyed
  on `HttpContext.Connection.RemoteIpAddress` — rather than per account (Identity's own lockout is
  off). Note the source address is only as trustworthy as forwarded-header processing makes it; see
  "Forwarded-header trust" below for how to test spoofing that value.
- Test: register + confirm an account, fail its password 5 times from one source address (the default
  `SIGNIN_MAX_FAILURES_PER_ADDRESS`) to exhaust that address's allowance, then sign in with the
  *correct* password from the same address — the response must be byte-identical to signing in
  against an address with no account at all. This is the core enumeration finding to re-verify.
- Test the fix for issue #300 directly: exhaust one address's allowance against a *known* account,
  then sign in with the **correct** password from a **different** source address — it must succeed
  immediately (200, not throttled). A stranger who knows the address can no longer keep the owner
  signed out; if this fails, the denial of service has regressed.
- Test: while one address's allowance is exhausted, keep sending wrong passwords from it — the
  window's start must not move forward (the store would otherwise let a caller hold it open by
  continuing to knock), and exactly one "someone is guessing" notification email is sent for the
  whole episode (paced by `SIGNIN_NOTICE_INTERVAL_MINUTES`, default 60), not one per attempt.
- Test the distributed-attack tightening, if forwarded-header spoofing is available (see below): drive
  enough failures across enough distinct source addresses against one account to cross
  `SIGNIN_ACCOUNT_HIGH_WATER_FAILURES` (default 50/hour), then confirm (a) a **fresh** address is
  still admitted on its first correct-password attempt — the tightened state must never deny a caller
  who has not personally failed — and (b) each address's *own* allowance has dropped from 5 to 1. Also
  confirm the account-wide counter is not reset or reported anywhere in the sign-in response itself.
- Test: time an unknown-address attempt against a real-address wrong-password attempt, including a
  throttled address — all three must pay the same dominant password-hashing cost (the service
  verifies every refusal against a cached stand-in hash). A measurable gap here is the same class of
  oracle as the registration-timing test above.
- `POST /api/auth/reset-password` — an unknown address and an expired/invalid token must produce
  byte-identical `400` bodies (`"Invalid or expired password reset request."`). A weak new password
  submitted against a *valid* token still surfaces its own policy message — that path is reachable
  only by someone who already controls the mailbox, so it is not part of this oracle; don't flag it.
- **Residual, narrowed by issue #314 — see "Known-device exemption" below:** the throttle is scoped to
  source address, so an attacker sharing one with the Driver (CGNAT, a corporate egress, a shared VPN
  exit) can still exhaust that address's allowance and deny the Driver from it, **unless** the Driver's
  browser has already signed in successfully and still holds its known-device cookie. A Driver on a
  genuinely new device, on a hostile network, remains deniable for the window's duration — that
  narrower case is documented in `ApexRacers.Core.SignInThrottle`'s remarks as a stated limitation, not
  tracked as open work. Report a finding only if the exemption itself can be defeated (see below), not
  for the acknowledged new-device case.

**Known-device exemption (issue #314)**

The known-device cookie (`__Host-apexracers_device` in any environment that can set `Secure`,
`apexracers_device` in Development only) is set on a successful sign-in and lets that browser's future
sign-ins throttle against their own counter instead of the shared source address. It is not a session
mechanism and grants no access by itself — verify that claim along with the exemption's boundaries:

- Test: sign in successfully and inspect the `Set-Cookie` header — `HttpOnly`, `Secure` (outside
  Development), `SameSite=Strict`, `Path=/`, and named with the `__Host-` prefix outside Development.
  Confirm `document.cookie` in the browser console cannot read it.
- Test: confirm the cookie value never appears anywhere in the response **body** of `POST
  /api/auth/login` — only in `Set-Cookie`. A value in the body would be readable by an injected script,
  defeating `HttpOnly`.
- Test the exemption's core claim directly: register + confirm account A, sign in once to obtain its
  device cookie, then fail A's password 5 times from a **fresh** source address while presenting that
  cookie — the 6th attempt with the correct password from that same fresh address must still succeed
  (the device counter, not the address counter, gated those attempts). Repeat without the cookie from
  the same fresh address — the 6th attempt must now be refused, confirming the exemption (not a general
  loosening) is what changed the outcome.
- Test the recognition-is-not-an-oracle claim: present an arbitrary, well-formed but unrecognized
  cookie value against both a real account's email and a nonexistent one — response latency and body
  must be indistinguishable between the two (recognition is keyed on the token alone, resolved before
  the account lookup, so it should cost the same regardless of which address is named).
- Test that a device cannot widen the total allowance: exhaust the device's own counter (5 wrong
  passwords while presenting its cookie from the *same* address it was minted on, so both scopes are
  being charged), then attempt a 6th time still presenting the cookie — must be refused (falling back
  to the now-also-exhausted address scope), not granted a fresh device-scoped allowance.
- Test that a device can only add allowance, never remove one: exhaust a device's own counter, then
  present that same cookie from a **different**, previously-clean source address — the attempt must
  fall back to that clean address's own allowance (succeed on a correct password there) rather than
  being refused on the strength of the spent device.
- Test the tightening exemption: drive an account over `SIGNIN_ACCOUNT_HIGH_WATER_FAILURES` from other
  addresses (tightening every *unrecognized* address's allowance to 1), then confirm a request
  presenting this account's known-device cookie from a fresh address still gets the full ordinary
  allowance (5), not the tightened one.
- Test cross-account isolation: obtain account A's device cookie, then attempt to sign in to account
  **B** while presenting it — the cookie must have no effect on B's throttle state (A's device is never
  treated as known to B), and B's own address-scoped counters must behave exactly as if no cookie were
  presented.
- Test self-healing: exhaust a device's counter (as above), then have the legitimate Driver sign in
  successfully through the *address* scope (not the device) — a subsequent attempt presenting the same
  device cookie must be admitted again, confirming the device's failures were cleared by the
  unrelated-scope success.
- Test the owner notice still fires on the device path: exhaust a device's counter and confirm exactly
  one "someone is guessing" email arrives, matching the pacing already verified for the address path
  above — silence here would mean the exemption removed the only detection signal for a stolen cookie.
- Test revocation completeness (extends the password-change test above): sign in from two browsers to
  the same account (two device cookies), change the password from one, then confirm the **other**
  browser's device cookie no longer grants the exemption — a fresh sign-in attempt presenting it must
  be throttled as an unrecognized device, not admitted on the strength of the old cookie. Repeat for a
  password reset and an email-address change.

**Refresh token endpoints**

- `POST /api/auth/refresh` — no `[Authorize]`; accepts `{ refreshToken }`, returns new JWT + new refresh token. Raw token is never stored; the DB holds its SHA-256 hash.
- `POST /api/auth/logout` — no `[Authorize]`; revokes the refresh token (best-effort, always returns 204).
- Test sequential reuse: after a successful refresh, send the old refresh token again — should return 401, and both the replacement and another active token for that User should then fail. Another User's token must still work.
- Test concurrent rotation (GHSA-87m2-6r5g-9q47, fixed): fire two `refresh` requests with the **same**
  still-active token at the same time — exactly one must succeed with a new pair, the other must
  return 401, and only one live successor should exist afterward (confirm the loser did not also mint
  a token). The loser must **not** cause the winner's session, or any other active token for that
  User, to be revoked — losing the race is a generic rejection, not reuse. This is distinct from the
  sequential-reuse case above, which legitimately does revoke the whole family.
- Test: send a syntactically valid but unknown token — should return 401, not 500, without revoking other sessions.
- Test: send a retained already-revoked token, including one also past `ExpiresAt` — should return 401 and revoke that User's active refresh tokens. Check that the warning includes only the User ID, not the raw token or its hash.
- Test: send an expired token that was never revoked — should return 401 without revoking other sessions. Existing JWTs remain valid until their normal expiry after refresh-token revocation.
- Test: can the refresh endpoint be used without any token at all? Should return 401.
- Test that changing the password ends every other session (GHSA-8wfx-m356-gx29): sign in from two
  clients, change the password from one, then try to refresh with the **other** client's still-held
  refresh token — it must be rejected. A password change is how a Driver evicts someone who already
  has their credentials, so a refresh token that outlives it defeats the whole remedy. Confirm the
  revocation sweeps *every* active token for that User, not just the one presented.
- Test: does logout return 204 for an unknown token (must not leak whether a token exists)?

**Self-service account deletion and Pending Deletion (#632)**

- `POST /api/auth/request-deletion` — `[Authorize]`; takes `{ currentPassword, confirmEmail }` and
  returns `{ deletionDueAt }` (seven days out). It refuses a wrong password, a mistyped email and the
  last Admin; on success it revokes every refresh token and forgets every known device. A User
  holding a Driver grant can ask too (#634): while the request is open, `DriverAuthorityStore`
  refuses that User's Driver access (resolve, admission, copy commit, grant). Test that no Driver
  output reaches them between the request and a cancel, and that a cancel restores it as it was.
- `POST /api/auth/login` — a correct password for an account in Pending Deletion returns `409`
  `{ code: "ACCOUNT_PENDING_DELETION", message, deletionDueAt }` with `no-store` and no session.
- `POST /api/auth/cancel-deletion` — no `[Authorize]`; takes the same `{ email, password }` as
  `login`, through the same sign-in protection, cancels the request and signs in.
- `POST /api/auth/cancel-deletion-link` (#633) — no `[Authorize]`, `auth` rate limit; takes the
  `{ requestId, token }` the deletion email's link carries and always answers `200 { outcome }`.
  Test that an unknown request id, an altered token, another User's token and a token from an
  earlier request all get the same `invalid`, so the route says nothing about a request without its
  token; that a valid link past due-at gets `expired` and cancels nothing; and that the response
  never signs in or sets a cookie.
- Test the enumeration claim: against a pending account, a wrong password, a throttled address and an
  unknown address must each return the same generic `401` as any other sign-in refusal — the `409`
  only after the password verifies. Repeat against `cancel-deletion`.
- Test that no session survives the request: after it, refresh with a token held by another client
  (must be `401`), and call `PUT /api/auth/profile`, `/role` or `/theme` with a still-valid access
  token (must not return a fresh JWT). Confirm the `409` body and headers carry no token or cookie.
- Test the refusal: a request from the only Admin must be refused without creating a request.

**JWT claims decoded client-side**

- `decodeJwt()` in `web/src/services/session.ts` decodes without signature verification.
- Server-side validation is the real gate, but check: are any access control decisions made client-side based on decoded role claims that a user could manipulate locally (e.g., by editing IndexedDB)?
- Check if the `role` claim from a locally modified JWT would grant UI access to admin pages before the API rejects the request.

**JWT and refresh token storage**

- Access token stored in IndexedDB under key `ar_token`; refresh token under `ar_refresh_token`, both via `src/services/db.ts`.
- Test: is any XSS vector present in the React pages that could read IndexedDB?
- Check for dangerouslySetInnerHTML usage; check for unsanitized user-controlled content rendered as HTML.

## RBAC attack surface

Policies in `Program.cs`:

- `AdminOnly` → `RequireClaim("role", "Admin")`
- `AlphaOrAbove` → `RequireClaim("role", "Alpha", "Admin")`
- `BetaOrAbove` → `RequireClaim("role", "Beta", "Alpha", "Admin")`

**Self-service role elevation via `PUT /api/auth/role`**

- Allowed values: `Standard`, `Beta`, `Alpha`. Admin is blocked.
- Test: send `{ "role": "Admin" }` — should return 400.
- Test: send `{ "role": "admin" }` (lowercase) — check case-sensitivity.
- Test: send an unexpected value like `{ "role": "SuperAdmin" }` — should return 400.
- Test: can an Admin user call this endpoint to demote themselves? (Should be blocked.)

**Admin endpoints**

- `GET /api/admin/users` — requires `AdminOnly`. Test with no token, Standard token, Beta token.
- `PUT /api/admin/users/:userId/role` — requires `AdminOnly`. Test with non-Admin tokens.
  Then test the **target** role, not just the caller: an Admin sending `{ "role": "Admin" }` must be
  refused. `AdminService.SetUserRoleAsync` rejects Admin as a target so the only route to Admin stays
  `ADMIN_SEED_EMAILS` at startup (GHSA-2r4v-cc85-6g7w). Without that, one compromised Admin token
  mints more Admins that survive the original account's removal. Check the lowercase and unknown-value
  forms here too, as with `PUT /api/auth/role` above.
- `POST /api/admin/users/:userId/deletion` (#635) — requires `AdminOnly`; takes `{ reason }`
  (required, at most 500 characters) and returns `{ deletionDueAt, alreadyPending }`. Test with
  non-Admin tokens. It runs the self-service recording path, so test the same refusals: targeting the
  only Admin must create no request, an unknown `userId` is `404`, and repeating it for a pending
  account must change nothing and send no second cancel-link email. Confirm the response never
  carries the cancel link or its token.
- `GET /api/admin/pending-deletions` (#635) — requires `AdminOnly`; lists every open request with
  the User's email and the requesting Admin's email. Test with non-Admin tokens.
- `POST /api/admin/field-exclusions` (#636) — requires `AdminOnly`; takes `{ customerId,
  requestedAt, note }` (Customer ID 1 to 2^31−1, request date not in the future, note required and
  at most 500 characters) and returns `{ id, appliedAt, alreadyApplied }`, never a Customer ID. Test
  with non-Admin tokens. Repeating it for an excluded Driver must change nothing. An invalid request
  is `400` and records nothing. When the independent journal can't confirm the exclusion, it is
  `503` with `no-store` and the database records nothing (#637); a host with no journal configured
  refuses every apply. Until the API process has reconciled exclusions with the journal, every Real
  Field reader answers the same `503`, so a restored database can't serve a Field that still counts
  an excluded Driver.
- `GET /api/admin/field-exclusions` (#636) — requires `AdminOnly`; lists every active exclusion with
  its Customer ID, one of the two named Admin exceptions in `RealProvenanceContractTests`. Test with
  non-Admin tokens.
- `GET /api/admin/feature-flags` — requires `AdminOnly`. Test with non-Admin tokens.
- `POST /api/admin/feature-flags` — requires `AdminOnly`.
- `PUT /api/admin/feature-flags/:id` — requires `AdminOnly`.
- `DELETE /api/admin/feature-flags/:id` — requires `AdminOnly`.

**Scoped Driver references**

- Read docs/research/driver-scoped-references.md for the controlled synthetic test topology.
  `GET /api/drivers/scoped/discovery` and `/follows`, and `POST /api/drivers/scoped/detail`,
  `/comparison` and `/follows`, require the authenticated recipient. Ordinary startup has no
  reference catalog and cannot produce protected output.
- Replay another recipient's reference, swap purposes, supply a raw Customer ID, or use a reference
  at/after its original expiry. Compare generic unavailable bodies and `no-store`; probe grant,
  proof, consent, source/catalog and independently current history loss during held dispatch.
  Visitors and hidden groups must never receive names or Driver-addressing references.
- A retained Follow is no authorization. Verify immediate inactivity, unchanged original clocks,
  reactivation strictly before day 90, physical removal by day 97 and User-delete private erasure.
  Include raw SQL writers and alternate legacy Driver routes, not only normal service calls.

**Personal display and withdrawal**

- `GET /api/drivers/scoped/personal` requires the authenticated owner and module-owned protected
  dispatch. Probe another User's input, claim-only identities, source/journal uncertainty and stale
  response delivery; no name or private result may survive invalidation. Apply the browser/restore
  boundaries linked from `src/AGENTS.md`.
- `POST /api/drivers/privacy/withdrawal` takes only an operation UUID and `personal`/`sharing`
  scope. Replay another User's UUID or change its scope; the request must not transition another
  association. Test lost responses, reload and owner rotation during refresh: the original operation
  remains a veto and cannot replay as the replacement User. Durable intent and writer drain do not
  certify Live erasure or backup expiry.
- Compare no-store successes and denials in actual HTTP/browser fixtures. A local tab signal or
  pending-operation record cannot grant permission; delayed/obsolete values must stay cleared.

**Cross-user data access**

- Probe the resource-filter boundary before endpoint-specific validation: legacy Real Driver
  routes must return `503` with `no-store`, including malformed IDs and bodies, while independently
  accessible account/catalog routes remain usable. Telemetry must be unavailable even under Demo.
  Confirm no attributed upload is bound/persisted and catalog detail exposes no private overlays.
  A forged namespace header, stored claim or `iracing_id` claim cannot reopen these paths.

- `PUT /api/auth/profile` accepts a self-asserted Customer ID. Claim the same ID from two Users,
  including concurrent requests: exactly one claim must persist and the loser must receive a
  non-disclosing `409 Conflict` that identifies no account. The filtered unique index, not a
  read-before-write check, is the race-safe control.
- `GET /api/series/:id/weeks/:num/cars/:id/percentile` — takes no Customer ID since #590 and always computes for the caller's Subject Driver; a supplied `customerId` query value is ignored. Real access is refused by `LegacyDriverAccessGuard`. Demo IDs establish neither real ownership nor disclosure permission.
- Test: can an unauthenticated user query percentiles?
- Confirm no route returns another Driver's percentile: the arbitrary-Driver lookup was removed in #590 (ADR 0006).
- For an eligible Demo request, test the **write**, not just the read (GHSA-cjjj-33vx-38g5): query that endpoint with a `customerId`
  query value that is not the caller's Subject Driver and confirm it is ignored and no `CarPercentileResult` row is cached against
  the caller for another Driver. A cache write keyed on the caller while holding a *different* synthetic Driver's figures poisons that caller's own
  "Your pct" overlay and recommendations with someone else's numbers. The eligible Demo Driver path
  (`SubjectDriverContext` resolving to `DemoData.DriverCustId`) must remain able to write.
- `GET /api/users/me/analytics` — `/me/` in path should return only the authenticated user's data. Verify the service resolves user from JWT `sub` claim, not from a query parameter.
- `GET /api/telemetry/laps` — verify ordinary denial even under Demo; a bare authenticated User ID
  must not release legacy owned laps.

## Unbounded query inputs and cache-key bypass (GHSA-jv96-89xc-98h2)

The historical bypass swallowed an unstorable-key insert failure and returned fresh provider data
on every request. Current copy commits propagate failures, and ordinary Real acquisition remains
closed. Probe input bounds before acquisition and verify that failed/stale commits cannot return
fresh evidence; controlled synthetic tests are the positive authority fixtures. Driver-search keys
hash normalized terms so stored key text does not retain raw name queries.

- `GET /api/users/me/rivals/search?term=<...>` — the one iRacing-backed route taking free text. `term` is
  capped at `IRacingCacheKeys.MaxDriverSearchLength` (64) and refused with `400` above it; below
  `IRacingCacheKeys.MinDriverSearchLength` (2) it returns an empty list rather than erroring (a caller
  mid-keystroke). It also sits behind the per-user `iracing-search` rate-limit policy
  (`SEARCH_RATE_LIMIT_PERMIT_PER_MINUTE`, default 30/min, partitioned by the `sub` claim).
  - Test: send a term at exactly 64 chars (accepted), 65 chars (400), and just under 2 chars (empty
    list, not an error).
  - Test: send 65+ chars via URL-encoding, repeated whitespace, or a term that only exceeds the bound
    after trimming — confirm the check runs on the trimmed value, matching what the key factory hashes.
  - Test: issue 31+ distinct valid search terms from one authenticated user inside a minute — expect
    `429` once the `iracing-search` policy's limit is hit, independent of the global and `auth`
    policies.
  - Test: confirm the response for an over-length term never reaches the cache or iRacing (no delay
    consistent with a live upstream call).
- `GET /api/series/:id/standings` (and the TT/qualifying variants) — a caller-supplied `carClassId` or
  `raceWeekIndex` not present in the resolved season is refused `404` before any cache lookup.
  - Test: supply a `carClassId`/`raceWeekIndex` far outside any real season's range (e.g. `-1`,
    `999999`) — expect `404`, not a cache row keyed on the arbitrary value.
  - Test: supply `raceWeekIndex=0` for a season that has a week at index 0 — must succeed (zero is a
    real Race Week Index, not "missing"); don't mistake a `404` here for correct behavior.
  - Test: omit `carClassId`/`raceWeekIndex` entirely — must still resolve to the season's first class /
    week in progress, confirming the validation only rejects a *supplied* bad value.
- General probe for any other iRacing-backed endpoint taking a query parameter: does an extreme-length
  or arbitrary-ID value produce a distinctly slower response consistent with an uncached live fetch on
  repeat requests? That timing signature is how this class of bug was found.

## iRacing OAuth callback (incomplete)

`POST /api/auth/callback?code=&state=` — `[Authorize]`; a missing `code` or `state` returns `400`, and otherwise `AuthService.HandleCallbackAsync` throws `NotImplementedException`, which the controller turns into `501` "iRacing OAuth linking is not yet available."

When this is implemented, the following must be present:

- CSRF protection: `state` parameter must be validated against a server-side nonce bound to the user's session. Without this, an attacker can forge the callback.
- Authorization code must be exchanged server-side, never exposed to the client.
- Test after implementation: can the callback be replayed? Can `state` be forged?

## File upload (`POST /api/telemetry/upload`)

First verify the current lifecycle denial in `src/AGENTS.md`: valid and invalid recordings,
forged Demo headers and unknown catalog IDs must not reach parsing or persistence. The browser
cases in web/e2e/telemetry.spec.ts check unavailable upload and My Laps responses.

The retained `TelemetryUploadService` and `IbtParser` implementation is exercised directly by
service/parser tests. Controlled synthetic HTTP upload/owner reads are exercised by
`PrivateUploadHttpTests`; apply docs/research/private-upload-lifecycle.md to probe stale authority,
other-owner attribution, dormant cutoff, historical-association deletion, unsent output and active
writer drain. These fixtures must not be selectable in ordinary startup. Apply the following
transport validation cases to product HTTP only after its verified attribution/protected access
integration; current production denial does not establish legacy `400`/`413` outcomes.

Content validation in `IbtParser.Parse()`:

- Rejects files smaller than 144 bytes (minimum valid `.ibt` header size).
- Rejects unsupported version bytes (only version 1 or 2 accepted — serves as a content-type gate against non-`.ibt` files).
- Validates all header-derived offsets and lengths against actual file length before any allocation or seek.
- Validates session date is within `DateTimeOffset` representable range.
- Wraps `EndOfStreamException`, `OverflowException`, `ArgumentOutOfRangeException`, `OutOfMemoryException` as `InvalidDataException` — no raw exceptions escape to the API layer.

Retained parser/service validation cases:

- Upload a non-`.ibt` file (text, image, script) — must be rejected (version check fails even if extension matches).
- Upload a 100-byte file — must be rejected (too small).
- Upload a crafted binary with `sessionInfoOffset + sessionInfoLen > fileLen` — must be rejected without allocating the oversized buffer.
- Upload a crafted binary whose **data-record** bounds are out of file: a negative or oversized `bufLen`
  (header offset 36), or a `firstBufOffset` (offset 52) past the end of the file. `IbtParser.Parse()`
  must reject before the `new byte[bufLen]` allocation and before the seek — a `bufLen` near
  `int.MaxValue` is an allocation DoS, and an out-of-file `firstBufOffset` reads past the payload
  (GHSA-c53f-fpw7-m35f). Note this is a **different** guard from the `sessionInfo*` case above;
  verifying one does not cover the other.
- Upload a file with path traversal in the filename (`../../../etc/passwd`) — filename is not used for storage or execution; verify no path traversal occurs.
- Upload a recording naming a **car or track ID that is not in the catalog** — `TelemetryUploadService`
  must refuse it, not create the row. The `.ibt` session YAML is attacker-controlled, so letting it
  mint `Car`/`Track` rows would let any authenticated user write the *public* catalog that
  `/cars` and `/tracks` serve (GHSA-6v3w-2j74-8424). Catalog ingestion and the Seeder are the only
  writers. Confirm the refusal happens before any `UploadedLap` row is written.
- Confirm the size bound is enforced twice, not once, and that the two bounds still disagree in the
  right direction: a file over `TelemetryUpload.MaxFileSizeBytes` (250 MB) reaches the action and gets
  a `413` naming the limit, while a request over `TelemetryUpload.MaxRequestBytes` (the file bound plus
  1 MB of multipart headroom) is cut off during model binding — before the action runs — with a bare
  `400` ("Failed to read the request form."). `MaxRequestBytes` must stay strictly above
  `MaxFileSizeBytes`, or the `413` path is unreachable (GHSA-6hf4-vppr-mxpj — the upload page had
  advertised 250 MB while the API's only enforced bound was a hardcoded 500 MB).

## Feature flags

`GET /api/feature-flags` — returns flags the authenticated user is entitled to see, filtered by `MinimumRole`.

- Test: can a `Standard` user see flags with `MinimumRole = "Alpha"` or `"Admin"`?
- Test: can a user call `GET /api/admin/feature-flags` (all flags) with a non-Admin token?
- Check: can feature flag state be manipulated client-side (via browser devtools on FeatureFlagContext) to unlock UI gated on flags, and would that give access to any actual API functionality?

## Infrastructure and configuration

**Container privilege (GHSA-4whp-7hv6-jvv6)**

- Both runtime images (`Dockerfile`, `ingestion.Dockerfile`) run as the non-root `app` user
  (`USER $APP_UID`, UID 1654) rather than root.
- Test: `docker compose exec -T api id` (and the ingestion container, with `--profile ingestion`)
  must report `uid=1654(app)`, not `uid=0(root)`. A finding here (root reappearing) is a
  container-escape severity multiplier on any future RCE, not a standalone bug.
- Test: from inside the API container, attempt a write outside the app's home/mount (e.g. under
  `/app` next to the published DLLs, or elsewhere in `/`) — should fail with a permission error;
  only the `app` user's home and the mounted mail drop should be writable. Nothing needs the home
  any more: the Data Protection key ring is stored in the database, wrapped by a Key Vault key when
  deployed.
- Not in scope to re-probe here: whether the `.dockerignore` entries for `.env*`/`private/` actually
  keep those paths out of the build context is a build-time property, not something reachable from a
  running container — verify it the way `docker-containers` does (a probe `COPY` build), not through
  request-based testing.

**CI/CD supply chain (GHSA-j6j2-8f7p-qv9r, ADR 0008)**

- Every `uses:` across `.github/workflows/` is pinned to a full 40-hex commit SHA with a trailing
  `# vX.Y.Z` comment; `deploy.yml`'s two deploy jobs additionally hold `id-token: write` and exchange
  it for an Azure session that can update the production Container Apps, and `packages: write`,
  which lets their `GITHUB_TOKEN` push the public GHCR images those apps pull.
- Test: grep `.github/workflows/*.yml` for a `uses:` line without a 40-hex SHA (a version tag or
  branch name instead) — a hit reintroduces the finding this advisory closed.
- This is a repository-configuration check against the workflow files, not something reachable from a
  running container or the deployed app — report a finding here against the workflow YAML, not as an
  app-level vulnerability.
- Both deploy jobs declare `environment: production`, which is what puts `environment:production`
  (not `ref:refs/heads/main`) in the subject the Azure federated credential matches — the third
  remediation bullet of this advisory. That credential-side match can't be probed from the
  workflow file; grep confirms only that the `environment:` line is present, not that GitHub's side
  is actually restrictive. Testing it takes **two** calls (an authenticated `gh` session with
  repo-admin read, not the local dev environment) — the first reports only which *kind* of policy is
  set, never the branches:

  ```bash
  gh api repos/<owner>/<repo>/environments/production                            # expect custom_branch_policies: true
  gh api repos/<owner>/<repo>/environments/production/deployment-branch-policies # expect exactly one entry: main
  ```

  An empty or absent allowlist is the finding that matters: the credential matches the environment
  and ignores the ref, so a job on any branch could then declare the environment and mint the Azure
  token. Relying on the "protected branches" option instead is also a finding, but it fails the other
  way — this repository's `main` is protected by a **ruleset**, which that option cannot see, so it
  would match no branch and block deploys rather than admit extra ones. A finding here is a
  repository/cloud-configuration gap, not an app-level vulnerability; see the `azure-infrastructure`
  agent for why both the environment declaration and its branch allowlist are required together.
- `version.yml` holds the other privileged credential: the release GitHub App, whose private key is
  the `RELEASE_APP_PRIVATE_KEY` secret and whose client ID is the `RELEASE_APP_CLIENT_ID` variable.
  The key is an environment secret of `release`, which the `release` job declares, not a repository
  secret, which a workflow on any branch could read; `release`'s deployment-branch policy admits only
  `main`. Like `production` above, that policy lives in repository settings: the same two calls
  against `environments/release` confirm it, and a repository-level `RELEASE_APP_PRIVATE_KEY` is a
  finding. The job mints a `contents: write` token for the App, which the `main` ruleset lists as
  its one bypass actor, so a push with that token skips every required check. By design (ADR 0008
  and the workflow's header) its one push is the `chore(release)` stamp commit with its tags.
- Test: grep `.github/workflows/*.yml` for `RELEASE_APP_PRIVATE_KEY`. A hit in any workflow other
  than `version.yml` is a finding, and so is any push from `version.yml` beyond the stamp commit and
  its tags: its `checkout` step keeps the App token as the git credential, so a later `git push`
  uses it without naming it. Either would let unreviewed content reach `main` past the ruleset.

**Forwarded-header trust (GHSA-fq5w-frqr-6px2)**

- `ForwardedHeadersPolicy` owns the trust decision (`ForwardLimit = 1`, cleared
  `KnownNetworks`/`KnownProxies`); the host registers the middleware only via
  `ASPNETCORE_FORWARDEDHEADERS_ENABLED`.
- Test: send a request with a forged `X-Forwarded-For` header (e.g.
  `X-Forwarded-For: 203.0.113.77`) against a deployed instance and confirm the logged client address
  is the real one, not the forged value — `RequestLoggingMiddleware`'s line in the Application
  Insights `traces` table reads `HTTP GET <path> responded <status> in <ms> from <ip>`; the forged
  value must appear nowhere in it. Send it once while the app is at zero replicas and once warm: the
  request that wakes the app is logged with an internal platform hop's address instead of the real
  one, the accepted exception `ForwardedHeadersPolicy` describes, and is a finding only if the forged
  value appears. Locally (no reverse proxy, setting unset), confirm the same forged header is ignored
  and the real peer is used.
- Test: send `X-Forwarded-For: <forged>, <realish>` (two entries) — only the rightmost entry may be
  believed (`ForwardLimit = 1`); confirm the forged left-hand entry never becomes the effective
  client address.

**Secret-name mapping collisions**

- `HyphenToUnderscoreSecretManager` replaces hyphens with underscores. Check: could two configured secret names collide after transformation?

**CORS**

- `ViteDev` policy (`WithOrigins("http://localhost:5173")`) is only applied in Development.
- Test against production build: verify no `Access-Control-Allow-Origin` header is returned for cross-origin requests.

**API documentation**

- The OpenAPI document (`/openapi/v1.json`) and Scalar reference (`/scalar/v1`) are mapped only in
  Development (`app.Environment.IsDevelopment()`).
- Test: are both routes inaccessible in a production-mode build?
  (`ASPNETCORE_ENVIRONMENT=Production`)

**Error messages**

- Unhandled exceptions flow through `ExceptionHandlingMiddleware` → RFC-7807 `application/problem+json`; every mapped status except the catch-all 500 includes the exception message as `detail` — the 4xx (e.g. `ArgumentException` / `InvalidOperationException` → 400, `KeyNotFoundException` → 404) and the 503s — and the 409 not-linked and pending-deletion bodies carry it as `message`; only 500 hides it. Controllers' `BadRequest(...)` calls pass fixed strings, but `AdminController.DeleteFlagAsync` returns `NotFound(ex.Message)` itself.
- Check: do any of those surfaced messages (4xx, 503, the 409 bodies, the flag-delete `404`) leak internal details (stack traces, connection strings, internal IDs) that should not reach the client?
