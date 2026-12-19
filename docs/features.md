# ApexRacers Features

ApexRacers helps iRacing drivers understand where they are competitive by combining
weekly-series data, personal telemetry, and synthetic/demo data for development.

Driver authorization is being integrated. Eligible synthetic Demo views remain available; legacy
Real Driver workflows return unavailable until they join protected authorization and publication.
Telemetry upload and saved-lap routes are unavailable in both modes. Account, catalog, series and
schedule routes retain independent access; private upload presence does not personalize the schedule.
These limits do not establish live proof, consent,
publication safety or completed retention/restore validation.

Evidence copies now carry explicit purpose, provenance and generation metadata. Synthetic seeding
and Demo calculations use the same write boundary; source loss withdraws dependent copies.
Historical collection has an explicit request lifetime, separate from continuing official evidence
retention. Real collection issuers remain unavailable until their ownership/catalog integrations
exist. [Copy-fence evidence](research/driver-copy-writer-inventory.md) records the implemented scope
and the deployment checks still required.

Whole-cohort publication candidates can now be exercised offline with controlled synthetic inputs.
They prepare supported joint lap/rating ranges, permitted named variants and the unchanged exact
owner Percentile Rank for catalog risk review. These artifacts do not open product endpoints or
admit a production catalog; combined-release admission remains separate.
[Candidate evidence](research/whole-cohort-publication-candidates.md) declares the fixed fields,
audience/owner variants and remaining review obligations.

Controlled synthetic Driver discovery, detail, comparison and Follow now use short-lived opaque
references bound to the signed-in recipient and purpose. Each use and protected dispatch rechecks
current ownership, consent and source/catalog evidence; raw Customer IDs and retained Follows
cannot grant access. Follow loss preserves its original reactivation and cleanup deadlines.
These API paths remain unavailable under ordinary startup. Controlled browser cards, own-User
withdrawal and bounded sensitive reads now exercise this path; physical snapshot/legacy-binary
rehearsals preserve current prohibitions and original clocks.
[Reference evidence](research/driver-scoped-references.md),
[browser evidence](research/driver-browser-validity.md) and
[restore evidence](research/driver-migration-restore.md) record the controlled scope and remaining
production and integrated acceptance gates.

Controlled synthetic rollout now enforces explicit pilot enrollment, declared catalog/collection
scope and shared operating budgets at acquisition and protected dispatch. Every stage promotion
requires current approval/evidence; safety stops preserve withdrawal and cleanup. Admin status,
preview tiers and UI flags confer no enrollment or Driver permission. Ordinary Real operating
authority remains unavailable; the existing Demo preview stays usable.
[Operating evidence](research/driver-operating-admission.md) records the synthetic contract and
remaining provider/client/quota and deployed prerequisites.

## Core Workflows

- **Series and week browsing:** view active series, current race weeks, eligible cars,
  track context, and aggregate lap-time statistics. Week Detail also shows each car's world-record
  lap at that week's track and the gap from the field's fastest lap to it, or a dash when no
  record is available.
- **Percentile calculation:** compare a driver's lap time against the field for a
  series, week, and car. The calculation is always for the signed-in User's own Subject Driver:
  it takes no Customer ID, so no one can look up another Driver's percentile. Eligible demo users
  save classified results for the Demo Driver. Canonical evidence selections retain
  separate histories, and refreshing the same Week replaces its contribution. Demo Subjects use
  synthetic Race Evidence; verified typed private-upload calculations retain their separate
  authorization, session-type and Race Week rules. Quarantined uploads do not supply those results.
  Each Personal Best carries the evidence that produced it. Coherent analytics use the same classified history; verified Personal dispatch is exercised only in
  controlled synthetic hosts. See [the reader contract](research/percentile-history-readers.md). Percentile and placement headlines appear only once five drivers
  have set a time; smaller fields report their driver count without presenting a
  coarse position as a meaningful competitiveness result.
- **Car recommendations:** order cars by the lap time the signed-in driver is projected
  to set in each, with that ordering shown as its Recommendation Rank. A car the driver entered that
  Race Week shows its Field Size and, when the field is large enough, the driver's Percentile Rank;
  a projected-only car instead labels the historical Expected Percentile used for its projection
  and claims no place in that Field.
  Expected Percentile averages distinct eligible Weeks in the same Series and selection through
  the requested Week, including across Seasons. Missing Personal Bests and Fields below five
  contribute nothing; an empty history stays absent. Analytics displays each Week with its own Personal Best, evidence, Field median and Track;
  the latest chronological Week supplies the card headline and pace comparison.
- **Strategy briefings:** summarize track, pit, weather, BoP, and personal context for
  a race week.
- **Telemetry:** controlled synthetic uploads now require verified ownership and personal opt-in;
  their protected all-time bests and percentile calculations use typed, tracked sources. Unverified
  previews are transient and non-identifying. Production upload and saved-lap API access remains
  unavailable pending real proof/journal integration; requests are denied before body binding.
  [Private-upload evidence](research/private-upload-lifecycle.md) records recovery/deletion boundaries
  and the distinction between live erasure and unverified backup expiry.
- **Driver analytics:** show percentile history, progression, recent races, profile
  stats, achievements, and head-to-head comparison surfaces when iRacing data is
  available.
  Sensitive reads refresh at least every 15 seconds while connected and visible, with display
  validity capped at 30 seconds from check start. Offline, suspended, expired or uncertain
  display clears and must pass a fresh protected read. Controlled synthetic personal/shared
  cards support own-User consent withdrawal; Real authorization remains unavailable.
  Withdrawal confirmation distinguishes a recorded request from active writer drain,
  verified live erasure and backup expiry, and does not promise recall of delivered/exported bytes.
  See [browser evidence](research/driver-browser-validity.md).
- **iRacing standings:** report championship, Time Trial, qualifying, and category-leaderboard
  Standings without conflating those awarded positions with ApexRacers' Recommendation Rank.
- **Catalog exploration:** browse current cars and tracks; private Uploaded Best overlays are
  omitted pending protected personal publication. Retired catalog entries stay available through their direct
  detail URLs so historical laps remain reachable without crowding the default lists.
- **Admin controls:** manage non-Admin user roles and feature flags through an Admin-only panel.
  Admin promotion uses startup seeding; the role-management API cannot grant or remove Admin.
  The panel also starts an account deletion for a User who asked by email, with a recorded reason,
  and lists every account in Pending Deletion (see [Access Model](#access-model) below). Its Field
  Exclusions tab applies a Field Exclusion for a Driver who asked by email and lists the active ones
  (see [Access Model](#access-model) below).

## Access Model

Changing an email address or setting a new Claimed Identity Customer ID requires the current account
password. Ordinary display-name/theme edits and an unchanged Customer ID do not. This confirms access
to the local account; a Claimed Identity still does not prove ownership of an iRacing Driver.
Changing a claim is unavailable when an active authorization binding exists, so a profile edit
cannot bypass the required identity lifecycle transition. Ordinary account edits remain available.

**API clients upgrading to v8.0.0:** include `currentPassword` in the JSON body of
`POST /api/auth/request-email-change` alongside `newEmail`. Include it in
`PUT /api/auth/profile` when supplying an initial or changed non-null `iRacingCustomerId`.
An omitted or null Customer ID preserves the existing claim. Missing or incorrect passwords reject
these sensitive updates before any profile mutation or email delivery; response shapes and the
email confirmation-link step are unchanged. The Settings page supplies the password for both flows.

Successful password changes revoke the account's active refresh tokens on every device, including
the current one. Existing access tokens remain valid until their normal expiry (up to 15 minutes);
devices must then sign in again. A rejected password change leaves sessions unchanged.

Presenting a retained, already-revoked refresh token also revokes the account's active refresh tokens as a
possible credential-reuse signal. Devices must sign in again when their current access tokens expire;
an unknown token or an expired token that was never revoked does not affect other sessions.

A new account must confirm its email address by following the emailed confirmation link before it
can sign in. Registration answers with the same generic acknowledgement whether or not the address
is already registered, so the response never reveals who has an account.

Sign-in answers the same way for every failure — an address with no account, one that has not been
confirmed, a throttled sign-in, and a wrong password are indistinguishable. Repeated failed sign-ins
are counted against the machine they came from rather than against the account, so a stranger who
knows a driver's email cannot keep that driver signed out — the driver can still sign in normally
from their own device. The account's owner is emailed if something is guessing at their password,
rather than being told in the sign-in response, since anyone guessing a password would otherwise
learn from it that the address is registered. Password reset behaves the same way: an unknown address
and an expired link produce identical answers.

A User can delete their own account from Settings, under Delete account, by entering their current
password and typing the account's email address. The request signs out every session on every
device at once and puts the account into Pending Deletion (see [`CONTEXT.md`](../CONTEXT.md)) for
7 days. During that time a correct sign-in issues no session and offers only to cancel the deletion;
cancelling signs in and leaves the account as it was. Wrong credentials still get the same generic
refusal as any other failed sign-in, so only the password holder learns that an account is pending.
The request also emails the owner the deletion date and a link that cancels the deletion until then.
Opening the link only shows the choice; the deletion is cancelled when the reader presses
**Keep my account**, so a mail system that opens links to scan them cannot undo it. The link works
only for that one request, cancels without signing in, and stops working after a password reset;
signing in with the new password can still cancel. Whichever way the deletion is cancelled, the owner
is emailed to confirm it.
A User who can't use Settings can ask by email from the account's address; an Admin then starts the
deletion from the Admin panel, recording why. It works exactly as a self-service request, the cancel
link included, and asking again while the account is pending changes nothing. The Admin panel lists
every account in Pending Deletion with its due date, who started it, the reason, and whether the
background pass has started or is stuck on it.
When the 7 days end, a background pass removes the account, and its email address can register
again. The only Admin cannot delete their account. An account linked to a Driver can delete itself
too: its Driver data stops being used the moment deletion is requested, and comes back unchanged if
the deletion is cancelled. When the 7 days end, the background pass first records the deletion in
the independent enforcement journal, then erases the account's own Driver data within 7 days. If
the journal is unavailable, the deletion waits and the pass tries again. Signing in can still
cancel it then only while the journal confirms it recorded nothing; once the journal has recorded
the deletion, it can no longer be cancelled.

A Driver without an account can ask by email to be left out of other people's Fields. An Admin who
accepts the request applies a Field Exclusion (see [`CONTEXT.md`](../CONTEXT.md)) from the Admin
panel with the Driver's Customer ID, the date they asked and a note; applying it again for the same
Driver changes nothing. From the next read, the Driver's Race Laps leave every Field built from
iRacing results, past Race Weeks included, so they no longer count toward anyone's Percentile Rank,
Field Size or Field median, and stored readings that counted them are prepared again without them.
Their stored results and the values iRacing awards, such as finishing positions and Strength of
Field, are kept as iRacing gives them. If the Driver later becomes a User with a verified,
consented link to that Driver, they are still measured in their own Field. Synthetic Demo Fields are
never affected. An exclusion cannot be lifted yet.

Each exclusion is written to an independent write-once journal before it takes effect, so restoring
the database from a backup cannot undo it. If the journal cannot confirm an exclusion, the Admin is
told it is not in force yet and nothing is recorded. When the application starts, and every half
hour after that, it checks the database against the journal and puts back any exclusion a restore
removed, with its original dates. Until that check has succeeded, Field statistics built from
iRacing results are unavailable rather than possibly counting an excluded Driver, and a failed
check is retried every minute.

The application uses local account authentication with JWT access tokens and rotating
refresh tokens. Users have one role at a time: `Standard`, `Beta`, `Alpha`, or `Admin`.
Non-Admin users can choose Standard, Beta, or Alpha in Settings. Beta and Alpha are self-selected
preview tiers. Feature flags can be enabled for a minimum role tier;
an Alpha preview is open to anyone who opts in, rather than an invitation-only tester group.
Admin remains separately controlled.

Most account, telemetry, recommendation, and personal analytics views require sign-in.
Selected series, schedule, standings, catalog, strategy, and race-detail views are
public or partially public.

## Installing the app

ApexRacers ships a web app manifest, so a browser that supports installation offers to add it
as an app: Chrome and Edge show an install prompt, and Android can add a home-screen shortcut
that opens without browser chrome. The installed app uses the ApexRacers mark and a dark splash
screen.

This does not make the app work offline. Every page still needs the network, because there is
no service worker — that is a separate capability with its own caching and offline-behaviour
decisions, and it has deliberately not been built.

## iRacing Data Modes

Some iRacing-backed features require service credentials that may not be available in
all environments. The app uses feature flags to keep those surfaces hidden or backed by
clearly labeled synthetic demo data until live data is available.

- `iracing-live` selects live iRacing data. With it on alone, only the catalog (series, schedules,
  cars and tracks) is shown; every Driver page is hidden from navigation and shows the coming-soon
  page, because live data serves no other Driver's Customer ID.
- `iracing-demo` reveals the same surface with synthetic data for preview/testing.

## Architecture At A Glance

- Backend: ASP.NET Core API, EF Core, PostgreSQL, background ingestion worker, and a
  seeder CLI.
- Frontend: Vite, React, TypeScript, Vitest, and Playwright.
- Data: persistent domain entities for queryable shared data, cached mapped DTOs for
  read-mostly iRacing responses, and user-owned data such as telemetry laps and rivals.
