# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Every merge to `main` is released (the `Version` workflow tags `v<major>.<minor>.<build>`), and
each release gets its own section below. Branches never edit this file: each writes its entries to
`changelog.d/`, and the workflow stamps them into the section for the version its merge mints.
`Unreleased` stays empty. Before this scheme, dependency-only builds were rolled into the next
section, so some older tags have none.

## [Unreleased]

No unreleased changes.

## [16.6.19] - 2027-01-01

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#729)

## [16.6.18] - 2027-01-01

### Changed

- chore(deps): Bump the `npm-minor-patch` group across 1 directory with 2 updates (#733)

## [16.6.17] - 2027-01-01

### Changed

- chore(deps): Bump `@fontsource/sora` from `5.3.1` to `6.0.1` in `/web` (#731)

## [16.6.16] - 2027-01-01

### Changed

- chore(deps): Bump `@fontsource/jetbrains-mono` from `5.3.1` to `6.0.1` in `/web` (#730)

## [16.6.15] - 2027-01-01

### Changed

- chore(deps): Bump `@fontsource-variable/material-symbols-outlined` from `5.3.13` to `6.0.0` in `/web` (#728)

## [16.6.14] - 2027-01-01

### Changed

- chore(deps): Bump `@fontsource/inter` from `5.3.2` to `6.0.0` in `/web` (#725)

## [16.6.13] - 2026-12-29

### Changed

- Merge pull request #724 from jwh3times/chore/take-skills (#724)

## [16.6.12] - 2026-12-29

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#723)

## [16.6.11] - 2026-12-28

### Changed

- chore(deps-dev): Bump `vite` from `8.4.5` to `8.4.6` in `/web` in the npm-minor-patch group (#722)

## [16.6.10] - 2026-12-27

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#721)

## [16.6.9] - 2026-12-27

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#720)

## [16.6.8] - 2026-12-25

### Changed

- chore(deps-dev): Bump the `npm-minor-patch` group across 1 directory with 3 updates (#719)

## [16.6.7] - 2026-12-25

### Changed

- chore: Bump `azure/login` from `3.1.0` to `3.1.1` in the actions-minor-and-patch group (#716)

## [16.6.6] - 2026-12-23

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#715)

## [16.6.5] - 2026-12-22

### Changed

- chore: Bump `actions/create-github-app-token` from `3.4.0` to `3.5.0` in the actions-minor-and-patch group (#714)

## [16.6.4] - 2026-12-21

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#713)

## [16.6.3] - 2026-12-21

### Changed

- chore: Bump `Scalar.AspNetCore` from `3.5.2` to `3.6.0` (#712)

## [16.6.2] - 2026-12-21

### Changed

- chore(deps): Bump the `npm-minor-patch` group in `/web` with 5 updates (#711)

## [16.6.1] - 2026-12-21

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#710)

## [16.6.0] - 2026-12-19

### Added

- A Field Exclusion now survives a database restore (#637). Each one is also written to the
  independent write-once journal, recording only the operation, the Customer ID, the date the
  Driver asked and when it was applied: no User, Admin or note. At startup, and on every 30-minute
  cleanup pass, the API compares the database with the journal. It puts back any exclusion a
  restore dropped, keeping its original dates, and invalidates the stored copies that counted the
  Driver again. It also journals any exclusion applied before this release.

### Changed

- Applying a Field Exclusion writes to the journal before the database records it. When the
  journal can't confirm it, the Admin page shows a 503, "Field Exclusion is unavailable: the
  journal couldn't confirm it, so it isn't in force yet. Retry later.", and nothing is recorded. A
  server with no journal configured, such as a local or CI one, refuses every new exclusion.
- Until the API has reconciled Field Exclusions with the journal, every Real Field returns 503
  rather than one that might count an excluded Driver again. That covers Percentile Rank, Car
  recommendations, Week Detail Car stats, series Car counts, Rival suggestions and comparisons,
  and race summaries. Reconciling takes moments after a start. When it fails, it is retried every
  minute, and output is closed again by any later pass that can't confirm the exclusions. Demo
  data is unaffected.

## [16.5.8] - 2026-12-18

### Changed

- docs(agents): add Dependabot catch-up and Deploys settings (#708)

## [16.5.7] - 2026-12-18

### Changed

- chore: Bump `OpenTelemetry.Instrumentation.AspNetCore` and `OpenTelemetry.Instrumentation.Http` (#707)

## [16.5.6] - 2026-12-18

### Changed

- chore(deps-dev): Bump the `npm-minor-patch` group in `/web` with 2 updates (#705)

## [16.5.5] - 2026-12-18

### Changed

- chore: Bump the `nuget-minor-patch` group with 1 update (#704)

## [16.5.4] - 2026-12-18

### Changed

- chore(deps-dev): Bump the `npm-minor-patch` group in `/web` with 2 updates (#703)

## [16.5.3] - 2026-12-16

### Changed

- chore: Bump the `nuget-minor-patch` group with 1 update (#702)

## [16.5.2] - 2026-12-16

### Changed

- chore(deps): Bump the `npm-minor-patch` group in `/web` with 3 updates (#701)

## [16.5.1] - 2026-12-16

### Changed

- docs: say how Vitest's -t matches a test inside a describe block (#700)

## [16.5.0] - 2026-12-16

### Added

- An Admin can apply a Field Exclusion for a Driver without an account who asked by email to be
  left out (#636). From the next read, that Driver's Race Laps leave every Real Field, past races
  included. They no longer count in anyone else's Percentile Rank, Field Size, Field Position, Top
  Share, Field median, Car recommendations, Week Detail Car stats, series Car counts or Rival
  suggestions. A race summary leaves out their row. Their stored results are kept, and the values
  iRacing awards (Strength of Field and every other Driver's finishing position) stay as iRacing
  reported them. Stored copies derived from a Field that held the Driver are invalidated and
  prepared again without them. If the Driver later becomes a Verified User with Personal Analytics
  Consent, they are still measured in their own Field. Demo Drivers are synthetic, so Demo Fields
  are never affected. An exclusion can't be lifted yet.
- A **Field Exclusions** tab on the Admin page applies an exclusion with the Driver's Customer ID,
  the date they asked and a required note, and lists every exclusion with when it was requested and
  applied, by which Admin, and the note. Applying one for a Driver already excluded changes
  nothing, and the page says so. The new routes are `POST api/admin/field-exclusions` and
  `GET api/admin/field-exclusions`, both Admin-only.

## [16.4.33] - 2026-12-15

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#698)

## [16.4.32] - 2026-12-15

### Changed

- chore: Bump the `nuget-minor-patch` group with 1 update (#697)

## [16.4.31] - 2026-12-15

### Changed

- chore(deps-dev): Bump `postcss` from `8.5.34` to `8.5.35` in `/web` in the npm-minor-patch group (#696)

## [16.4.30] - 2026-12-15

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#695)

## [16.4.29] - 2026-12-14

### Changed

- chore(deps): Bump the `npm-minor-patch` group in `/web` with 5 updates (#693)

## [16.4.28] - 2026-12-14

### Changed

- chore: Bump `dpage/pgadmin4` from `9.19` to `9.20` in the compose-minor-and-patch group (#692)

## [16.4.27] - 2026-12-14

### Changed

- The frontend guides now say `LoadingIndicator` renders data-loading messages, not every busy
  state: a button's pending label and the telemetry drop zone's heading stay plain text that never
  pulses. The guard test's note on the telemetry pulse now describes the upload icon pulsing while
  files upload.
- The verification guide records that an accessibility check which passes on retry, or measures a
  different value on each try, points at an animated state to read before calling it a flake (#671).

## [16.4.26] - 2026-12-13

### Changed

- Contributor and agent docs: the pull request template and the development-flow guide now say to
  use a closing keyword ("close", "fix", "resolve") only in the link lines at the top of a PR body,
  because GitHub closes every issue or pull request such a word names anywhere in the body. The
  merging guide adds three lessons from fixing a dependency advisory: re-run the vulnerable-package
  scan locally before writing the fix, pin a transitive package when no direct upgrade clears it,
  and close the Dependabot PR a fix replaces by hand. No product behavior changes.

## [16.4.25] - 2026-12-13

### Changed

- Code comments: the `IEmailSender` summary now names all three email senders in the order the API
  picks them: the Development file drop when `DEV_MAIL_DROP_PATH` is set (set outside Development,
  startup fails), otherwise Azure Communication Services when `ACS_CONNECTION_STRING` is set,
  otherwise the logging fallback, which sends nothing. No product behavior changes.

## [16.4.24] - 2026-12-13

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#683)

## [16.4.23] - 2026-12-13

### Changed

- Code comments: the logging email fallback's comments now say it logs a fixed "message withheld"
  warning and sends nothing, never the recipient, subject, link or token, instead of claiming it
  logs metadata. No product behavior changes.

## [16.4.22] - 2026-12-13

### Security

- CI: the `Version` workflow's release job declares `environment: release`, and the release GitHub
  App's private key is an environment secret of `release` instead of a repository secret, which a
  workflow on any branch could read. The environment's deployment-branch policy admits only `main`.
  The workflow header and the `code-reviewer` and `penetration-tester` agents say where the key
  lives. No product behavior changes.

## [16.4.21] - 2026-12-13

### Changed

- Agent docs and code comments: the `dotnet-api` agent now points to the backend guide's full
  exception-to-status map instead of a partial copy, and names both `409` responses that keep their
  own JSON shape. The error-handling middleware's summary and its registration comment now describe
  the pending-deletion response and place the middleware correctly, inside request logging. No
  product behavior changes.

## [16.4.20] - 2026-12-13

### Changed

- Agent docs: the backend guide's error-handling list now names every exception the API maps to a
  status, adding the pending-deletion `409` and the Demo-teardown `503`. It also says both the
  not-linked and the pending-deletion `409` keep their own JSON shape instead of ProblemDetails, and
  places the error-handling middleware correctly, inside request logging. No product behavior changes.

## [16.4.19] - 2026-12-13

### Changed

- Agent docs: the `penetration-tester` agent no longer expects a User holding a Driver grant to be
  refused account deletion (#649). Only the last Admin is refused; the agent now has testers check
  that a grant holder gets no Driver output while the request is open and gets it back on cancel.
  Its error-message guidance now names every response that carries an exception message (the 4xx
  and 503 ProblemDetails, the not-linked and pending-deletion 409 bodies, and the flag-delete
  `404`), and its OAuth callback entry gives the real `400`/`501` responses. The
  `AccountDeletionService.RequestAsync` summary drops the same stale grant-holder refusal. No
  product behavior changes.

## [16.4.18] - 2026-12-12

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#678)

## [16.4.17] - 2026-12-12

### Changed

- Agent docs: the `web/e2e/` Playwright entry in `docs/agents/test-proof.md` names port 8080, where
  Playwright starts the API, so `test-prover` refuses a proving run while something already listens
  there, such as the compose API, and names the port instead of failing without a reason. No
  product behavior changes.

## [16.4.16] - 2026-12-11

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#673)

## [16.4.15] - 2026-12-11

### Changed

- Agent and contributor docs: the shared-components list in `web/AGENTS.md` now names every shared
  component the pages use (#674). It adds `ResourceView` (the loading, error and not-linked states
  of a page's data), its exported `NotLinkedCard` (the no-Claimed-Identity card), and
  `CalculationSource` (the picker for the Lap Evidence Selection: Race Laps only, or Race Laps
  blended with all Uploaded Laps or only chosen Sim Session Types). No product behavior changes.

## [16.4.14] - 2026-12-11

### Fixed

- Loading messages ("Loading…", "Loading analytics…", "Comparing…", "Uploading…" and the rest) now
  stay readable while they show. They used to pulse their own text, which faded it to about 2.1–2.6:1
  contrast against the page in both themes, below the WCAG AA minimum of 4.5:1, for part of every
  cycle (#671). The text now holds still at full contrast, and a small cyan dot beside it pulses
  instead. The dot stops moving for anyone whose system asks for reduced motion, and screen readers
  hear each message as a status.

## [16.4.13] - 2026-12-11

### Changed

- Agent and contributor docs: `web/e2e/` Playwright tests can now be proven by `test-prover`, and run
  locally, against an isolated stack instead of the `docker compose` one. The stack is a throwaway
  PostgreSQL container seeded with `--ci --demo`, the built SPA, and the Release API that
  Playwright starts itself, following `e2e.yml`. `docs/agents/test-proof.md` no longer calls these
  tests unprovable, and the `react-frontend` agent gains the recipe beside its `docker compose` one.
  The specs that run SQL through `e2e/helpers/db.ts`, and `web/privacy-e2e/`, still need more
  than this stack. No product behavior changes.

## [16.4.12] - 2026-12-11

### Fixed

- Playwright E2E: the CSP check of the Demo routes no longer times out on a slow CI runner. One test
  walked all 18 Demo routes inside Playwright's 30-second per-test limit and took 21–28 seconds when
  green, so a slower runner failed it on every try with no CSP violation (#654). The same 18 routes
  now run as three tests of six (series pages, catalog and races, driver pages), each with its own
  user and the full time budget. Every route is still checked for zero CSP violations, and no
  timeout or retry was raised.
- Playwright E2E: a route dropped from, repeated in or added to those CSP route groups now fails a
  static test that checks them against the list of iRacing-gated routes. That list moved into the
  shared `e2e/helpers/gatedRoutes.ts`, which the accessibility audit of gated pages also uses.

## [16.4.11] - 2026-12-11

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#663)

## [16.4.10] - 2026-12-11

### Changed

- chore: Bump the `nuget-minor-patch` group with 1 update (#668)

## [16.4.9] - 2026-12-11

### Changed

- chore(deps-dev): Bump the `npm-minor-patch` group in `/web` with 2 updates (#667)

## [16.4.8] - 2026-12-11

### Changed

- chore(deps): Bump the `npm-minor-patch` group in `/web` with 4 updates (#665)

## [16.4.7] - 2026-12-11

### Security

- Pin the JWT stack's transitive `Microsoft.Bcl.Cryptography` dependency to 10.0.16 to address
  the .NET denial-of-service advisory GHSA-jhxf-6qff-p2jg.
- Update the ASP.NET Core, Entity Framework Core and `Microsoft.Extensions` packages to 10.0.16
  to address the ASP.NET Core denial-of-service advisory GHSA-fq9x-gv3c-8fxr and the Identity
  advisory GHSA-47j5-f64q-w7xc; `Scalar.AspNetCore` moves to 3.4.4 with them.

## [16.4.6] - 2026-12-08

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#662)

## [16.4.5] - 2026-12-08

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#661)

## [16.4.4] - 2026-12-08

### Changed

- Contributor docs: the README's Transactional email section now lists every account email the API
  sends (#643). It named four kinds and missed the suspicious sign-in notice, which carries a
  password-reset link, the notice to an already-registered address, the email-change notice to the
  old address and the confirmation that a deletion was cancelled. The README and `.env.example`
  also said that with no email provider configured the API logs each email's subject; it logs only
  a warning that the message was withheld, and both now say so. The `APP_BASE_URL` comment in
  `.env.example` now says it builds every link in account emails, deletion and security notices
  included.

  No product behavior changes.

## [16.4.3] - 2026-12-08

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#657)

## [16.4.2] - 2026-12-08

### Changed

- Contributor docs: the private-upload lifecycle research note, the `RemoveUserAsync` summary and
  the PostgreSQL User-removal test summary now describe the whole User-delete fence (#640). They
  said a User with no Driver grant always passes it. The fence also refuses the account while a
  publication admission on the User's grants is unfinished, or while an unfinished publication
  release names the User, so a User with no grant can still be refused.

  No product behavior changes.

## [16.4.1] - 2026-12-07

### Changed

- Contributor docs: the agent definitions and `AGENTS.md` drop text written for older models and
  correct facts the code no longer matches. `dotnet-api` now says C# 14 (the .NET 10 default), not
  C# 13; `postgres-specialist` names the subsession JSON columns' real table,
  `RaceEvidenceSubsessions`; `code-reviewer` expects frontend tests beside the component as
  `*.test.ts(x)`, where the repository keeps them, not in a `__tests__/` folder; and the Lint
  paragraph in `AGENTS.md` lists all six required checks, adding `Driver Privacy Contract`. Five
  agents lose an "enforce without deviation" line, and dated incident stories give way to the rules
  they produced.

  No product behavior changes.

## [16.4.0] - 2026-12-07

### Added

- An Admin can start an account deletion for a User who asked by email from the account's address
  (#635). On the Admin page's Users tab, **Delete account** asks for a reason, which is required
  and recorded with the Admin who started it. From there the request is exactly a self-service
  one: the only Admin account is refused, the account enters Pending Deletion for 7 days, every
  session is signed out, and the User is emailed the same link that cancels it. Starting one for an
  account already pending changes nothing, and the page says no new email was sent. The new route
  is `POST api/admin/users/{userId}/deletion`.
- A **Pending Deletions** tab on the Admin page lists every account in Pending Deletion, soonest due
  first: its due date, whether the User or an Admin started it (with the Admin and their reason),
  and whether the cleanup has started removing it or is stuck on it, with when and why. The new
  route is `GET api/admin/pending-deletions`. Both new routes are Admin-only.

### Changed

- The Privacy Policy says an email request from the account's address starts the same deletion,
  including the email with the link that cancels it.

### Fixed

- The notifications bell's accessible name now includes its alert count ("Notifications, 2
  alerts") whenever the badge shows one. Before, a screen reader announced only "Notifications",
  which didn't match the visible count.

## [16.3.5] - 2026-12-07

### Changed

- Contributor docs: `AGENTS.md` no longer says a Claude agent whose `tools:` list has no
  file-writing tool becomes `sandbox_mode = "read-only"` in its Codex copy. The shared
  `sync-agents.mjs` stopped writing that line (jwh3times/skills#145), since Codex runs a subagent
  in its parent's sandbox and ignores the key; such an agent is told in its `developer_instructions`
  that it only reads, which is advice, not enforcement.

  No product behavior changes.

## [16.3.4] - 2026-12-07

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#647)

## [16.3.3] - 2026-12-07

### Changed

- chore: Bump the `nuget-minor-patch` group with 2 updates (#652)

## [16.3.2] - 2026-12-07

### Changed

- chore(deps-dev): Bump the `npm-minor-patch` group in `/web` with 6 updates (#651)

## [16.3.1] - 2026-12-07

### Changed

- chore: Bump `actions/setup-node` from `7.1.0` to `7.2.0` in the actions-minor-and-patch group (#650)

## [16.3.0] - 2026-12-07

### Added

- An account linked to a Driver can now delete itself from Settings → Delete account (#634); it was
  refused before. Its Driver data stops being used the moment deletion is requested: nothing reads
  it, writes a new copy of it or grants new access to it. The account's Driver grants are left as
  they are for the 7 days, so cancelling the deletion gives Driver access back exactly as it was.
- When the 7 days end, the 30-minute cleanup first records the deletion in the independent
  enforcement journal, then closes every Driver association the account has ever had, and removes the
  account once any writer still working on its data has finished. The deletion counts from the end
  of the 7 days however late the cleanup gets to it, so the account's own Driver data is erased
  within 7 days of that, at most 14 days from the request.
- If the journal can't record the deletion, the request stays in Pending Deletion, is marked stuck
  with the reason, and is retried on every pass. It is handed back, so its owner can still cancel
  it, only when the journal confirms it recorded nothing; a write that may have landed keeps the
  deletion going.

### Changed

- The privacy acceptance matrix's COPY-04 row now says that Driver-data access stops at the request,
  that the 7 days are a window for cancelling in which nothing is processed (not the dormant grace),
  and that owned live data is erased within 7 days of the window ending, at most 14 days from the
  request, and backup copies within 14 days of it.
- Only one cleanup pass works through due account deletions at a time, so two hosts running side by
  side during a deploy never act on the same request.

## [16.2.2] - 2026-12-06

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#646)

## [16.2.1] - 2026-12-06

### Changed

- Contributor docs: the react-frontend agent's testing rules and `web/README.md` say when a visual
  baseline needs refreshing. A branch that changes the text or layout of a page the screenshot tests
  capture (home, login, terms, privacy) refreshes that page's baseline on the branch before its PR
  is ready; otherwise the `Playwright E2E` check goes red, as it did on #632 and #644.

  No product behavior changes.

## [16.2.0] - 2026-12-06

### Added

- A deletion request now emails the account's owner (#633). The email gives the date the account
  will be deleted and a **Keep my account** link that works for the whole 7 days. The link opens the
  new `/cancel-deletion` page, which only cancels when the reader presses **Keep my account**, so a
  mail system that opens links to scan them cannot undo a deletion. The page then says whether the
  deletion was cancelled, had already been cancelled, is already being carried out, or the link has
  expired or can't cancel anything.
- Cancelling a deletion, by the link or by signing in, sends one email confirming the account is
  staying. A second click on the link sends no second email.
- The link works only for the deletion request it was sent for and only for that account. A password
  reset ends it, and the email says so; signing in with the new password still offers to cancel.
  The new route is `POST api/auth/cancel-deletion-link`. It needs no sign-in, falls under the
  sign-in rate limit, and reveals a request's state only to a link whose token checks out.

### Changed

- The Privacy Policy and the Settings deletion text say that we email a link that cancels the
  deletion, alongside cancelling by signing in.
- The accessibility audit covers every state of the new cancel-link page.

## [16.1.1] - 2026-12-06

### Changed

- Contributor docs: the react-frontend agent's testing rules and `web/README.md` record two lessons
  from the self-service account deletion work (#632).
  - A new test that references an `api` method directly trips Oxlint's `unbound-method` rule, which
    is switched off only for a fixed list of older test files. The test spies on the method with a
    typed `vi.spyOn` in `beforeEach` instead of joining that list.
  - The visual-baseline refresh dispatch rewrites only a baseline that fails the 2% comparison, so a
    smaller deliberate change, such as a footer date, leaves the committed image as it was.
  - The accessibility audit's description now includes the account deletion dialog and the Pending
    Deletion sign-in.

  No product behavior changes.

## [16.1.0] - 2026-12-06

### Added

- A User can delete their own account from Settings → Delete account (#632). The dialog says what is
  deleted, what is kept and how long the account stays recoverable, and asks for the current
  password and the account's email typed out. A wrong password, a mismatched email and the only
  Admin account are each refused with their own message. An account linked to a Driver is refused
  for now and pointed to the Privacy Policy's email route.
- A deletion request puts the account into **Pending Deletion** for 7 days. Every session is signed
  out at once, refresh is refused and no new access token is issued. Signing in with the right
  password during those 7 days offers only **Cancel deletion**, which signs the User back in and
  restores the account; it never starts a session otherwise. The server answers that sign-in with
  `409 ACCOUNT_PENDING_DELETION` only after the password is checked, so it reveals nothing about
  whether an account exists. The new routes are `POST api/auth/request-deletion` and
  `POST api/auth/cancel-deletion`.
- The 30-minute cleanup removes each account whose 7 days have passed, one account at a time, and
  the email address can then register again. A removal the database refuses is marked stuck and
  retried on the next pass. The `AccountDeletionRequests` table records each request (migration
  `AddAccountDeletionRequests`).

### Changed

- The Privacy Policy describes self-service deletion: where to find it, the 7-day window in which
  signing in offers only cancellation, and that the address can register again afterwards. Email
  remains available as a fallback.

## [16.0.74] - 2026-12-05

### Changed

- The cleanup's removal of a deleted User's own data is now one operation (#631): their scoped
  Driver references and private Follows, legacy Uploaded Laps, private upload copies and the User
  row with its account records. The cleanup runs it for every User whose `DeleteUser` has completed,
  as before, and it can also remove a single User who holds no Driver grant, which account deletion
  (#593) will need. What the cleanup removes and keeps is unchanged: grant, lifecycle and journal
  records stay, the proof receipt stays with its authority blanked, and race results are untouched.
- ADR 0010 records the decision for Drivers without an account (#593). Such a Driver can ask for a
  **Field Exclusion**, which leaves their Race Laps out of every Field while their retained official
  evidence stays. Adding one needs no proof; lifting one needs a Verified Identity. Anonymisation and
  erasure were considered and rejected in its place. `CONTEXT.md` adds the terms Field Exclusion and
  Pending Deletion. Nothing is built for either yet.

## [16.0.73] - 2026-12-05

### Changed

- The docs refresh now updates the frontend docs that list the `web/src/utils/` helpers when a
  helper is added, renamed or removed (#629). Before, it updated them only for contexts, components
  and services. The Doc map in `docs/agents/docs.md` now sends such a change to the `web/README.md`
  project structure and to the `react-frontend` agent sections that name helpers. The app is
  unchanged.

## [16.0.72] - 2026-12-04

### Changed

- Pages format a Percentile Rank through the shared `percentileLabel` helper instead of inline
  (#618): the Percentile Car page's headline and stat grid, and the Percentile Rank on the
  Recommendations page. An Expected Percentile, which is not a Percentile Rank, now has its own
  `expectedPercentileLabel`, used on the Recommendations and Strategy pages. Every page shows the
  same text as before; win percentages keep their own formatting.

## [16.0.71] - 2026-12-04

### Fixed

- An uploaded `.ibt` recording whose lap counter falls back and climbs again is no longer refused
  with `400` (#624). In real recordings iRacing's `LapCompleted` count drops and rises over laps
  already counted: a one-sample reset to the pits, the swings after the checkered flag, a lap
  counted on pit road and then taken back. Each climb recorded the same lap number again. A lap now
  completes only when the count passes the highest lap already completed in its Sim Session, so
  each lap is read once; across 386 real recordings, none is refused (56 were).
- Each lap read from an `.ibt` recording now carries its own lap time, not the previous lap's
  (#626). iRacing posts a lap's time 2 to 144 samples after the lap completes, never on the same
  sample, so the parser was reading the time one lap late and losing the last lap's time. A lap's
  time is now the next time iRacing posts after it completes; a lap that never gets one is kept as
  an untimed, invalid lap. Telemetry uploads are still turned away in every environment, so no
  stored lap carries the shifted times.

## [16.0.70] - 2026-12-04

### Changed

- chore(deps-dev): Bump `oxlint` from `1.95.0` to `1.96.0` in `/web` in the npm-minor-patch group (#621)

## [16.0.69] - 2026-12-04

### Changed

- chore: Bump the `nuget-minor-patch` group with 1 update (#622)

## [16.0.68] - 2026-12-04

### Added

- `AGENTS.md` says how the Microsoft Testing Platform runner combines test filters: repeating
  `--filter-class` runs every class named, but adding `--filter-method` keeps only the tests that
  match a class and the method pattern too, so a method outside the named classes ends
  `Zero tests ran` (exit code 8) and needs a run of its own. No product behavior changes.

## [16.0.67] - 2026-12-04

### Changed

- The uploaded-lap filter on percentile calculations offers Practice, Qualifying and Race only.
  `TimeTrial` and `LoneQualify` are retired in place, as `docs/adr/0009-retired-upload-session-types-stay-in-policy-v1.md`
  decided: a request that names either is refused with `400`, while their stored numbers and
  existing percentile selection keys stay valid, and the selection policy stays at version 1.

### Fixed

- An uploaded `.ibt` lap is now typed by the Sim Session it was driven in, not by the event (#193).
  The type comes from the session the recording's `SessionNum` channel names in its session info:
  practice and lone practice are Practice, open and lone qualifying are Qualifying, a race is
  Race, and anything else, or a recording with no session data, is Unknown. A qualifying run
  driven at a race event no longer counts as a Race lap, and the event's `EventType` is no longer
  read or stored.
- A recording that spans several Sim Sessions, such as practice, qualifying and the race of one
  event, is stored as one private upload per Sim Session in a single step, so each set of laps
  carries its own type. Uploading the same recording again stores nothing new. A new
  `SimSessionNumber` column on private uploads is part of each upload's identity and cannot change
  once stored; the migration that adds it is forward-only.

## [16.0.66] - 2026-12-03

### Changed

- The Vite dev server is pinned to port `5173` and `npm run preview` to `4173`, both with `strictPort`, so a port another local project already holds makes Vite fail at start instead of moving to the next free port, which the API's Development-only `ViteDev` CORS origin would reject. The **Ports** table in `README.md` now lists the preview port and the two synthetic browser/privacy test hosts (`8185`, `8186`), and describes the local host ports as this project's slot in a shared allocation, with new local ports taken from the block `41000`–`41099`.

## [16.0.65] - 2026-12-03

### Added

- `docs/adr/0009-retired-upload-session-types-stay-in-policy-v1.md` records the decision to retire the Uploaded Lap types `TimeTrial` and `LoneQualify` in place instead of moving to version 2 of the percentile selection policy. Real `.ibt` captures showed that an Uploaded Lap's type must be the Sim Session Type it was driven in (Practice, Qualifying or Race), so neither value will be produced. Both keep their enum numbers and their place in version 1's reviewed mask, because a version-2 policy would invalidate every stored reading to remove two values no stored row has ever carried. The code change that applies it follows under #193.

### Changed

- `CONTEXT.md` adds time attack to the **Event Type** list. It no longer says a **Sim Session**'s race segment is number 0 with earlier segments counting down from -1: that numbering differs between iRacing's results and recorded telemetry.

## [16.0.64] - 2026-12-02

### Changed

- chore: Bump the `nuget-minor-patch` group with 1 update (#617)

## [16.0.63] - 2026-12-02

### Fixed

- Frontend docs and the frontend agent guide name the percentile helpers `web/src/utils/percentile.ts`
  actually exports, `topShareLabel` and `percentileLabel`, instead of the retired `toTopPercent` and
  `topPercentLabel` (#614). They now say `PercentileBadge` takes the API's server-computed
  `topSharePercent` and shows it with no conversion, rather than converting a raw percentile rank.
  The `web/AGENTS.md` Utilities list gains `fieldSizeMessage` and no longer groups `PercentileBadge`
  with the charts that render nothing below their minimum data points. No product behavior changes.

## [16.0.62] - 2026-12-02

### Fixed

- Lap times whose seconds round up to a whole minute now carry into the minutes (#612). A time
  such as 59.9999 s showed as `0:60.000` and now shows `1:00.000`, wherever the app formats lap
  times: series, catalog, driver, telemetry and comparison pages. Every other lap time displays
  exactly as before, including how half-millisecond values round. The shared formatter now has its
  own colocated test.

## [16.0.61] - 2026-12-01

### Fixed

- Frontend README: the accessibility-audit description now says `web/e2e/a11y.spec.ts` audits 7
  public pages, not 5 (#610). Both the **Accessibility audits** paragraph and the `e2e/`
  file-structure listing match the spec's `PUBLIC_PAGES` and `AUTHED_PAGES` lists (7 public, 7
  authenticated). The `e2e/` listing also gains the tracked files it was missing
  (`helpers/mail.ts`, `a11y-gated.spec.ts`, `account-reauth.spec.ts`), and the shared a11y helper's
  description names `gotoAndSettle()`. No product behavior changes.

## [16.0.60] - 2026-12-01

### Removed

- Frontend tests: the local `web/src/test/jest-dom-matchers.d.ts` type shim is gone (#606). The
  Vitest setup now imports `@testing-library/jest-dom/vitest`, the entry point through which
  jest-dom 8.0.0 supplies its own Vitest 5 matcher types, so `toBeInTheDocument` and the other
  matchers type-check without a local declaration. The react-frontend agent's note about the shim
  is removed with it. No product behavior changes.

## [16.0.59] - 2026-12-01

### Changed

- chore: Bump the `nuget-minor-patch` group with 1 update (#608)

## [16.0.58] - 2026-12-01

### Changed

- Contributor docs: the react-frontend agent's testing rules now name three places where jsdom
  reads a page differently from a user, learned from the home-page tests in #598.
  - A container's `textContent` runs neighbouring elements together, so a word-boundary absence
    check over a container can pass while the word is on screen. Absence is asserted element by
    element with `queryAllByText`.
  - jsdom applies no `text-transform`, so where displayed casing matters the test asserts the
    class as well as the text.
  - jsdom doesn't name a `<figure>` from its `<figcaption>`, so the figure takes
    `aria-labelledby`.

  No product behavior changes.

## [16.0.57] - 2026-12-01

### Fixed

- The public home page no longer claims things the app doesn't do today (#598).
  - The hero timing board is captioned as an illustration, with no live indicator. It shows the
    Field Positions around the User's (P190 to P194, the User at P192 of 4,820) without naming other
    Drivers, and its footer gives the User's Top Share rather than a "standing".
  - The "laps ingested / day", "active series" and license-class stats are removed.
  - The hero copy says live iRacing data isn't connected yet, and that today a visitor can browse
    the series catalog or sign in and opt into the synthetic preview. It no longer promises
    real-time or per-corner analysis.
  - The three feature cards carry a "With live data" tag and describe Percentile Rank, Top Share
    and Recommendation Rank in the project's domain terms. The telemetry card no longer mentions
    syncing from iRacing.
  - The header nav keeps only "Series", now a link to the series catalog. The "How it works" and
    "Pricing" labels, which led nowhere, are removed.
  - The closing band reads "Free. Create an account to get started." It no longer suggests that
    only the Standard tier is free.

## [16.0.56] - 2026-11-30

### Fixed

- Contributor docs: two stale agent-doc claims are corrected (#604).
  - The board guide now says `gh project item-list` lowercases only the first character of each
    field name, built-in fields included (`status`, `linked pull requests`), instead of claiming
    built-in fields come back camelCase.
  - The react-frontend agent and the header of `web/src/test/jest-dom-matchers.d.ts` no longer say
    the jest-dom Vitest 5 fix is unreleased. jest-dom 8.0.0 ships it, but only through the
    `@testing-library/jest-dom/vitest` entry point, which the test setup does not import, so the
    shim is still needed. The header gives the steps to retire it. No product behavior changes.

## [16.0.55] - 2026-11-30

### Changed

- chore(deps): Bump the `npm-minor-patch` group in `/web` with 9 updates (#600)

## [16.0.54] - 2026-11-30

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#599)

## [16.0.53] - 2026-11-30

### Changed

- With live data on and the Demo preview off, the app now shows only the Series, Schedule, Car and
  Track catalog. Standings, race detail, leaderboards, Rivals, compare, percentile, analytics and
  the other Driver pages are hidden from navigation, and a direct link shows the "coming soon" page
  instead of an error. The server already refused those routes outside Demo; they stay refused
  because their responses carry other Drivers' iRacing Customer IDs, which iRacing allows to be
  shown only with that Driver's consent. Series cards and the Dashboard and Profile series lists
  link to the series schedule instead of Race Week detail in that mode. The Demo preview is
  unchanged.
- The race-pace card and the "(you)" row on race detail now follow the Driver the server resolves
  for you, not the Customer ID saved on your profile.

### Removed

- The percentile page no longer offers a manual iRacing Customer ID lookup, and
  `GET /api/series/{seriesId}/weeks/{raceWeekIndex}/cars/{carId}/percentile` and
  `GET /api/subsessions/{id}/laps` no longer take a `customerId` query parameter. Both always
  answer for your own Driver, so neither can be pointed at another Driver.

## [16.0.52] - 2026-11-29

### Changed

- The series list no longer reports an exact count of the Drivers racing each series this week,
  except in the synthetic Demo preview. Outside Demo, `GET /api/series` returns `driverCount: null`
  (not zero) for every series, and the series cards show no Driver count. The Car count is
  unchanged. An exact Driver count is a grouped figure that the accepted Driver ownership design
  releases only after review, and this public route is reachable without signing in, so it stays
  withheld once live data exists.

## [16.0.51] - 2026-11-29

### Fixed

- The Privacy Policy now describes what the app does today. It no longer says that other drivers'
  names and customer IDs are shown publicly, that ApexRacers requests driver statistics from iRacing
  by customer ID, or that uploaded telemetry keeps per-lap weather. It now says that no real
  driver's data is collected or shown, that race results, standings and comparisons are a labelled
  synthetic preview, that telemetry uploads are turned away unread, and that a linked customer ID
  is an unverified label that unlocks nothing. The browser-storage section now lists every entry the
  app keeps, including the alerts setting and the two entries behind the driver-permission
  withdrawal controls.
- The home page no longer suggests that entering a customer ID unlocks anything.

## [16.0.50] - 2026-11-29

### Changed

- The project guides, README, features page and research notes now describe real iRacing data
  collection as closed. The ingestion worker and the API's on-demand fetches stop before any iRacing
  call, and turning on `iracing-live` makes the legacy Driver pages report that they are
  unavailable. They no longer present ingestion, live fetching or account deletion as working.
- The README's iRacing credential instructions point to iRacing's OAuth client registration page,
  which currently says new client IDs are paused, instead of telling readers to contact iRacing
  support. They also note that the API uses the same credentials as the worker.
- The two dated iRacing terms notes record that the October 2026 Terms of Use no longer offer a
  written-consent route for derivative or commercial use of iRacing data. No behavior changes.

## [16.0.49] - 2026-11-28

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#589)

## [16.0.48] - 2026-11-28

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#587)

## [16.0.47] - 2026-11-28

### Changed

- The forwarded-header trust documentation now records how a request that wakes the API from zero
  replicas is attributed. The platform delivers it through an internal hop, so it is logged and
  rate-limited as that hop rather than as its client. A forged `X-Forwarded-For` is still ignored on
  that path, and the HTTPS scheme still survives it. The deployment guidance now requires the
  forged-address check to include a request sent while the app is at zero replicas. No behavior
  changes.

## [16.0.46] - 2026-11-27

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#584)

## [16.0.45] - 2026-11-27

### Changed

- chore(deps-dev): Bump `oxlint` from `1.94.0` to `1.95.0` in `/web` in the npm-minor-patch group (#585)

## [16.0.44] - 2026-11-27

### Changed

- chore: Bump the `nuget-minor-patch` group with 1 update (#586)

## [16.0.43] - 2026-11-26

### Changed

- Merge pull request #583 from jwh3times/dependabot/nuget/nuget-minor-patch-0a02612d49 (#583)

## [16.0.42] - 2026-11-25

### Changed

- Contributor docs: three gaps left by the move to changelog fragments are closed (#545).
  - The merging guide no longer says the `[skip ci]` release commit runs no workflow. No workflow in `.github/workflows/` runs on it, so nothing deploys it, but GitHub's CodeQL default setup still scans it.
  - The penetration-tester agent's CI/CD supply-chain checks now cover the release GitHub App, the one credential that can push to `main` past the ruleset, with a grep test for misuse.
  - The doc map now says to update the code-reviewer and penetration-tester agents when a workflow gains a privileged credential or a ruleset bypass, and `CONTRIBUTING.md` when the changelog scheme changes.

## [16.0.41] - 2026-11-25

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#581)

## [16.0.40] - 2026-11-25

### Fixed

- Backend tests: a test run no longer fails every PostgreSQL test at once when removing the shared test container takes too long (#568). Each test in the collection creates its own database, and a full run used to leave about 660 of them (about 9 GB) in the container. Removing it at the end took 4–55 seconds on CI, once 89, and twice outlasted Docker's 100-second request limit. The collection fixture then reported a cleanup failure, xUnit failed all 666 tests although every one had passed, and the deploys were skipped. A finished test's databases are now dropped before the next test starts, so the container holds about one database and comes down in seconds. The merging guide describes the failure's signature for CI triage.

## [16.0.39] - 2026-11-25

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#579)

## [16.0.38] - 2026-11-24

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#578)

## [16.0.37] - 2026-11-24

### Changed

- Landing a pull request now waits for the production deploy that its merge starts (`deploy.yml`)
  and reports its outcome, alongside the release tag. The agent docs map also lists
  `.github/dependabot.yml`, so its update groups and held majors stay in step with
  `docs/agents/dependabot.md`. No product behavior changes.

## [16.0.36] - 2026-11-24

### Changed

- Dependabot no longer opens major-version PRs for `Npgsql.OpenTelemetry` or the local `postgres`
  image. `Npgsql.OpenTelemetry` 11 brings the Npgsql 11 driver, which the 10.x Npgsql EF Core
  provider cannot run against, so its major now waits with the provider's for the .NET 11
  migration. The `docker-compose.yml` PostgreSQL image stays on production's major 18 until the
  production database move chooses the next one; a new major also refuses the existing local data
  volume. `Npgsql.OpenTelemetry` minor and patch updates still arrive. `docs/agents/dependabot.md`
  describes both holds. No product behavior changes.

## [16.0.35] - 2026-11-24

### Changed

- chore: Bump `Azure.Storage.Blobs` and 3 others (#562)

## [16.0.34] - 2026-11-24

### Changed

- chore(deps): Bump the `npm-minor-patch` group across 1 directory with 5 updates (#575)

## [16.0.33] - 2026-11-24

### Changed

- chore(deps-dev): Bump `@testing-library/jest-dom` from `7.0.1` to `8.0.0` in `/web` in the testing-library group across 1 directory (#559)

## [16.0.32] - 2026-11-24

### Changed

- chore: Bump `actions/create-github-app-token` from `3.3.0` to `3.4.0` in the actions-minor-and-patch group across 1 directory (#558)

## [16.0.31] - 2026-11-24

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#574)

## [16.0.30] - 2026-11-23

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#573)

## [16.0.29] - 2026-11-23

### Changed

- docs(agents): add the test-proof settings and the Due board field (#572)

## [16.0.28] - 2026-11-23

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#571)

## [16.0.27] - 2026-11-23

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#570)

## [16.0.26] - 2026-11-23

### Changed

- Every Claude Code agent definition in `.claude/agents/` now sets `model: inherit`, so a subagent
  runs on the model of the session that launched it instead of a pinned Sonnet or Opus. The Codex
  mirrors are unchanged, because the generator drops `model:`. No product behavior changes.

## [16.0.25] - 2026-11-23

### Added

- `docs/agents/guard.md` holds this repository's own rules for the shared guard hook
  (`scripts/guard.mjs`), on top of the rules it applies everywhere. It denies
  `docker compose down -v` (which deletes the seeded Postgres volume), `npx skills update`, a local
  Playwright `--update-snapshots` run (directly or through the `test:e2e` npm scripts) and running
  `scripts/deploy-ingestion.mjs` by hand. It asks before stopping the Compose stack or removing or
  pruning Docker volumes, and protects `private/`, `.env`, `*.secrets.json`,
  `.claude/settings.local.json` and `docker-compose.override.yml`. The docs map lists the new file.
  No product behavior changes.

## [16.0.24] - 2026-11-23

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#566)

## [16.0.23] - 2026-11-23

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#565)

## [16.0.22] - 2026-11-23

### Changed

- The `postgres-specialist` agent definition no longer names the production PostgreSQL Flexible
  Server or its Azure region. It says production runs on Azure Database for PostgreSQL Flexible
  Server and points to the private companion's deployment runbook for the name and region. The
  Codex mirror is regenerated to match.

## [16.0.21] - 2026-11-22

### Changed

- Take the latest shared skills and scripts from `jwh3times/skills` (#557)

## [16.0.20] - 2026-11-22

### Changed

- `THIRD_PARTY_NOTICES.md` points at the `shared-skills` block in `AGENTS.md` for the skills that
  come from `jwh3times/skills` instead of listing them by hand, a list that had dropped `land` and
  `dependabot`. The attribution and license notices are unchanged.
- `docs/agents/ship.md` says that CI builds the SPA on every PR too, in `Driver Privacy Contract`
  and `E2E`, not only at deploy time.

## [16.0.19] - 2026-11-22

### Changed

- The Doc map and `docs/README.md` point at the `shared-skills` block in `AGENTS.md` for the
  installed `jwh3times/skills` skills instead of listing them by hand, a list that had dropped
  `land` and `dependabot`.

## [16.0.18] - 2026-11-22

### Added

- `docs/agents/dependabot.md`, the settings the `dependabot` skill reads when it reviews a
  Dependabot pull request here: its review label, the installs CI runs, where each dependency is
  pinned, the stack facts a verdict must not get wrong (no PR job builds a Docker image), and the
  gates for an image bump, a PostgreSQL major, a .NET major and a build-critical npm major.

## [16.0.17] - 2026-11-22

### Changed

- Take the latest shared skills and scripts from jwh3times/skills (#553)

## [16.0.16] - 2026-11-21

### Changed

- Take the latest shared skills and scripts from jwh3times/skills (#552)

## [16.0.15] - 2026-11-21

### Changed

- Take the latest shared skills and scripts from jwh3times/skills (#551)

## [16.0.14] - 2026-11-21

### Changed

- Take the latest shared skills and scripts from jwh3times/skills (#550)

## [16.0.13] - 2026-11-21

### Changed

- Take the latest shared skills and scripts from jwh3times/skills (#549)

## [16.0.12] - 2026-11-21

### Changed

- Take the latest shared skills and scripts from jwh3times/skills (#548)

## [16.0.11] - 2026-11-21

### Changed

- chore: Bump the nuget-minor-patch group with 1 update (#547)

## [16.0.10] - 2026-11-20

### Changed

- chore(deps-dev): Bump the npm-minor-patch group across 1 directory with 4 updates (#546)

## [16.0.9] - 2026-11-20

### Changed

- **The changelog moves from `per-merge` to `stamp-on-tag`** (ADR 0008). A branch no longer
  predicts the version its merge will mint: `/ship` writes its entries to its own
  `changelog.d/<branch-slug>.md` fragment and never edits `CHANGELOG.md`. After each merge to
  `main`, `Version` runs the new `scripts/stamp-changelog.mjs`, which turns every untagged merge's
  fragments (or, with none, its PR title) into a dated section with its compare link, pushes one
  `chore(release): v<x.y.z> [skip ci]` commit through the release GitHub App the main ruleset lets
  bypass it, tags each merge commit, and creates its GitHub Release from that section. Open PRs now
  merge in any order without renumbering, and Dependabot merges get their own section instead of
  rolling into the next one. No product behavior changes.
- **The required `Verify changelog version` check keeps its name** but now verifies the branch's
  fragments, and fails a branch that edits a released section, adds a `## [Unreleased]` entry or
  changes a fragment already on `main`. Dependabot PRs pass it without the old author exemption.
- The shared skills are reinstalled from `jwh3times/skills` with `stamp-on-tag` support, and the
  canonical scripts the repository carries are refreshed.

## [16.0.8] - 2026-11-18

### Changed

- Agent docs: `docs/agents/merging.md` has a new section, "A red check no branch caused", with three rules. First, a check that goes red on every open PR at once, usually from a new third-party advisory, still blocks. Merging past it needs a maintainer waiver for each PR, recorded as a PR comment, and an issue tracking the advisory. Second, check whether the advisory was withdrawn before pinning or overriding the dependency. Third, Security Audit doesn't run on a push to `main`, so showing the audit is green there after a merge means starting it by hand. No product behavior changes.

## [16.0.7] - 2026-11-18

### Changed

- Agent config: the checked-in Claude Code settings now also allow 18 read-only Azure CLI queries without a permission prompt. They cover Application Insights component and quota reads, storage account, container and blob-service property reads, role assignment and definition lists, and PostgreSQL flexible server, web app, App Service plan, signed-in user, Log Analytics workspace, container registry, Container Apps environment, SSL certificate list, Key Vault and resource provider reads. Commands that print secret values (`az webapp config appsettings list`, `az keyvault secret show`), `az rest` and every update still prompt. No product behavior changes.

## [16.0.6] - 2026-11-18

### Changed

- Agent config: the checked-in Claude Code settings now allow 21 frequent, read-only commands without a permission prompt. They are `git fetch`; project board, label and secret-name reads and `gh run watch`; Azure Container App, monitor-metric, log and account reads; the `tsc --noEmit`, `oxlint .` and `prettier --check` checks; `docker info`; and the Context7 and Microsoft Learn docs lookups. Commands that change state, push, or run arbitrary code still prompt. No product behavior changes.

## [16.0.5] - 2026-11-17

### Changed

- Agent and contributor docs: two new guides, `docs/agents/verification.md` and `docs/agents/merging.md`. The first covers how to prove that a change or claim is true: a green gate must be able to go red, and a new test must fail without its fix. The second covers going from an open PR to a finished merge: the branch ruleset, watching CI by commit SHA, PRs blocked while every check is green, CodeQL findings, changelog renumbering, the release-impact precedent, Dependabot PRs and security advisories. The project guide gains a "Prove it, don't assume it" ground rule. The board guide gains a Board mechanics section, and the workspace guide gains worktree and local-run notes. The specialist agents gain lessons on production verification, CodeQL-safe naming, PostgreSQL test-fixture databases, table-rename migrations, and running the frontend build and E2E suite locally. `docs/README.md` lists the two new guides. The `web/README.md` E2E section now says what a full local run needs beyond `docker compose up -d`: a rebuilt API image, a `--ci --demo` seed, the `iracing-demo` flag and `E2E_DEMO=1`. No product behavior changes.

## [16.0.4] - 2026-11-16

### Changed

- Hosting docs: the API Container App scales between zero and one replica again. It runs a replica only while there is traffic, which cuts hosting cost. After an idle spell, the first request waits for a cold start of about 20 seconds. The deployment guidance explains what kept it awake on day one (an uptime monitor, not internet scanners) and how to monitor it without defeating scale-to-zero.
- Bumped `Scalar.AspNetCore` from 2.21.0 to 3.0.0 (Development-only API reference page; Dependabot, released as v16.0.3). Bumped `Testcontainers.Azurite`, `Testcontainers.PostgreSql` and `Testcontainers.XunitV3` from 4.16.0 to 4.17.0 (Dependabot, released as v16.0.2). In `web/`, bumped `@testing-library/user-event` 14.6.9 → 14.6.10, `jsdom` 31.0.0 → 31.0.1, `oxlint-tsgolint` 7.0.2006 → 7.0.2007, `prettier` 3.9.10 → 3.10.1 and `vite` 8.3.7 → 8.3.8 (Dependabot, released as v16.0.1).

## [16.0.0] - 2026-11-16

### Changed

- **Breaking (operators):** the API now persists its ASP.NET Core Data Protection key ring in the database (`identity.DataProtectionKeys`, added by an additive migration), so email-confirmation and password-reset links survive restarts and redeploys. Previously every restart invalidated outstanding links. A host that reads Key Vault (`AZURE_KEY_VAULT_URL`) must now also set `DATA_PROTECTION_KEY_ID`, a versionless Key Vault key identifier whose key wraps the stored ring, and grant the API identity wrap/unwrap on it; without it, or with a value that is not an absolute `https` URL, the API refuses to start. Local Compose and CI read no Key Vault and are unaffected (#527).
- **Breaking (operators):** deploys publish both images to the GitHub Container Registry and update the API as an Azure Container App running a single small replica (exactly one: the API migrates on start, and a public hostname's scanner traffic would keep a scale-to-zero app awake at the higher active rate), replacing App Service and the Azure container registry to cut hosting cost. The deploy workflow now reads the `API_CONTAINER_APP_NAME` secret and no longer reads `API_APP_NAME` or `REGISTRY_LOGIN_SERVER`. The packages must be public, with Actions write access, for the Container Apps to pull them (#527).
- Production telemetry is exported in process to Application Insights. App logs always export; request, outgoing-HTTP and database spans export only while the `Microsoft.AspNetCore`, `System.Net.Http` or `Npgsql` log category is raised to `Debug` (raising `Default` turns on none of them), and health probes are never exported (#527).

## [15.2.0] - 2026-11-14

### Added

- Week Detail: each car now shows the world-record lap at that week's track (`WR`) and the gap from the Field's fastest lap to it (`Δ WR`), for every visitor. Both show `—` when no record is available. A failed record lookup blanks that car and the cars after it instead of failing the page. Week Detail still serves only the Demo surface (#274).

### Changed

- Bumped `Scalar.AspNetCore` from 2.20.0 to 2.21.0 (Dependabot, released as v15.1.69) and `@testing-library/user-event` from 14.6.8 to 14.6.9 in `web/` (Dependabot, released as v15.1.70).

## [15.1.68] - 2026-11-13

### Changed

- Privacy Policy: section 6 now discloses the pseudonymous records ApexRacers keeps so that an account deletion, a withdrawal, an unlink or a proof revocation stays in force, and so a later withdrawal covers data already released. It says what they hold (account and customer IDs, the kind of action and its time, internal references, and for a release a checksum of what was sent; never a name, email, lap or statistic), that each record is encrypted, who can read them, and that they are kept in write-once storage for at least 10 years. The deletion paragraph no longer reads as though the linked customer ID leaves every store (#495).

## [15.1.67] - 2026-11-12

### Changed

- Contributor workflow: `/what-next` puts an active handoff first: when `handoff_map.json` names one for this repository, the report leads with it and recommends `/lets-go`, and one whose document has not reached this machine is shown as pending. It still changes nothing, and a machine without the handoffs config skips the check.

## [15.1.66] - 2026-11-12

### Added

- Contributor workflow: `/what-next`, a shared skill from `jwh3times/skills`, reports what to work on next. It reads the open issues, open PRs and the board, and ranks the work by the board's `Priority` and then its manual order, per the new `Priority order` setting in `docs/agents/issue-tracker.md`. It names one item and the command that takes it, and changes nothing on GitHub. The development flow's routing points at it when nothing is chosen yet.

## [15.1.65] - 2026-11-12

### Changed

- Bumped `@vitejs/plugin-react` from 6.2.1 to 6.3.0, `oxlint` from 1.92.0 to 1.93.0 and `vite` from 8.3.6 to 8.3.7 in `web/` (Dependabot, released as v15.1.64).
- `coverage.runsettings`: the comment on the controllers exclusion now points at `src/AGENTS.md`, where the rule that controllers only bind inputs and return results has lived since v15.1.59.

## [15.1.63] - 2026-11-12

### Changed

- Bumped the ASP.NET Core, EF Core (including the SQLite provider) and `Microsoft.Extensions.*` packages from 10.0.14 to 10.0.15, and `Scalar.AspNetCore` from 2.19.0 to 2.20.0 (Dependabot, released as v15.1.62).

### Fixed

- Driver Privacy Contract: two built-SPA privacy cases no longer fail intermittently with `clock.pauseAt: Cannot fast-forward to the past`. The spec installed Playwright's fake clock from the driver process's time and then paused it at a time read in the test process; a real-time clock sync in between could move the page past that target. The cases now install and pause from one time read, with the pause one second ahead. What the cases assert is unchanged (#514).

## [15.1.61] - 2026-11-11

### Added

- Contributor tooling: the repository now checks in a shared set of MCP servers (`.mcp.json`) for coding agents: Context7 for current library docs, Microsoft Learn for official .NET, EF Core and Azure docs, and Playwright MCP (pinned to 0.0.85, run `--isolated`) for driving the running app in a browser. Claude Code asks each contributor to approve them once. A new MCP servers section in `AGENTS.md` gives the matching Codex commands, how to add an optional personal Context7 key, and which servers are deliberately left out (GitHub, GitKraken, Postgres and Azure MCPs).

## [15.1.60] - 2026-11-11

### Changed

- Dependabot now holds back .NET 11. It no longer opens major-version updates for the packages versioned with .NET (ASP.NET Core, EF Core, `Microsoft.Extensions.*` and the Npgsql EF Core provider) or for the `dotnet/*` container images, whose next major is .NET 11. Patch and minor updates within .NET 10 still arrive. The migration is tracked in #512, blocked by #511 until every dependency supports .NET 11, and removes the hold.

## [15.1.59] - 2026-11-11

### Changed

- Contributor docs: the root agent guide (`AGENTS.md`) no longer carries the architecture. The backend architecture (request flow, Driver lifecycle boundaries, middleware, controllers, services, Core models, ingestion and the persist-vs-cache data-source strategy) moved unchanged to `src/AGENTS.md`, and the frontend architecture to `web/AGENTS.md`. Each has a `CLAUDE.md` beside it that imports it, so Claude Code loads it only when work touches that tree, and the root guide points to both. The root guide is about 60% smaller, which cuts what every agent session and subagent loads. The controllers and routes tables were dropped, since the code lists both, and the doc map in `docs/agents/docs.md` now names the new files. `README.md`, `CONTRIBUTING.md`, `docs/README.md` and the specialist agent definitions now point to the file that holds each rule.

## [15.1.58] - 2026-11-11

### Changed

- Docs: the independent journal adapter's research record (`docs/research/independent-journal-adapter.md`) now says when genesis is actually written. It happens on the first journal read or write made with `INDEPENDENT_JOURNAL_WRITE_GENESIS=true`, and only while both containers are empty. Startup doesn't write it, and ordinary API startup makes no journal call, so setting the flag and restarting the API writes nothing; provisioning has to make that first call itself. The roadmap now records the journal's write-once storage as provisioned, observed and locked under a 10-year retention policy.
- Bumped `@tailwindcss/postcss` and `tailwindcss` from 4.3.4 to 4.3.5, `concurrently` from 10.0.6 to 10.0.7 and `oxlint` from 1.91.0 to 1.92.0 in `web/` (Dependabot, released as v15.1.57).

## [15.1.56] - 2026-11-10

### Changed

- Contributor tooling: the installed-skills check (`scripts/check-skills.mjs`) now reads the version 2 `skills-lock.json` that `skills` CLI 1.8.0 writes, whose hashes no longer depend on line endings, so the shared skills install with the current CLI instead of a pinned 1.7.4. The lock is now version 2; no skill's content changed.
- Bumped `xunit.v3.mtp-v2` from 4.0.2 to 4.0.3 (Dependabot, released as v15.1.53).
- Bumped `@playwright/test` from 1.64.1 to 1.65.0, `oxlint` from 1.90.0 to 1.91.0, `oxlint-tsgolint` from 7.0.2005 to 7.0.2006 and `vite` from 8.3.5 to 8.3.6 in `web/` (Dependabot, released as v15.1.54). The email verification page's stale-request guard now uses an `AbortController`, with the same behavior, to satisfy the newer oxlint.
- Bumped `jsdom` from 30.1.3 to 31.0.0 in `web/` (Dependabot, released as v15.1.55).

## [15.1.52] - 2026-11-06

### Added

- A production independent enforcement journal and publication history (#378). Both are one adapter over write-once cloud blob storage that a primary-database restore cannot reach. Every record is created once and never overwritten or deleted, blob names carry keyed hashes instead of identifiers, and payloads are encrypted. Retried and timed-out writes resolve to the stored record, and racing writers can't both succeed. Reads report unavailable, never empty, on a missing or foreign genesis, a wrong key, a gap or orphan in the history, or an unreadable record. The API selects it only when every required `INDEPENDENT_JOURNAL_*` setting is present and every supplied one is valid, and otherwise keeps the unavailable adapters, logging which settings are missing. Real Driver scopes stay closed: ownership proof and operating controls are still unavailable, and the storage account isn't provisioned yet.

### Changed

- Bumped `Scalar.AspNetCore` from 2.18.7 to 2.19.0 (Dependabot, released as v15.1.50).
- Bumped `@tailwindcss/postcss` and `tailwindcss` from 4.3.3 to 4.3.4, and `vitest` and `@vitest/coverage-v8` from 5.0.5 to 5.1.0, in `web/` (Dependabot, released as v15.1.51).

## [15.1.49] - 2026-11-06

### Added

- Triage guidance: a `blocked` label now marks an issue that waits on another issue or an external event and cannot be progressed, so the public issue says it is not available to pick up. It sits beside the existing readiness label, matches the board's `Blocked` status, and comes off when the blocker clears. Parked work does not carry it.

### Changed

- Triage guidance: when the human part of an issue is tracked in its own follow-up, that follow-up carries `ready-for-human` and the implementation issue uses `needs-info` and `blocked`. The board guidance also documents the `Priority` field (P0–P3, set on every open item, blocked or not), and open items are kept in priority order.
- Bumped `actions/setup-dotnet` from 6.0.0 to 6.1.0 across the CI workflows (Dependabot, released as v15.1.47).
- Bumped `@vitejs/plugin-react` from 6.1.2 to 6.2.1 in `web/` (Dependabot, released as v15.1.48).

## [15.1.46] - 2026-11-04

### Changed

- Docs guidance: the Doc map now covers the private companion's dated operation records (cutovers, release closeouts and verification handoffs) and their sanitized evidence, and marks them `amend-only`. A docs refresh adds a dated amendment note to such a record and never rewrites its recorded outcome. Before, the Doc map had no entry for them, so nothing stopped a refresh from editing a record of what happened.

## [15.1.45] - 2026-11-04

### Removed

- Contributor docs: the temporary CI-duration probe patch is gone (#484). It no longer applied to the current reference test topology, and nothing recorded which revision it was built for, so following the CI duration investigation's recipe failed. The built-in `FixtureCostProbe` (enabled by `APEXRACERS_COST_PROBE_DIR`) has timed the same phases since #407. The recipe now reads as a record of the original experiment. It names commit `ba85812` as the revision the patch applies to, shows how to retrieve the patch from Git history, and points new measurements at the backend fixture cost runner.

## [15.1.44] - 2026-11-04

### Changed

- Board guidance: an item blocked by another issue records it only as a native `blocked_by` edge. The board's `Blocked by` field holds only blockers outside the project, such as the iRacing credentials.

## [15.1.43] - 2026-11-03

### Changed

- Backend tests: the sign-in throttle's concurrent-failures test now forces one worker to lose the race to create an account's failure counter, and fails unless that worker took the store's lost-race fallback (#482). Before, the test passed whether or not the race happened, so the fallback could stop running without anyone noticing. That happened once under pooled connections (#391). A new `LostInsertRace` test helper holds the first insert back until a competing insert has gone through. The test no longer depends on connection timing, so it runs on pooled connections, and the fixture's `WithoutPooling` opt-out is removed. Contributor guidance in the `dotnet-api` agent now says to force such collisions with an interceptor and assert that it fired.

## [15.1.42] - 2026-11-03

### Changed

- Backend tests: the publication-ledger and Driver lifecycle test topologies now reuse pooled PostgreSQL connections, following #391. Together they opened about 74% of a full Windows run's remaining physical connections (#480). Each topology clears its pools when it is disposed, so idle connections cannot pile up across tests. New regression tests pin each topology's connection count: a 20-round workload now opens 6 and 4 physical connections, down from 159 and 385. The lifecycle publisher's connection through the fault-injecting relay stays unpooled, because the relay's partition scenario must not get back connections the partition severed.

## [15.1.41] - 2026-11-03

### Changed

- Contributor docs: the research notes that pointed at #391 as open now record it closed in v15.1.40. The remaining unpooled test topologies are tracked in #480. The docs map now routes shared test-fixture and topology rule changes to `AGENTS.md` and the `dotnet-api` agent.

## [15.1.40] - 2026-11-03

### Changed

- Bumped the local pgAdmin image `dpage/pgadmin4` from 9.17 to 9.19 in `docker-compose.yml` (Dependabot, released as v15.1.39).

### Fixed

- Backend tests: the shared PostgreSQL test fixture and the scoped-reference test topology now reuse pooled connections. Before, every database operation opened a new physical connection, and a full Windows run left thousands of client sockets waiting to close (#391). Each test's idle pools are cleared before the next test starts, and the reference topology clears its pools when it is disposed, so idle connections cannot pile up across tests. Peak sockets waiting to close fell from about 5,000 to about 2,440 and the Windows run from about 31.5 to 26.5 minutes. One concurrency test whose race depends on unpooled connections opts out explicitly.

## [15.1.38] - 2026-11-02

### Changed

- Contributor workflow: `end-session` now closes every session with the same report: what it did, the docs it searched and updated, open PRs and security alert counts, and the human steps owed before the next session.
- Bumped `react-router` from 8.5.0 to 8.5.1 and `@types/node` from 26.6.5 to 26.6.6 in `web/` (Dependabot, released as v15.1.36).
- Bumped `Scalar.AspNetCore` from 2.18.6 to 2.18.7 (Dependabot, released as v15.1.37).

## [15.1.35] - 2026-11-01

### Added

- Contributor workflow: `THIRD_PARTY_NOTICES.md` carries the MIT license notice of the installed `mattpocock/skills` skills, which install without it.

## [15.1.34] - 2026-11-01

### Changed

- Contributor workflow: every `mattpocock/skills` skill now installs from one snapshot pinned by commit, the same in every repository that shares `jwh3times/skills`, and `resolving-merge-conflicts` is gone. `scripts/check-skills.mjs` fails CI when an installed skill differs from `skills-lock.json`, and the rules local edits carried moved to `AGENTS.md` or `docs/agents/`.

## [15.1.33] - 2026-10-31

### Changed

- Contributor workflow: the development flow and shared-skills text in `AGENTS.md` now come from `jwh3times/skills`: `scripts/sync-agents.mjs` writes them between marked lines, and its check fails when they drift. `docs/agents/dev-flow.md` and `docs/agents/triage-labels.md` hold only what this repository adds to the shared defaults, and the shared skills are refreshed to match.

## [15.1.32] - 2026-10-31

### Changed

- Contributor workflow: the version, changelog, docs and sync scripts are now the canonical ones from `jwh3times/skills`, and the shared skills are refreshed to match. **Verify changelog version** now requires every human PR to name the version its merge will mint, so a PR with no section fails; Dependabot stays exempt. `node scripts/check-docs.mjs`, which **Verify generated agent config** now runs, requires local links and anchors to resolve and the doc map to list every document.
- Bumped `Scalar.AspNetCore` from 2.18.5 to 2.18.6 (Dependabot, released as v15.1.30).
- Bumped `oxlint` from 1.89.0 to 1.90.0 and `postcss` from 8.5.31 to 8.5.32 in `web/` (Dependabot, released as v15.1.31).

## [15.1.29] - 2026-10-30

### Changed

- Contributor workflow: the doc map in `docs/agents/docs.md` now covers every tracked document (the community files and templates, the CSP and ingestion-deployment guides, the icon and font notes, the async-coverage harness notes), so `/docs-updater` audits them too. `/end-session` handles worktrees through its own finished-branch check rather than a cleanup-list entry.

## [15.1.28] - 2026-10-30

### Changed

- Contributor workflow: the shared agent skills are refreshed from `jwh3times/skills`, which now give most settings a default, so the ones that matched leave `docs/agents/`. `/ship` bumps `web/package.json` with `--allow-same-version`, so a re-run lands on the same version; `/handoff` names `npm run bootstrap:private` for a machine without `private/`, and `/lets-go` offers it.

## [15.1.27] - 2026-10-30

### Changed

- Bumped `Scalar.AspNetCore` from 2.18.3 to 2.18.5 (Dependabot, released as v15.1.26).
- Contributor workflow: the shared agent skills are refreshed from `jwh3times/skills`. Agents commit in `private/` only after asking, by one procedure every repository shares, which also confirms the companion is private before pushing; `Companion commit policy` leaves `docs/agents/workspace.md`. `/ship` reports an open PR that claims the same version again, and finds the tags it rolls up; `/lets-go` installs from a changed lockfile and runs `Hook: after sync`.

## [15.1.25] - 2026-10-28

### Changed

- Contributor workflow: the shared agent skills are refreshed from `jwh3times/skills`: code spans that broke across a line in the skills and their settings now stay on one line. No behavior changes.

## [15.1.24] - 2026-10-28

### Changed

- Contributor workflow: the shared agent skills are refreshed from `jwh3times/skills`, whose settings now carry defaults a repository writes down only to override. `/ship` commits its docs and changelog edits as `docs: update docs and changelog for v<version>` (the shared default, replacing `chore(release): prepare v<version>`), and `Unreleased` keeps its `No unreleased changes.` placeholder by default, so both headings leave `docs/agents/releases.md`. `/ship`'s fast checks now run the web Vitest suite with coverage (`npx vitest run --coverage`, about 15 seconds) when `web/` changed; the .NET tests stay in CI. New human follow-up wiki pages are named `<Topic>-<YYYY-MM-DD>`. `npm run lint:agents`' script sorts with an explicit comparator, with no change to its output.

## [15.1.23] - 2026-10-27

### Changed

- Bumped `Microsoft.AspNetCore.Identity.EntityFrameworkCore` and `Microsoft.EntityFrameworkCore.Design` from 10.0.13 to 10.0.14 (Dependabot, released as v15.1.22).
- Contributor workflow: the shared agent skills are refreshed from `jwh3times/skills`. `/end-session` records work it discovers as an issue on the board, per the new `New work` setting in `docs/agents/issue-tracker.md`, and falls back to GitHub's MCP tools where `gh` is missing. `docs-updater` skips only the skills the Doc map marks `frozen`, and triage labels may live in `triage-labels.md` or in `issue-tracker.md`. `npm run lint:agents`' script also lints another checkout when given its root, and names the root it linted.

## [15.1.21] - 2026-10-27

### Changed

- Contributor workflow: the shared `docs-updater` skill now searches every tracked Markdown file, the private companion and the follow-up wiki for names a change removed or renamed (not only the documents in its Doc map), looks for lists that a newly added member is missing from, and reports drift it finds outside a diff-scoped run instead of fixing it. Its follow-up wiki search waits for the merge: `/ship` reports it as owed, and the next `/end-session` runs it and fixes the stale references it finds. The Doc map marks `docs/design/driver-acceptance-and-rollout.md` as `pinned`, so an edit to the Driver Privacy Contract's matrix source re-pins its hash in the same change.

## [15.1.20] - 2026-10-27

### Changed

- Contributor workflow: `/end-session`, `/handoff`, `/lets-go` and `/ship` now install from the shared `jwh3times/skills` repository instead of being maintained here, and `docs-updater` becomes a skill that `/ship` and `/end-session` run on the work in hand. What the skills need to know about this repository lives in settings files under `docs/agents/` — `workspace.md`, `issue-tracker.md`, `human-follow-up.md`, `docs.md`, `releases.md`, `ship.md` and `handoffs.md` — which each skill proposes on its first run. The human follow-up settings move from `docs/agents/human-actions.md` to `docs/agents/human-follow-up.md`, and the doc-update matrix becomes the Doc map in `docs/agents/docs.md`.
- Contributor workflow: `/handoff` and `/lets-go` read how the Handoffs folder reaches each machine — a synced Proton Drive folder or the `proton-drive` CLI mirror — from that machine's `~/.config/handoffs/config`, which they propose on first use, and the map helper ships inside the handoff skill.

### Removed

- Contributor workflow: `scripts/handoff-map.mjs` and the `docs-updater` agent definition, replaced by the shared skills.

### Fixed

- Contributor workflow: the agent-config generator removes a `.claude/skills/<name>` symlink before writing, so a mirror left as a link by `npx skills update` no longer writes the generated banner into the authored skill.

## [15.1.19] - 2026-10-26

### Changed

- Contributor workflow: the issue-driven skill flow is now the binding development process for coding agents. Every code change starts from a ready issue (a `ready-for-agent` spec, ticket or triage brief, or a bug worked through `/diagnosing-bugs`), and when none exists the agent stops before its first edit and names the skill that fits. Dependency bumps, docs-and-agent-config-only changes, release prep and explicit maintainer waivers are exempt. Routing, the code versus docs path split and issue-linking rules are in `docs/agents/dev-flow.md`.
- Contributor workflow: branches are named `<type>/<issue#>-<slug>`, and the pull request template now opens with the issue link line (`Closes #N`, or `Part of #N` for one slice of a spec that stays open) instead of a separate Related issue section. `CONTRIBUTING.md` and `/ship` follow the same convention.

## [15.1.16] - 2026-10-26

### Fixed

- Contributor workflow: `/handoff` and `/lets-go` on the Proton Drive CLI mirror re-download `handoff_map.json` immediately before writing it and read back the cloud copy after pushing, so a session running concurrently for another project can no longer silently undo a registered or cleared handoff; an edited handoff document is re-pushed without the map.
- Contributor workflow: `/ship`'s fast checks now include the generated-agent-config check and tool-neutrality lint that CI requires, and `/end-session` uses the memory directory its harness names instead of deriving one from the repository path.

## [15.1.15] - 2026-10-26

### Fixed

- Contributor workflow: `/end-session`'s branch check reports a finished branch again when the skill is invoked with arguments (as `/handoff` always does). Its shell snippet compared each branch tip with a bare positional parameter, which the skill runner replaces with an argument word, so no branch was ever offered for deletion. The agent tool-neutrality lint now rejects bare `$0`–`$9` in skill bodies so the trap cannot return.

## [15.1.13] - 2026-10-22

### Changed

- Contributor workflow: `/end-session` now finds finished branches by matching each local branch to its merged PR's head commit instead of `git branch --merged main`, which misses squash-merged branches, and prunes remote-tracking refs for head branches GitHub now deletes on merge.

## [15.1.10] - 2026-10-20

### Fixed

- Correct the frontend README to identify React Router v8, matching the dependency manifest and lockfile.

## [15.1.9] - 2026-10-20

### Changed

- Centralize Demo history admission for analytics, percentile calculation and car recommendations while preserving caller-specific unavailable results, transient Driver lookups and injected lifecycle dependencies.

## [15.1.8] - 2026-10-20

### Changed

- Update React and frontend testing dependencies, including the accessibility scanner.

### Fixed

- Let Series card links expose their full visible content as their accessible name.

## [15.1.7] - 2026-10-19

### Changed

- Centralize percentile-history witness validation for refresh commits and held snapshots while preserving explicit-matrix scope, complete discovery, original authority and source evidence, and post-commit currentness.

## [15.1.6] - 2026-10-19

### Changed

- Share physical-removal finalization between copy replacement and cleanup while preserving cleanup eligibility and original deadlines.

### Fixed

- Detach classified readings after cleanup so later saves cannot update deleted rows.

## [15.1.5] - 2026-10-19

### Changed

- Centralize copy retirement for ordinary and classified replacements and percentile refresh, keeping original clocks, descendant invalidation, physical removal and tracking reconciliation together inside the existing copy lifecycle.

## [15.1.4] - 2026-10-18

### Security

- Preserve original expiry and earliest cleanup clocks when source removal, replacement or purpose closure reaches overdue copies. Keep dependent-copy invalidation and cleanup retries consistent without extending retention deadlines.

## [15.1.3] - 2026-10-17

### Fixed

- Avoid unrelated Field-source discovery during mapped Demo cache writes while preserving pending derivatives and current-source checks. Persist final marker and purpose metadata correctly when automatic change detection is disabled.

## [15.1.2] - 2026-10-16

### Fixed

- Release completed Seeder tracking before Demo cache writes so repeated mapped saves no longer rescan the full race/result graph. Preserve pending writes, original source clocks and provenance checks; verify captured-input and synthetic CI seeding on fresh and repeated runs.

## [15.1.0] - 2026-10-16

### Added

- Weekly analytics now include the winning Personal Best, evidence, Track, Field median and
  canonical selection alongside the rank. Cards display those values from the same latest Week,
  and trends use Week dates across Seasons.

### Fixed

- Read analytics, recommendations, Week Detail and Strategy from complete selection-scoped history
  snapshots. Demo uses the resolved Subject Driver; Expected Percentile includes each eligible
  Week through the requested Week's date and omits missing Personal Bests or Fields below five.
- Discover new and empty Week/Car targets, reject changed source or catalog witnesses, and reuse
  unchanged readings without renewing their original clocks. Removed the Seeder's legacy
  claim-based history writer.
- Queue overlapping Demo history reads before preparation so navigation requests do not invalidate
  one another's unchanged inputs.
- Validate controlled Personal history through protected response dispatch, source races,
  withdrawal/deletion and restore boundaries. Live authorization remains unavailable.

## [15.0.1] - 2026-10-15

### Fixed

- Unified percentile history refresh across API writers, verified private-upload calculations and
  fresh Demo seeding. Repeated Weeks replace their own canonical selection; missing Personal Bests
  and Fields below five remove stale contributions without altering another selection or Driver.
- Resolved history owners from the authenticated User instead of account claims, excluded quarantined
  uploads and legacy cache fallbacks, and bounded Expected Percentile by the requested Week's
  witnessed date across Seasons. Strategy and Week Detail use the same refreshed readings.
- Batched source preparation and classified commits, checking complete input sets and catalog
  windows through commit while preserving original source clocks. Source loss, additions and
  concurrent catalog changes cannot publish a stale prepared batch.

## [15.0.0] - 2026-10-15

### Added

- Selection-scoped percentile storage with explicit owner, grant, evidence and preparation metadata,
  coordinated typed derivative keys, and fresh Race-only Demo seeding independent of account claims.

### Changed

- **Breaking:** moved the legacy percentile table behind a forward-only schema fence. Older binaries
  cannot read or write the upgraded table; recovery requires current migrations and enforcement.
  Legacy rows and clocks are preserved without inferred selection or authority.
- Kept current Demo history on its separate legacy path while shared refresh and coherent reader
  integration remain pending; cleanup and teardown now cover both storage families.

## [14.0.20] - 2026-10-14

### Added

- Canonical versioned evidence selections, authenticated history-owner resolution and tested
  percentile-history contribution contracts, preparing the accepted policy for coordinated storage
  and reader integration while retaining current runtime history behavior.

## [14.0.19] - 2026-10-14

### Changed

- Recorded the accepted evidence-selection history policies and Expected Percentile definition,
  with dependent implementation tasks; runtime history behavior remains unchanged.

## [14.0.18] - 2026-10-14

### Added

- Reproducible PostgreSQL characterization and a proposed Percentile Rank history decision brief,
  separating observed evidence-selection and ownership inconsistencies from future policy approval.

## [14.0.17] - 2026-10-14

### Changed

- Updated ASP.NET Core, Entity Framework Core and Microsoft Extensions packages to 10.0.13,
  keeping the EF package family aligned.
- Updated the Material Symbols font, type-aware lint backend and formatter to their latest patch
  versions, and pinned the shared-backend experiment's artifact downloader to v8.0.2.

## [14.0.16] - 2026-10-14

### Security

- Coordinated sign-in device and address admission in one short per-User transaction so concurrent
  attempts preserve the existing shared allowance and clean-address fallback. Coordination ends
  before password verification, owner notices and successful cleanup.

## [14.0.15] - 2026-10-14

### Changed

- Consolidated sign-in protection in one module, keeping generic refusals, existing per-scope atomic claims,
  known-device fallback and paced notices together before session credentials are issued. Device
  bookkeeping faults preserve successful authentication while cancellation still propagates.

## [14.0.14] - 2026-10-13

### Added

- Published an independent async coverage reproducer and actual-service controls attributing current order-sensitive observations to a shared compiler-generated delegate cache. The shared test topology remains rejected.

### Fixed

- Corrected the earlier await-site interpretation: the reported branches map to projection delegate caching; exported percentages do not identify individual executed edges.

## [14.0.13] - 2026-10-13

### Added

- Published a focused async coverage diagnosis and reproducible controls showing order-sensitive observations at two await sites. The underlying mechanism remains unproven, and the shared test topology remains rejected.

### Fixed

- Preserved original backend research cleanup evidence by separating follow-up journals and retaining the exact consumed context, including failure and cancellation outcomes.

## [14.0.12] - 2026-10-13

### Changed

- Updated Playwright, Node type definitions, concurrently and Vite with matching lockfile entries, retaining browser privacy checks and existing visual baselines.

## [14.0.11] - 2026-10-13

### Changed

- Updated Scalar API reference and the xUnit Microsoft Testing Platform adapter, preserving full backend coverage and controlled synthetic privacy acceptance.

## [14.0.10] - 2026-10-13

### Changed

- Updated pinned Node setup and artifact-upload actions across CI and the research workflow, retaining unfiltered checks and original test evidence.

## [14.0.9] - 2026-10-13

### Added

- Published the hosted shared-collector backend sharding evaluation and reproducible research harness, including original failure and cancellation evidence. The prototype missed the timing target and failed exact coverage-observation preservation, so production test topology remains unchanged.

### Fixed

- Bound the physical restore test's synthetic Race Week to its fixture clock, preventing calendar rollover from excluding the uploaded best while preserving the seven-day window and all restore assertions.

## [14.0.8] - 2026-10-12

### Added

- Reproducible backend coverage preservation probes and retained full-suite evidence for a supported shared live collector; all 1,318 cases preserved the existing line and branch report model. Automatic cleanup and hosted sharding validation remain required before adoption.

## [14.0.7] - 2026-10-12

### Added

- Published the rejected two-shard backend coverage prototype findings and retained evidence; coverage merge/export did not preserve the existing branch model, so adoption remains blocked on a compatible supported merge path.

## [14.0.6] - 2026-10-11

### Added

- Opt-in backend fixture cost probes and reproducible full-suite plain/coverage measurements, with original outcomes, source/build fingerprints, sampled resources and explicit attribution limits.
- Published the fixture cost investigation: three matched pairs passed all 1,318 cases, with a 10.4% median paired coverage duration difference; no fixture speedup or CI topology change is claimed.

## [14.0.5] - 2026-10-11

### Added

- Reproducible CI-duration analysis with retained timing baselines, bounded local coverage/setup
  measurements, and ranked optimization proposals that preserve the Driver privacy-contract gates.

## [14.0.4] - 2026-10-10

### Added

- Integrated synthetic Driver privacy-contract evidence with a complete acceptance-matrix manifest,
  admitted useful catalog contexts, real HTTP/PostgreSQL/restore and built-SPA cases, and explicit
  unexercised live/deployed requirements. The unfiltered check rejects missing cases and retries.

## [14.0.3] - 2026-10-09

### Added

- API and background operating admission with controlled synthetic stage approvals, at-most-ten
  pilot enrollment, declared scope/budget enforcement and cause-specific safety recovery. Protected
  dispatch rechecks current operating state while withdrawal and cleanup retain their original clocks.
  Ordinary startup keeps Real acquisition/publication closed pending verified operating authority.

## [14.0.0] - 2026-10-09

### Added

- PostgreSQL migration and physical snapshot restore rehearsals covering current independent
  enforcement, original cleanup clocks, useful scoped recovery, exact official Field retention,
  restored references/Follows and completed/pending/possibly dispatched release accounting.
- Protected personal Driver reads and authenticated own-User consent withdrawal, with distinct
  recorded-withdrawal, writer-drain, live-erasure and backup-expiry wording. Ordinary startup
  retains unavailable Real proof/journal/catalog adapters and useful synthetic Demo workflows.
- Built-SPA privacy rehearsals using actual JWT/controller dispatch, two API processes,
  independent PostgreSQL history, delayed HTTP responses and ordinary credential-free Demo.

### Changed

- **Breaking:** Move legacy private Uploaded Laps from `UploadedLaps` to
  `QuarantinedUploadedLaps` through a forward-only migration. Old upload readers and writers,
  including an insecure API binary rolled back against the upgraded schema, lose access.
  Restore activation requires current migrations and independent enforcement/history;
  downgrading this migration is unsupported.

### Fixed

- Bound Driver browser display to fresh protected reads every 15 seconds and expiry within
  30 seconds of check start. Withdrawal, uncertainty, offline/suspended pages and obsolete
  responses clear display; reload cannot restore a pending withdrawal as authorization.

## [13.1.0] - 2026-10-08

### Added

- Controlled synthetic Driver discovery, detail, comparison and Follow using opaque references
  bound to recipient, purpose, authorization generation and provenance. Protected dispatch
  rechecks current evidence and composition accounting; ordinary startup remains unavailable.
- Private Follow loss and cleanup clocks, short-lived hashed reference storage, and forward-only
  PostgreSQL writer fences. Retained Follows and raw Customer IDs cannot authorize Driver output.

### Fixed

- Restore a verified paused ingestion deployment to zero active revisions after an image update,
  including older revisions reactivated by the platform. Bind cleanup to observed app/revision/image
  identities, verify the final inventory, and report uncertain outcomes as failed deployments.
  Image updates can still cause transient activation before deactivation.
- Reject empty backend coverage reports in CI and use explicit Microsoft Testing Platform project
  and coverage-settings paths when collecting the required line/branch evidence.

## [13.0.3] - 2026-10-06

### Added

- Controlled synthetic publication reservations that bind whole-cohort dependencies and assess
  completed, pending and possibly dispatched output together under PostgreSQL coordination.
  Protected dispatch rechecks the complete representation; uncertain outcomes retain disclosure
  accounting, and restored primary state stays closed until independent history is reconciled.
  Production history adapters and actual catalog admission remain separate gates.

### Security

- Override the development runner's transitive shell-quote dependency to 1.11.0 to address
  command injection in shell token quoting (GHSA-pqg4-j6r4-53mv).

## [13.0.2] - 2026-10-06

### Added

- Controlled synthetic whole-cohort publication candidates with fixed nested lap/rating bands,
  distinct hidden-Driver support, permitted named and exact owner variants, and versioned risk-review
  artifacts. Unknown or unreviewed contexts remain unavailable; actual catalog admission,
  combined-release accounting and product dispatch integration remain separate gates.

## [13.0.0] - 2026-10-06

### Added

- Controlled synthetic private uploads with verified personal attribution, protected all-time
  Uploaded Best reads, and exact owner percentile arithmetic tied to retained sources.

### Changed

- **Breaking:** Telemetry upload previews now return persistence status, lap counts and best time
  without recorder identity or catalog labels. Private persistence requires verified ownership and
  current Personal consent. Forward-only migrations separate retained enforcement history from
  accounts and require completed User-wide withdrawal and drained writers before account erasure.

### Security

- Update the frontend toolchain's transitive `source-map-js` dependency to 1.2.2 to address
  the indexed source-map denial-of-service advisory GHSA-68fv-2mgg-jv7q.
- End dormant recovery at day 90 and physically reconcile removal by day 97; preserve original
  clocks across fresh proof, retries and restart. User deletion vetoes all historical associations,
  drains their writers and removes account/private live copies within the seven-day ceiling while
  reporting the fourteen-day backup deadline separately from unverified backup expiry.
- Claims and recorder IDs cannot authorize persistence or private reads. Unverified previews
  contain no identifying fields, raw streams are disposed, and PostgreSQL fences typed personal
  sources against stale writes, attribution changes and source-derived reuse. New contributions
  invalidate older owner summaries and suppress best/percentile output prepared before an
  intervening upload, including previously empty inventories. Ordinary Telemetry
  HTTP access remains unavailable pending real proof/journal integration.

## [12.0.0] - 2026-10-05

### Added

- Durable evidence purposes, copy generations and concrete source dependencies for mapped caches,
  complete official Fields, BoP/weather, authorized names and personal derivatives. Explicit
  historical requests separate collection completion from continuing name-free official retention.

### Changed

- **Breaking:** Demo teardown fences delayed seeders; restarting a purged preview requires `--new-preview`.
  The forward-only copy-fence migration requires stopped old writers and a disabled, purged Demo
  dataset before a controlled reseed. Unclassified legacy payloads are physically erased rather
  than assigned a guessed purpose; ordinary Real acquisition remains unavailable.

### Security

- Reject stale, unscoped and cross-purpose evidence writes, including old binaries and bulk SQL;
  invalidate derived copies on source removal and retain original cleanup deadlines through retries.
- Remove unauthorized name copies within the 24-hour live-data ceiling, enforce mapped-expiry and
  ended-purpose cleanup, expire explanatory proof details after twelve months, and sanitize
  application/provider logging. Deployed backup expiry and log retention require separate verification.

## [11.0.0] - 2026-10-04

### Added

- A PostgreSQL-backed Driver authorization and lifecycle spine with separate personal/sharing
  consent, proof bindings, journal-first recovery, generation-scoped copy cleanup and protected
  response-writer checkpoints. Controlled synthetic two-host evidence exercises failure and
  replay; Real proof and journal adapters remain unavailable pending their independent work.

### Changed

- **Breaking:** Unintegrated Real Driver routes and legacy telemetry persistence/read workflows
  remain unavailable while authorization is implemented. Claimed identities no longer grant a
  Real Subject Driver, and catalog pages and schedules omit private upload overlays. Demo Driver pages and
  independent catalog/account workflows retain their applicable behavior.
- Legacy identity claims retain their values in a renamed physical column; new authorization
  stores start empty, and rollback refuses to discard enforcement history.

## [10.0.2] - 2026-10-04

### Added

- Preserve the October 1 iRacing permissions research and synthetic Driver disclosure prototype
  as indexed historical planning artifacts. Their original review scope and superseded
  presentation choices are explicit; accepted architecture and current application behavior
  remain separate from the prototype's simulated consent and lifecycle controls.

## [10.0.1] - 2026-10-03

### Fixed

- Eligible Demo Users can view synthetic Profile licenses, career stats and awards without
  claiming a real Driver. Driver panels wait for the current feature-flag owner; unlinked
  Real Users retain the existing link-needed behavior.

## [10.0.0] - 2026-10-03

### Changed

- **Breaking:** Driver evidence now uses explicit Real/Demo namespaces and new persisted
  table/key contracts. Pre-cutover evidence has Unknown origin and is unavailable; mapped
  cache copies are quarantined with their original clocks. Older binaries are fenced out,
  migration recovery is forward-only, and existing Demo environments require a controlled
  fresh seed before preview is re-enabled.
- Known mapped Real Driver evidence omits provider Driver names. API responses identify the
  selected Driver evidence namespace; real acquisition requires completed Demo teardown.

### Fixed

- Isolated synthetic Demo acquisition, mapped caches, race evidence, follows, percentiles,
  weather and BoP from Real evidence. Demo misses cannot reach a configured real provider;
  ambiguous legacy copies are quarantined or unavailable with original clocks preserved.
- User-uploaded telemetry remains visible in My Laps and imports remain idempotent during
  Demo preview, while synthetic Driver aggregates exclude user uploads.

## [9.0.54] - 2026-10-02

### Added

- An executable synthetic Driver publication-drain rehearsal using two Kestrel processes and real
  PostgreSQL, covering admission/streaming races, disconnects, session/link loss, expired leases
  and process restart. It records feasibility evidence without changing production authorization.

- An accepted Driver acceptance and rollout plan with a traceable evidence matrix, migration and
  recovery safeguards, bounded implementation handoff, and allowlisted pilot gates. These are
  requirements for future work; full application validation and live activation remain outstanding.

## [9.0.53] - 2026-10-02

### Added

- An accepted architecture for Driver authorization, consented publication, and copy cleanup,
  supported by technical research and replacement ADRs. It defines the target ownership and
  enforcement protocols; application behavior and live-data activation are unchanged.

### Changed

- Updated frontend lint tooling and initialized schedule/footer dates outside repeated rendering.

## [9.0.50] - 2026-10-01

### Fixed

- Rival comparisons now keep results, loading and errors tied to the latest selection. Removing a
  Rival invalidates its pending comparison, and an older removal cannot clear a newer selection.

## [9.0.48] - 2026-09-30

### Added

- A cited review of iRacing's third-party development notice and terms, with an inventory of
  ApexRacers screens, APIs, and stored data that expose driver identities. The audit distinguishes
  consent-related engineering changes from unresolved data-use permissions; application behavior
  is unchanged.

### Changed

- Contributor workflow: the agent/skill generator is now the shared cross-repository
  `scripts/sync-agents.mjs` (with its own node:test suite), replacing `scripts/sync-agent-configs.mjs`.
  Check mode is `npm run sync:agents:check`. Generated files carry a one-line
  `# GENERATED — do not edit` banner, and Codex agent instructions are now a TOML literal string.
  The tool-neutrality lint moved to `scripts/lint-agent-neutrality.mjs` and still runs in the
  **Agent Config Sync** check.

## [9.0.32] - 2026-09-19

### Added

- ApexRacers can be installed as an app. Chrome and Edge now offer an install prompt, and Android
  can add a home-screen shortcut that opens without browser chrome. The installed app uses the
  ApexRacers mark, with a dark splash screen matching the icon's own background. This does not make
  the app work offline — that needs a service worker and is deliberately not included.

## [9.0.23] - 2026-09-16

### Changed

- Contributor workflow: `/handoff` and `/lets-go` now work on a machine without the Proton Drive
  desktop client. Where the `proton-drive` CLI is installed instead, `HANDOFFS_DIR` names a local
  mirror that the skills pull the map (and the named handoff document) into and push it back from,
  so a handoff written on one machine reaches the other without a sync client.

## [9.0.21] - 2026-09-16

### Changed

- ApexRacers now shows its own icon everywhere a browser or device displays one — the browser
  tab, a bookmark, and an iOS or Android home-screen shortcut. The mark ships as a scalable
  SVG, a multi-resolution `.ico`, and PNGs from 16x16 to 1024x1024, in both a
  transparent and a dark-background variant.

### Fixed

- The browser tab showed a blank or default icon instead of the app’s. The page requested an
  icon file that was no longer present, so browsers had nothing to draw.

## [9.0.20] - 2026-09-15

### Changed

- Contributor workflow: `/handoff` now hands work between machines through the synced Proton Drive
  Handoffs folder — it alerts on any work not merged to `main`, writes the handoff document there,
  records it as the project's active handoff in `handoff_map.json`, and closes out with
  `/end-session`, which agents can now invoke. A new `/lets-go` skill resumes from that active
  handoff on the other machine and clears the entry. `scripts/handoff-map.mjs` reads and updates the
  map for both.

## [9.0.17] - 2026-09-12

### Fixed

- The Privacy Policy now describes how ApexRacers actually handles personal data. It used to say
  nothing was transferred to third parties; it now names each service provider and what it receives
  (Microsoft Azure for hosting, request logs, and email, and iRacing — including the catalog images
  your browser loads directly from iRacing), says request logs holding your IP address are kept for
  90 days, covers uploaded telemetry and the other drivers' race results shown on public pages,
  explains the browser storage the app uses alongside its one cookie, and spells out what deleting
  your account removes and what it cannot: iRacing's published race results, briefly cached
  lookups, request logs, and database backups kept for up to 7 days.

## [9.0.16] - 2026-09-12

### Security

- Signing in from a network you share with someone else no longer lets them keep you out. Sign-in
  attempts are limited per network address, so a stranger who repeatedly guesses at your password
  uses up their own attempts and not yours — but on a shared connection, such as a mobile network, an
  office, or a VPN, their address is also yours, and they could use up the attempts you needed. A
  browser you have already signed in with successfully is now recognised on its own terms, and is
  measured separately from whatever else is happening on that network. Someone guessing from the desk
  next to you can no longer stop you signing in on your own machine.
- A browser recognised this way also keeps its full set of attempts while an account is being guessed
  at from many addresses at once. That situation tightens the limit for everyone else, which is what
  makes a widespread guessing run expensive, and it previously cost the account's real owner their
  attempts too.
- Recognising a browser does not sign anyone in and does not grant any access on its own: the
  password is still required and still checked exactly as before. A recognised browser only ever
  gains attempts, and never loses the ones it would have had otherwise — so if someone copies the
  marker out of your browser and uses up its attempts, you are still able to sign in from your own
  machine. Sign-in continues to answer the same way in every failure case, so none of this reveals
  whether an email address has an account.
- Changing or resetting your password, or changing your email address, now makes this service forget
  every browser it recognised for your account, alongside ending your signed-in sessions as it
  already did. Changing your password is what you would do about a computer you no longer trust, so
  it needs to end that computer's recognition too.
- You are told when repeated failed sign-ins use up a recognised browser's attempts, just as you
  already were for a network address, so a recognised browser is not a quiet way to keep guessing at
  an account.

### Changed

- A proposed change that would leave the two sets of coding-assistant configuration files out of step
  with each other can no longer be merged. The check that detects it already ran on every proposed
  change and reported the problem, but nothing stopped someone merging past it; it now blocks. Those
  files are instructions that coding assistants act on, so a silent mismatch between them is the kind
  of difference that should never reach the main line unnoticed.

## [9.0.12] - 2026-09-11

### Fixed

- Setting up a local copy of the project works from the instructions alone. The example environment
  file was missing the database connection the setup guide said it already contained, so following
  the documented first run produced an API that stopped during startup and never answered at all.
  The connection is now filled in for the Docker stack, and every other setting the API and the
  ingestion worker read is listed alongside it — what each one does, what happens if it is left out,
  and which ones belong only in a deployed environment.
- The contributor setup guide points at the API reference that exists. It had directed people to a
  documentation page that was replaced some time ago, so anyone following it found nothing there and
  had no way to tell whether the reference was broken or simply moved.

### Changed

- Comments in the source that referred readers to planning documents now name documents that still
  exist. The originals were retired and folded into other files, leaving anyone who followed them
  with nothing to read.
- The check that keeps the two sets of coding-assistant configuration files in step now runs on every
  proposed change rather than only on changes that touch those files, and the project guide now
  describes what it actually does — it reports a problem rather than preventing a merge on its own.

### Removed

- An OAuth redirect setting that nothing in the project read has been dropped from the example
  environment file, along with the note describing how to keep it in sync. It will return with the
  sign-in flow it belongs to.

## [9.0.11] - 2026-09-11

### Changed

- Failed sign-ins are now counted against the machine they came from rather than against the account.
  Five wrong passwords used to lock an account for everyone, so anyone who knew a driver's email
  address could keep that driver signed out indefinitely for the price of five requests a quarter
  hour. A stranger guessing now uses up only their own attempts, and the driver signs in normally
  from their own device.
- A driver whose account is being guessed at is emailed once, rather than each time the guessing
  trips the limit. The message no longer says the account is locked, because it no longer is, and it
  no longer tells the driver to wait — they can sign in right away from their own device.

### Security

- Sign-in resists distributed guessing as well as the old account-wide counter did. Once an account
  passes a much higher failure count across many machines, every machine's allowance shrinks — but a
  machine that has not failed is still let in on the first correct password, so the protection cannot
  itself be used to keep the owner out.
- Guessing many passwords at once no longer gets more attempts than guessing them one at a time. The
  limit is now applied as each attempt is counted rather than from a count read moments earlier, so a
  burst of simultaneous attempts cannot slip through together.
- A failed sign-in no longer takes measurably longer for an address that has an account than for one
  that does not. The warning email is now sent after the response rather than during it, so neither
  the time a sign-in takes nor a mail delivery problem can reveal whether an address is registered.
- The sign-in limits are checked when the API starts. A misconfigured limit could previously refuse
  every driver — including from their own device — with nothing to indicate why; the API now refuses
  to start instead.

## [9.0.9] - 2026-09-10

### Security

- The deploy jobs now run in a `production` GitHub environment restricted to `main`, and the Azure
  identity they use trusts only that environment. Deploy credentials were previously scoped to the
  branch alone, so they were equally available to any unrelated job that happened to request an
  identity token while running on `main`; reaching them now takes a deliberate declaration, and the
  environment gives approval and wait rules somewhere to attach before a release reaches production.
  No such rule is switched on yet — this change is what makes them possible.

## [9.0.8] - 2026-09-10

### Security

- Refreshing a session is now single-use under concurrency. Two requests presenting the same refresh
  token could each read it while it was still valid and each be issued a successor, leaving a second
  live session nobody asked for; the credential is now consumed by a conditional update, so the
  database picks exactly one winner and the other request is refused. Replay of an already-spent
  token still revokes every session the user holds, unchanged.
- Revoking a user's sessions now repeats until nothing active remains. A rotation that committed
  while the revocation was between reading the user's tokens and writing them produced a successor
  the sweep never saw — and nothing revisited it, so that credential outlived the revocation meant
  to end it.

### Fixed

- Losing a refresh race no longer signs a user out. Browser tabs share one stored credential while
  the guard against refreshing twice at once is per tab, so two tabs can legitimately refresh
  together; the tab that loses now adopts the credential the winning tab stored instead of clearing
  the shared session for both.

## [9.0.7] - 2026-09-10

### Fixed

- Telemetry uploads are now bounded at the 250 MB the upload page advertises, rather than the 500 MB
  the API silently accepted. Both numbers now derive from one constant
  (`ApexRacers.Core.TelemetryUpload`), so what is promised and what is enforced cannot drift apart
  again. Every in-flight upload is buffered before it can be parsed, so the accepted size — not the
  advertised one — was what set the per-request resource cost.
- An oversized telemetry file is now refused with a `413` naming the limit, instead of the
  framework's "One or more validation errors occurred." The upload page also checks a file's size
  before sending it, so an oversized file is rejected immediately rather than after the whole upload
  completes, and one oversized file in a multi-file selection no longer stops the rest from
  uploading.

## [9.0.6] - 2026-09-10

### Changed

- Which forwarded headers the API believes, and how many entries of them, is now stated in code
  (`ForwardedHeadersPolicy`) instead of being implied by an app setting with nothing in the
  repository to review. Behaviour is unchanged: only the rightmost `X-Forwarded-For` entry is read,
  which is what keeps a caller from choosing the address per-IP rate limiting partitions on. Two
  code comments pointing at a retired planning document were replaced with pointers to it.
- Startup now warns when forwarded-header processing is off, naming what that means for per-IP rate
  limiting and HSTS. Dropping that setting is safe — every caller then shares the front end's
  address rather than being able to forge one — but it was previously invisible until a rate-limit
  anomaly surfaced it.

## [9.0.5] - 2026-09-10

### Security

- Driver search now refuses a term longer than 64 characters with a `400` instead of passing it
  through. The term was the only free-text caller input that reached a cache key, and a key past the
  200-character column could not be stored at all — which did not degrade to an uncached search but
  to a live iRacing fetch on *every* request for that term, forever, against the shared service
  account.
- The standings, Time Trial standings, and qualifying-results endpoints now reject a car class that
  is not in the season, and a race week index that is not one of the season's weeks, with a `404`
  before any upstream call. Each distinct value was previously a distinct cache row and a distinct
  fetch, on endpoints that need no authentication.
- Driver search is additionally limited per signed-in user, defaulting to 30 requests a minute and
  configurable via `SEARCH_RATE_LIMIT_PERMIT_PER_MINUTE`. The length cap bounds any single key; only
  a limiter bounds how many distinct terms one caller can spend the shared quota on. It is
  partitioned by user rather than by IP because the route is authenticated and one address can carry
  many users.

### Changed

- The cache client now refuses a key longer than the column can store, rather than attempting the
  write and treating the failure as a lost cold-start race. That fallback is right for a duplicate
  key and silently wrong for an over-long one, which is what turned unbounded input into unmetered
  upstream traffic. Existing callers are unaffected — every key factory but driver search is built
  from numeric identifiers.
- The rival search box on Compare now stops at 64 characters and does not send a term past it. The
  page only ever distinguished "search unavailable" from "no matches", so without this a pasted long
  name would have come back as a silent empty result once the API started refusing it.

## [9.0.4] - 2026-09-10

### Security

- Every GitHub Actions step is now pinned to a full commit SHA instead of a mutable tag. A tag can be
  repointed at new code by whoever controls the action's repository, and two steps in the deploy job
  run with `id-token: write` and exchange it for an Azure session that can push images and update
  App Service and the Container App — so a retagged action would have executed inside the production
  deployment path. The release each pin corresponds to is kept as a trailing comment, which is what
  Dependabot reads to classify and rewrite the bump; pinning moves updates behind a reviewable PR
  rather than delaying them.

## [9.0.3] - 2026-09-10

### Security

- The API and ingestion containers now run as the non-root `app` user (UID 1654) that the .NET base
  images ship but do not switch to. Both ran as root, which turns any future remote-code-execution
  bug into a container-escape problem and is flagged by most image scanners. Nothing in either image
  needed root — the API listens on 8080, which is unprivileged, and the worker listens on nothing.
- The Docker build context no longer includes `.env`, any `.env.*`, `private/`, or `TestResults/`.
  Neither Dockerfile copies them, but the context is sent to the daemon whole, so a local build on a
  maintainer's workstation put real credentials within reach of a broad `COPY` and left them in the
  daemon's context cache. `TestResults/` matters because the Compose mail drop writes outbound
  account emails there as JSON, carrying live password-reset links in cleartext.

### Changed

- `docker-compose.yml` records what the non-root image means for the Development mail drop: a bind
  mount keeps the host directory's ownership, so on a Linux host the mount needs to run as the
  invoking user. Docker Desktop is unaffected.

## [9.0.2] - 2026-09-09

### Security

- The API now refuses to start when `JWT_SIGNING_KEY` is shorter than 32 bytes (256 bits). Any
  non-empty value used to be accepted, so a short or low-entropy key set by an operator would boot
  normally and then be brute-forceable offline from a single captured access token — HMAC-SHA256's
  security is bounded by its key, and a key shorter than the digest is the weakest link. The startup
  error names the variable and the measured length. The deployed key is well above the minimum, so
  no environment needs a new one; `openssl rand -base64 48` generates a suitable value.
- Bearer tokens are now accepted only when signed with HMAC-SHA256, the algorithm this API has
  always issued. Validation previously left the accepted algorithm unset, so any HMAC variant the
  library supports for a symmetric key would also have validated. This is defence in depth — an
  attacker still needs the signing key either way — but it keeps the accepted set from widening as
  the library's defaults change.

### Changed

- The signing credentials and the token-validation parameters are now built by `JwtSettings`, which
  already owned the signing key, issuer, and audience. Each side used to construct its own, which is
  how the algorithm came to be pinned on the issuing side and left open on the validating one; the
  round-trip tests restated the validation parameters by hand for the same reason and now call the
  same method `Program.cs` does.

## [9.0.1] - 2026-09-09

### Security

- A locked account is no longer distinguishable from an unregistered one. Sign-in used to answer
  `423` once five wrong passwords locked an account, and only an account that exists can be locked,
  so the status enumerated the user list. Every refusal — unknown address, unconfirmed address,
  locked account, wrong password — is now the same generic `401`. The lockout is deliberately not
  reported even for a correct password: doing so would let an attacker guessing through the lockout
  window learn from the response that they had found it.
- Password reset answers the same way for an address with no account and for a bad token. It used to
  return "Invalid or expired password reset request." for the former and ASP.NET Identity's "Invalid
  token." for the latter. Errors about the new password itself still surface, since they are only
  reachable by someone who already followed a valid emailed link.
- A refused sign-in now performs the same password hashing as an accepted one. An address with no
  account previously answered before any hash was computed while a real one paid the full PBKDF2
  cost, and the difference was wide enough to read account existence off the response time.
- Repeated sign-in attempts made while an account is already locked no longer restart its lockout
  window, so a stranger cannot extend a lockout by continuing to guess.

### Added

- The owner of an account that gets locked by repeated failed sign-ins is now told by email, which is
  the only channel that reaches them rather than whoever is guessing. It is sent once per lockout.

### Changed

- `POST /api/auth/login` no longer returns `423 Locked`. A locked account returns the same `401` with
  "Invalid email or password." that every other failed sign-in returns. A client that special-cased
  `423` to show a lockout message will now show the generic one instead and should drop that branch;
  nothing has to change for a client to keep working.

## [9.0.0] - 2026-09-09

### Security

- Registration no longer reveals whether an email address already has an account. It used to answer
  a duplicate with ASP.NET Identity's `Email '…' is already taken.`, which let anyone test an
  address against the user list. It now returns the same acknowledgement in every case and carries
  no token, and password-policy errors — which do not depend on who is registered — still surface
  unchanged.
- Signing in is refused until the account's email address is confirmed, and the refusal is the same
  generic `401` an unknown address gets. This is what closes the enumeration path rather than merely
  narrowing it: without it, an attacker could register a victim's address and read the answer off
  whether the credentials they just chose worked. The confirmation check runs ahead of the failure
  counter, so an unconfirmed account also cannot be locked out by a stranger.

### Added

- Registration emails a confirmation link, and `POST /api/auth/confirm-email` activates the account
  from it. The existing `/verify-email` page serves both this link and the email-change link.
- An address that someone tries to re-register is told about it by email: an unconfirmed account has
  its confirmation link resent, and a confirmed one receives a security notice pointing at password
  reset. The mailbox owner learns what the HTTP response withholds.
- Completing a password reset now also confirms the address, so anyone whose confirmation email went
  astray has a self-service way back in.

### Changed

- **Breaking (API):** `POST /api/auth/register` returns `{ message }` instead of a JWT and refresh
  token, and no longer signs the caller in. Clients must send the user to sign-in after the
  confirmation link is followed. The web app already does this.
- Accounts that existed before this release are grandfathered as confirmed by a data migration, so
  no established user is locked out.

## [8.0.12] - 2026-09-09

### Security

- The forgot-password response no longer returns the password-reset token in the Development
  environment. The token now leaves the server only inside the emailed link, so a Development
  instance reachable over the network can no longer be used to take over an account from nothing
  but an email address. The response is identical in every environment and whether or not the
  account exists.

### Added

- `DEV_MAIL_DROP_PATH` writes each outbound account email to a local directory as JSON instead of
  delivering it, so password-reset and email-change flows stay testable without an email provider.
  It is Development-only: the API refuses to start with it set in any other environment, because
  the files hold live account links. `docker compose up` enables it against `TestResults/mail/`.

### Removed

- The `resetToken` field is gone from the forgot-password response. It was populated only in the
  Development environment and was always null in deployed ones.

## [8.0.11] - 2026-09-09

### Security

- Rejecting reuse of an already-revoked refresh token now revokes the account's active refresh tokens
  and records a credential-free warning. Existing access tokens retain their normal expiry.

## [8.0.10] - 2026-09-08

### Security

- Enforce a full Content-Security-Policy on the built SPA, with same-origin scripts, styles,
  fonts, and API connections. Development API documentation uses a separate scoped policy.
- Self-host UI fonts, replace externally hosted login decorations with CSS backgrounds, and
  externalize theme initialization so the SPA needs no inline script allowance.

## [8.0.9] - 2026-09-08

### Changed

- Clarified that Beta and Alpha are self-selected preview tiers available to any signed-in user;
  an Alpha feature flag does not create an invitation-only rollout audience.

## [8.0.8] - 2026-09-08

### Fixed

- Demo Recent Races now uses persisted synthetic race results so each race opens its detail page.
  Demo seed verification rejects missing or invalid recent-race links.

## [8.0.7] - 2026-09-08

### Security

- Telemetry uploads require existing Car and Track catalog entries and cannot create catalog rows
  from uploaded metadata. Unknown IDs are rejected before any laps are saved.

### Changed

- Agent completion workflows now track required human actions as private follow-up issues on the
  project board, with step-by-step private wiki instructions and verified cross-links.

## [8.0.2] - 2026-09-06

### Security

- Reject malformed `.ibt` data-buffer offsets and sizes that exceed the file bounds before seeking
  or allocating the record buffer.

## [8.0.1] - 2026-09-06

### Security

- Percentile lookups now update a caller's saved results only for their Subject Driver. Looking up
  another Driver still returns the calculation without changing the caller's analytics or
  recommendation history. Eligible demo users can still save results for the Demo Driver.

## [8.0.0] - 2026-09-06

### Security

- Email-change requests and initial or changed Claimed Identity Customer IDs now require the current
  password. Missing or incorrect passwords are rejected before profile updates or email delivery.
  Display-name/theme edits and an unchanged Customer ID remain password-free. Settings now collects
  the password for each sensitive operation; API clients must send `currentPassword` for these requests.

## [7.0.2] - 2026-09-06

### Security

- Successful password changes now revoke all active refresh tokens for the account, including the
  current device's token. Existing access tokens remain valid until expiry; devices must then sign
  in again. Failed password changes preserve existing refresh tokens.

## [7.0.1] - 2026-09-05

### Security

- The admin role-management endpoint now rejects promotion to Admin as well as changes to existing
  Admin memberships. Rejected requests preserve the account's current role; startup seeding remains
  the Admin promotion path.

## [7.0.0] - 2026-09-05

### Security

- Startup admin seeding now requires a confirmed email before promoting a configured account.
  Unconfirmed accounts retain their current roles; existing Admin memberships are preserved.
  Fresh admin bootstrap requires operator verification and confirmation before restarting the API.

## [6.1.3] - 2026-09-04

### Fixed

- The four triage labels the contributor documentation describes — `needs-triage`, `needs-info`,
  `ready-for-agent`, and `ready-for-human` — now exist in the issue tracker. Only `wontfix` did
  before, so tooling that applied a documented label failed outright instead of degrading.

### Changed

- The triage label reference now states what each label means in practice, including that
  `needs-info` covers any missing evidence rather than only an unanswered question to a reporter,
  and that `ready-for-human` marks work needing credentials, access, or a maintainer decision rather
  than work that is merely difficult.

## [6.1.2] - 2026-09-04

### Added

- An architecture decision record documenting that per-lap pace traces stay readable for any Driver
  because official lap data is already public through iRacing, and recording why restricting them to
  the caller or to their followed rivals was rejected.

### Changed

- Public documentation now names GitHub issues and milestones as the task list for remaining work.
  The roadmap describes themes only, and the private companion is described as holding runbooks,
  samples, and archived notes rather than planning.
- Open, unfixed security findings are now tracked as draft GitHub security advisories on this
  repository instead of a private document, so a finding is never disclosed publicly before its fix
  ships.
- The documentation and session-close agent guidance now updates the tracker directly rather than
  maintaining a parallel Markdown backlog and completed-work log.

## [6.1.0] - 2026-09-03

### Changed

- Week Detail's "Your pct" readings now name whether the Personal Best behind each percentile came
  from a Race Lap or an Uploaded Lap, matching the evidence provenance shown on other percentile
  surfaces.

## [6.0.0] - 2026-09-03

### Changed

- Zero-based Race Week positions are now named `raceWeekIndex` consistently across persistence,
  public API fields and parameters, and frontend state. API clients must replace legacy `weekNumber`
  and `raceWeekNum` names while continuing to pass the same numeric values.

## [5.0.1] - 2026-09-02

### Changed

- Default car and track catalog lists now omit retired entries while their identifier-based detail
  routes and historical Uploaded Bests remain reachable.

## [5.0.0] - 2026-09-02

### Changed

- Configuration Name fields now serialize as `null` when absent instead of the internal empty-string
  representation, so API clients must treat those fields as nullable.

### Fixed

- Catalog, schedule, results, telemetry, and recap ingestion now normalizes omitted, blank, and `N/A`
  Configuration Names to one stored value; a data migration cleans previously stored variants.

## [4.0.2] - 2026-09-02

### Fixed

- Repository portability checks now recognize a clean linked-worktree branch exactly at its
  recorded remote base, and main synchronization safely fast-forwards that branch when another
  worktree already holds `main`, while continuing to reject dirty, local-only, behind, and diverged
  work.

## [4.0.1] - 2026-09-02

### Added

- Added `npm run sync:main` to move the public repository and installed private companion to `main`
  and fast-forward both from `origin/main`, while refusing dirty or diverged worktrees.

## [4.0.0] - 2026-09-02

### Changed

- Recommendation and strategy responses now call ApexRacers' per-car ordering `recommendationRank`,
  while championship, Time Trial, qualifying, and global-leaderboard responses call iRacing-awarded
  positions `standing`. The frontend uses the same domain names throughout.

## [3.0.0] - 2026-09-02

### Changed

- Car recommendations now distinguish a current Race Week Percentile Rank from the historical
  Expected Percentile used to project a lap. Projected-only cars no longer claim a place or size in
  a Field the Driver did not enter, and recommendation and strategy views label the metric they show.

## [2.0.4] - 2026-09-02

### Added

- Ingested Subsessions now retain iRacing's Race Session ID, allowing all Splits from one scheduled
  Race Session to be queried together. Existing rows remain explicitly unknown until re-ingested.

## [2.0.0] - 2026-08-29

### Changed

- ApexRacers-owned Driver responses now use `customerId` and `driverName` consistently across profile,
  race detail, lap trace, standings, leaderboard, rival-search, and comparison contracts. The User's
  account `displayName` remains distinct, and a targeted migration rewrites only the affected mapped
  cache families—including deriving the corrected `timed` lap flag from lap time—without changing
  cached upstream iRacing payloads.

### Fixed

- Lap evidence now uses the domain distinction it actually knows: race-detail traces expose whether a
  lap was timed instead of calling it valid, while Uploaded Laps no longer store or repeatedly filter
  an always-true `IsValidLap` flag. Incident-marked timed laps can therefore contribute a fastest lap
  without being included in clean-pace summaries, and untimed trace rows remain excluded.

## [1.0.9] - 2026-08-28

### Changed

- The public roadmap describes the maintainer-only material as an optional private companion
  repository checked out at `private/` rather than a gitignored directory, matching how that material
  is actually stored and recovered. Agent and skill guidance now points at the companion's current
  document layout.

## [1.0.8] - 2026-08-28

### Changed

- Local container setup documents Docker Engine with the Compose plugin as a first-class alternative
  to Docker Desktop. The native Engine path is validated on Fedora/Linux and drives the identical
  `docker compose` workflow, so a Linux contributor no longer has to follow a prerequisite naming a
  product that is unavailable on their platform.

## [1.0.4] - 2026-08-25

### Added

- Maintainers can restore the optional private companion repository through a 1Password-backed
  bootstrap helper and inspect public/private branch, dirty, upstream, and divergence state with one
  cross-platform status command; public contributors and CI remain independent of the companion.

## [1.0.3] - 2026-08-25

### Changed

- Frontend linting now uses Oxlint 1.79's recommended correctness rules across the TypeScript,
  React, accessibility, import, promise, Unicorn, Vitest, and Oxc rule sets, while retaining the
  project's stricter type-aware checks and narrowly scoped semantic exceptions.

### Fixed

- Percentile badges are no longer presented for Fields smaller than five Drivers. Percentile,
  recommendation, strategy, analytics, week-detail, and dashboard surfaces instead report the
  known Field Size or omit the undersized reading.
- Data-table action columns and car cells now expose accessible labels to assistive technology.

## [1.0.2] - 2026-08-24

### Removed

- Removed the repository-scoped Codex sandbox configuration and lifecycle hooks, so Codex sessions now use each developer's own configuration without the project overriding permissions or running a session bootstrap hook. Agent and skill generation remains shared across Claude Code and Codex, while hooks remain specific to Claude Code.

## [1.0.0] - 2026-08-24

### Added

- Contributor workflow: an `/end-session` skill (`.agents/skills/end-session/`) that closes out a work session — it records what the session learned into memory, updates the GitHub issues it touched and the maintainer-only planning docs, and clears the regenerable coverage, test-output, and worktree leftovers out of the working tree. It stops well short of `/ship`: it never opens a PR, rolls `[Unreleased]` into a dated section, or pushes, and it refuses blanket ignored-file deletes so the gitignored environment files and the captured iRacing response objects — which cannot be re-fetched while the credentials blocker stands — survive the cleanup.

### Fixed

- Race Weeks no longer label any Uploaded Lap at the Track as "Your PB here." The track-familiarity badge now says "Uploaded lap here," and the API field is renamed from `hasPersonalBest` to `hasUploadedLapAtTrack` instead of claiming that lap is the caller's Personal Best for a Car and Race Week.

## [0.9.0] - 2026-08-20

### Changed

- **Uploaded telemetry no longer calls its best lap a "personal best."** A personal best is the fastest lap known for a driver from whichever evidence they allow to count, and it is what gets ranked against a field. The telemetry surfaces never saw a race lap at all — they only ever showed the fastest lap a driver had *uploaded* — so a driver with race data and no uploads read "—" under a heading claiming to be their personal best. My Laps, the profile page, the dashboard, and the car and track pages now say "uploaded best" and mean it.
- The stored entity, its table, and the service, query, enum, and DTO names behind those surfaces use the uploaded-lap language too, so the code says what the rows are rather than what they might turn out to be.

### Removed

- **Two request parameters were renamed:** `includePersonalLaps` is now `includeUploadedLaps`, and `personalLapTypes` is now `uploadedLapTypes`, on the percentile, recommendation, week-detail, and analytics endpoints. The car and track detail responses rename `yourBestLaps` to `yourUploadedBests`. Any client that hardcoded the old names must update; the app's own frontend was updated in step.

## [0.8.2] - 2026-08-20

### Fixed

- **A personal best is now drawn from the race week it is ranked against.** A race best already belongs to one race week, but the uploaded lap it was compared with was the driver's fastest ever at that track — so a dry practice lap from a previous season, on a different build and a different BoP, could take the percentile from a wet race week's race best, and nothing on the page said it had. An uploaded lap now counts toward a race week only when it was driven inside it, which makes both sides of the comparison mean the same thing. This applies to the percentile breakdown, car recommendations, and per-car analytics.
- The race week's closing time comes from iRacing rather than being assumed. A week closes at 21:00 UTC on its seventh day, not at midnight, so treating it as seven days would have admitted laps for three hours after the week had actually ended.

### Added

- The percentile breakdown says when the race week's bound left out a faster uploaded lap, naming the lap and the day it was driven, instead of quietly dropping it. It stays silent when nothing was left out, or when the excluded lap was slower and would have changed nothing.

### Changed

- Uploaded best laps shown for their own sake — on My Laps and on the car and track pages — are unchanged and remain all-time. Only the personal best that gets ranked against a field is bounded to a race week.

## [0.8.1] - 2026-08-20

### Added

- The contributor and agent guides now record how a test filter actually reaches the runner. `global.json` selects the Microsoft Testing Platform, so `dotnet test` hands any option it does not own straight to the test executable — which means `--filter-class` needs a fully qualified type name, and `--nologo` is rejected by the runner and surfaces as `Zero tests ran` with exit code 5. That failure reads as a broken filter rather than as a bad flag, and it cost an investigation to tell the two apart; both rules now sit beside the commands they govern, along with the pointer to the runner's own `--help` for the full filter vocabulary.

### Fixed

- The agent-config sync check no longer reports permanent drift over line endings alone. It compared each skill's `SKILL.md` as normalized text but every other file in the generated tree byte-for-byte, so any tool that rewrote `.claude/skills/` with Windows line endings after checkout left those files failing `--check` indefinitely, with no content difference to point at. Committed content was never affected — git normalizes on the way in, so the repository and CI stayed correct and the failure was visible only to a Windows working copy. Text files are now normalized the way hook scripts already were, and anything that is not text still copies byte-for-byte, so a future binary asset is untouched.

## [0.8.0] - 2026-08-20

### Added

- **A personal best now says which evidence produced it.** A driver's best lap is chosen from two kinds of evidence that are never interchangeable — a race lap set in an official race, or a lap from telemetry they uploaded themselves — and until now the choice was made and then thrown away, leaving a bare number. That mattered because the field a driver is ranked against is composed entirely of race laps: a percentile could rest on a dry practice lap uploaded in a previous season and read exactly like one set wheel-to-wheel in this week's race. The percentile breakdown, recommendations, and per-car analytics now name the evidence beside the lap, so the two can be told apart.
- Percentile, recommendation, and analytics responses carry the evidence alongside the lap it describes. On recommendations and analytics it is absent exactly when the lap is — a car the driver holds no lap for has nothing to attribute.

### Changed

- The race-versus-uploaded comparison is made in one place instead of three. Each service previously ran its own "is the uploaded lap faster" test and kept only the winning number, which is why no response could report where the lap came from. The choice and the record of which evidence won are now a single decision, and a tie goes to the race lap — it was set against the field being ranked, so it is the better-evidenced of two equally fast laps. This preserves the behaviour all three call sites already happened to share, now as a stated rule rather than a coincidence of three separate comparisons.

## [0.7.1] - 2026-08-20

### Fixed

- **Race detail no longer presents a partial field as the whole classification.** A result names exactly one Driver, so a team entry — which races under a team's identity rather than one Customer ID — produces none, and neither does an AI entry. Both were silently dropped at ingest while still having held finishing positions, which left the classified field with unexplained gaps and lead-lap and interval context computed over fewer cars than actually raced. A Race now records how many entries it could not represent, of each kind, and the race-detail page says so beneath the results heading. A complete field carries no caveat, and a Race ingested before the counts existed reports them as unknown rather than claiming to be complete.
- The race-detail response no longer describes itself as the "full classified field." It returns the individually classified Drivers, and now carries the counts that say what is missing alongside them.

## [0.7.0] - 2026-08-19

### Added

- Race detail now shows which Split of its Race Session a race was — "Split 1 of 3" — beside Strength of Field, so a result can be read against the Split it was set in rather than against the Race Session as a whole. The tile is omitted entirely when the Split's position is unknown, rather than guessing at one.
- `CONTEXT.md` defines **Split Number** as the one-based counterpart of the zero-based **Split Index**, used only where a Split's position is shown to a reader. Storage, the API, and request parameters carry the Index; the Number exists at the display boundary alone, exactly as Race Week Index and Race Week Number are separated.

### Fixed

- **A Subsession's Split Index no longer conflates "the strongest Split" with "we don't know."** The stored value was `0` in three unrelated situations: the Subsession really was the strongest Split, iRacing supplied no Splits at all, or it supplied a list the Subsession was absent from. Index 0 is the one value carrying a strong claim — the top Split, the strongest field a Driver could have been sorted into — so overloading it made every reading of it unfalsifiable. The position is now nullable, and unknown is a distinct value that no longer reads as the strongest Split.
- **The Split Index is derived from Strength of Field rather than from the order iRacing lists Splits in.** Each entry of a Race Session's split list reports its own Strength of Field, so the position is now computed by ranking on that value, with equal Strength of Field broken by ascending subsession identifier. Nothing in iRacing's contract promised the list arrives sorted, and an out-of-order payload would previously have labelled a weak Split the strongest. A Subsession absent from its own split list is recorded with an unknown position and logged as a payload that disagrees with itself. Recorded as `docs/adr/0003-split-index-is-derived-from-strength-of-field.md`.

### Removed

- The `SplitNum` column is dropped rather than renamed, because no stored value could be carried across honestly — every `0` in it was ambiguous between three meanings. Subsessions ingested before this release read as an unknown Split position until they are ingested again; no read path consumed the column, so nothing downstream changes.

## [0.6.9] - 2026-08-17

### Changed

- ApexRacers-owned identity names now follow the domain language: `SubjectDriverContext` resolves the requesting User's Subject Driver, `DriverStatsService` assembles Driver statistics, and progression uses `DriverProgressionDto` / `DriverProgression`. Aydsko SDK types that mirror iRacing's `member_*` endpoints retain their upstream names, and no HTTP route, JSON field, or response shape changed.

## [0.6.8] - 2026-08-16

### Fixed

- Personal Best evidence now has one consistent application-wide choice across percentile detail, Week Detail's "Your pct," recommendations, analytics, dashboard summaries, and alerts. Official race laps are the default; drivers can opt in uploaded laps and optionally filter them by session type from any pace-source selector, and that choice follows them between pages until the signed-in user changes.

## [0.6.7] - 2026-08-16

### Fixed

- Claiming an iRacing Customer ID already claimed by another account now returns a non-disclosing `409 Conflict` with an actionable message instead of an opaque 500. The filtered database unique index remains the race-safe source of truth, including for concurrent claims.

## [0.6.5] - 2026-08-14

### Changed

- The `docs-updater` agent's drift-detection rules now record that `private/` is gitignored, so git history is never evidence about the maintainer-only docs. Every commit looks as though it left `private/archive.md` untouched, because none of them can touch it observably — and three consecutive sessions each skipped the completed-work log by citing the previous session's apparent skip, leaving seven shipped issues unrecorded before anyone read the file. The agent is now told to compare the archive's newest headings against recent merge history instead of inferring a cadence from a method that cannot observe the file.

## [0.6.4] - 2026-08-14

### Fixed

- The "Unique Tracks" count on My Laps counted distinct track *names*, so laps driven on all four Homestead Miami Speedway layouts reported as one track. It now counts the tracks themselves.

### Changed

- Uploaded best laps are grouped by car and track identifier instead of by the car and track display names. The names had kept the layouts apart only because iRacing happens to label every configuration distinctly today — nothing enforced it, and eight tracks are already named with a trailing space that any later cleanup would have merged. Best-lap rows on My Laps and on a car's detail page now also link to the track they were set at.

## [0.6.3] - 2026-08-14

### Fixed

- Recent races now say which track a race was run at. iRacing's history payload gives a track identifier and a name but no configuration, and only the name was kept — so a race at the Nordschleife's Industriefahrten layout and one at its Touristenfahrten layout both read "Nürburgring Nordschleife" with nothing to tell them apart. The identifier is now kept, the configuration is resolved from the local catalog the way the car name already was, and each row links to the track it was run at. A track iRacing named but the catalog has not ingested still shows its name, without a configuration.

## [0.6.2] - 2026-08-13

### Fixed

- Head-to-head track pace no longer merges different layouts at the same venue. Best laps were grouped by track name, so a lap set on Homestead's 1.50-mile oval could be compared against one set on its 2.30-mile road course and reported as faster; the eight tracks whose names carry a trailing space were also split into rows of their own. Pace is now grouped by track identifier, and each row names its configuration and links to that track.

## [0.6.1] - 2026-08-13

### Security

- Telemetry recorded by a different driver is no longer accepted as your own pace. An `.ibt` file names the driver who recorded it, and that name was previously read, shown back on the upload page, and then discarded — so a file driven by anyone could be uploaded, stored as the uploader's laps, and ranked against a field of real race results under their account. An upload whose recording driver disagrees with the iRacing customer ID linked to the account is now refused, with a message naming both and pointing at Settings. The check runs before anything is written, so a refused upload leaves nothing behind.

### Added

- Uploaded laps record the driver the telemetry named, so a lap now says whose it is. Where the file names nobody the value is stored as unknown rather than as customer 0. Uploading still works without a linked iRacing customer ID — there is simply nothing to check the file against, and the recording driver is stored either way.

### Changed

- Laps uploaded before this release carry no recording driver and cannot be backfilled, since the value was never captured. They are indistinguishable from laps whose file named no driver, and both read as "not established".

## [0.6.0] - 2026-08-13

### Changed

- **Percentile rank is now a true percentile rank.** It was previously the share of *other* drivers a driver had beaten, which meant beating everyone you were compared with reported 100 however small that group was — and a driver alone in a field, having beaten nobody at all, was also shown 100. A percentile is now computed over the whole field with the driver counted in it and drivers on an identical lap splitting the tie, so it no longer reaches 0 or 100 and a lone driver sits at the median of their field of one. Every displayed percentile changes.
- **"TOP X%" now means a placement in the field rather than the complement of a percentile.** Fastest of two drivers is the top 50%, not the top 1%. The share is computed where the field is known and carried through the API, because a percentile rank cannot be turned back into a placement once ties have been split.
- The percentile page reports the driver's actual position and field size instead of estimating them from the percentile, and no longer labels the driver count "Laps analysed" — it is drivers, one best lap each. Its field best and field median are now taken over the same field the percentile was computed against, so a driver whose uploaded lap leads the field sees a zero gap to the field best rather than a negative one.
- The recommendations page shows a percentile as a percentage. It previously rendered it as an ordinal — a 92.3 percentile read as "92.3th".
- Sample size now consistently means the number of drivers in the field, counting the driver themselves. It previously counted the driver only when they had raced, so the same field meant two different populations depending on whether the lap came from a race or an upload.

### Added

- `CONTEXT.md` now defines ApexRacers' competitiveness vocabulary, separating three shapes of number that were all called a rank. A **Field** is the drivers a **Subject Driver** is measured against for one car and race week, one personal best each and the subject included; **Percentile Rank** is their share of it; **Field Position** is their place in it; **Top Share** is that position as a share of the whole field. An **Expected Percentile** averages past readings for a car the driver has not raced this week and so has no position behind it, a **Projected Lap** is a pace estimate rather than a lap anyone drove, a **Recommendation Rank** orders cars rather than drivers, and a **Standing** is a position iRacing awards. *Rank* unqualified is recorded as a term to avoid.
- Percentile responses carry the driver's field position and top share, and the analytics, dashboard, strategy, and week-detail surfaces read the share from the API rather than deriving it. Cached percentile rows store the share alongside the rank for the same reason.

### Fixed

- Cached percentile rows computed under the previous formula are cleared on upgrade. They are recomputed on the next visit; left in place they would have been blended with new readings in the running average behind car recommendations, mixing two conventions in one number.

## [0.5.20] - 2026-08-13

### Added

- `CONTEXT.md` now defines ApexRacers' track vocabulary, separating where racing happens from what is driven. A **Venue** is a physical facility that several **Tracks** may share; a Track is one drivable configuration at a Venue, addressed by its iRacing track identifier, and that identifier is the only thing that makes two lap times comparable. A **Track Name** belongs to the Venue rather than the Track — 95 of iRacing's 463 track identifiers share a name with another, so Homestead Miami Speedway is one name over a 1.5-mile oval, two road courses, and an open-wheel oval — and is never an identity. A **Configuration Name** is frequently absent, which costs no identity. A **Retired Track** keeps its identifier and everything driven at it.
- A second architecture decision record, documenting why track identity follows iRacing's track identifier — so a rebuilt or rescanned layout is a different Track rather than a continuation of the old one — and what follows from that: a driver's history at a venue splits when iRacing rebuilds, venue is not a stored concept, and grouping on a track name silently merges unrelated layouts.

## [0.5.19] - 2026-08-13

### Added

- `CONTEXT.md` now defines ApexRacers' lap-evidence vocabulary, separating how a lap reaches the product from what is chosen out of it. A **Race Lap** comes from iRacing's results and belongs to a **Driver**; an **Uploaded Lap** exists only because a **User** submitted the **Telemetry Upload** that recorded it, and the driver behind it is claimed by the file rather than established. A **Timed Lap** is one that produced a time and a **Clean Lap** one driven without an incident — **Pace** is summarized over Clean Laps, while best-lap selection is not, so a best lap may carry an incident. On top of those sit three bests that were previously one overloaded phrase: a **Race Best** (fastest Race Lap in one car during one race week), an **Uploaded Best** (fastest Uploaded Lap for one car at one track configuration), and the **Personal Best** — the fastest lap known for a **Subject Driver** from whichever evidence the User has allowed to count, and the lap that gets ranked against a field. *Personal Lap* and *Best Lap* are recorded as terms to avoid.

### Fixed

- Contributor guidance no longer describes a stored personal lap as "the user's personal best per track+car". Each row is one uploaded lap — every timed lap of a telemetry upload — and the corrected entries in `AGENTS.md`, the database specialist's schema reference, the .NET and code-review agent guides, and the public feature list now also record that the shared per-car-and-track projection sees uploaded laps only, so what it returns is an uploaded best rather than a personal best.

## [0.5.18] - 2026-08-13

### Added

- `CONTEXT.md` now defines ApexRacers' race-session vocabulary and, for the first time, the cardinalities between its levels: a **Race Session** is one scheduled timeslot that divides into one or more **Splits**; each Split is exactly one **Subsession**, so a Subsession never contains Splits; and each Subsession runs one or more **Sim Sessions** in sequence, of which the race segment is number 0. A **Race** is a Subsession whose **Event Type** is a race, and is the word used in URLs and driver-facing copy. A **Race Result** names exactly one **Driver**, so a team entry racing under no Customer ID produces none. **Split Index** is zero-based and ordered by **Strength of Field** descending, with no one-based counterpart because Splits are never shown to drivers. *Session* and *Event* are recorded as terms to avoid, each naming more than one level of the hierarchy.

### Fixed

- Contributor guidance no longer describes a subsession as "one race session". A subsession is one split *of* a race session, and the corrected entries in `AGENTS.md` and the database specialist's schema reference now also record that only the race sim session's results are stored, that only race event types are ingested, that the stored split number is a value ApexRacers derives rather than one iRacing supplies, and that the results key assumes a customer ID and therefore cannot represent a team entry.

## [0.5.17] - 2026-08-13

### Added

- `CONTEXT.md` now defines ApexRacers' identity vocabulary, separating an ApexRacers **User** from an iRacing **Driver** and naming the relationship between them: a **Claimed Identity** is the Driver a User asserts is them (at most one each way, asserted rather than proven), a **Verified Identity** is one proven by an iRacing sign-in, a **Subject Driver** is whoever a page or calculation represents, and a **Demo Driver** is resolved as the Subject Driver on the demo surface without becoming a claim. *Member* and *Customer* are recorded as iRacing's own words, retained only where a name mirrors their API.
- `docs/adr/` with its first architecture decision record, documenting why Drivers are referenced by iRacing Customer ID rather than modelled as a local entity, and what follows from that — snapshotted driver names, no database-level guarantee that a Customer ID is real, and race data surviving deletion of the account that claimed it.

## [0.5.16] - 2026-08-13

### Added

- `CONTEXT.md` domain glossary defining the shared racing vocabulary — Series, Season, Active Season, Current Season, Upcoming Season, Race Week, Race Week Index, Race Week Number, and Current Race Week.

### Fixed

- The season backing a series is now selected by which season's first race week began most recently, instead of by the newest active year-and-quarter. iRacing marks the incoming season active before racing starts, so schedule, standings, strategy, week, percentile and recommendation data could all read an upcoming, empty season while the current quarter was still running. The season drivers are actually racing now stays current through its final week and the inter-season gap, and hands over on the date the next season's first race week begins — even when upstream active flags overlap or change.
- The series browser now shows one card per series instead of one per active season, so a series no longer appears twice during a season changeover. The card's race week, track, car count and driver count are computed from the selected current season alone.
- Driver-facing race week labels are now one-based across the series browser, schedule, week detail, percentile header, strategy header, breadcrumbs, race-now board, dashboard and profile, so the first week of a season reads as "Week 1" rather than "Week 0" (previously only the qualifying standings selector was correct). API payloads, request parameters, cache keys, persistence and route parameters keep iRacing's zero-based race week index.

## [0.5.14] - 2026-08-12

### Changed

- Backend database tests now combine fast relational SQLite coverage with mandatory isolated PostgreSQL integration coverage for provider-specific `DateTimeOffset` queries, refresh-token constraints and rollback, and refresh-token-issuing auth flows. The EF InMemory provider has been removed; running the full backend suite now requires Docker.

### Security

- Pinned Testcontainers' transitive SSH.NET dependency to 2026.0.0, removing the high-severity recursive-download path-traversal vulnerability from the backend test toolchain.

## [0.5.13] - 2026-08-12

### Changed

- Backend tests now run xUnit natively on Microsoft Testing Platform v2, with direct filtering, built-in Microsoft code coverage, and current Visual Studio Test Explorer / VS Code C# Dev Kit integration. CI now retains stable TRX and Cobertura artifacts while preserving the existing >85% line and branch gates; the legacy VSTest SDK/adapter, Coverlet collector, and `dotnet-coverage` workflow have been removed.

## [0.5.12] - 2026-08-12

### Changed

- API documentation now uses ASP.NET Core's built-in OpenAPI generation with Scalar's development-only interactive reference, replacing the full Swashbuckle dependency while preserving the `ApexRacers API` v1 document contract.

## [0.5.10] - 2026-08-12

### Removed

- Removed the redundant explicit Autoprefixer PostCSS plugin and direct development dependency; Tailwind CSS v4 already handles vendor prefixing through `@tailwindcss/postcss`.

## [0.5.9] - 2026-08-12

### Changed

- Frontend tests now use `@testing-library/jest-dom` 7.0.1, keeping the test assertion tooling on its latest compatible patch release.

## [0.5.5] - 2026-08-10

### Fixed

- The Changelog Version CI check no longer fails pull requests it is meant to exempt. A pull request that adds no new dated changelog section — dependency bumps, docs-only work — is supposed to pass immediately, but the check reported a spurious version-drift error on every one of them, blocking otherwise-green branches until the section was pointlessly renumbered.

## [0.5.4] - 2026-08-10

### Changed

- The frontend compiler has moved from TypeScript 6 to the stable TypeScript 7 native implementation, aligning builds with the type-aware Oxlint backend already adopted in v0.5.3.

## [0.5.3] - 2026-08-10

### Changed

- Frontend linting now runs entirely on Oxlint, including its TypeScript 7-powered type-aware backend and native React compiler analysis. ESLint, typescript-eslint, and their plugin stack have been removed; existing async and type-assertion findings were tightened as part of adoption, Playwright/E2E files now participate in the Node tsconfig, and overrides are limited to test-mock conventions plus the dynamic dependency contract in `useResource`.

## [0.5.2] - 2026-08-10

### Changed

- Read-only page data now uses one resource lifecycle for loading, typed unlinked-account responses, failures, stale-result suppression, and real network cancellation. Optional overlays declare their empty fallback at the request boundary, while user-facing resources render a shared loading/error/link-account presentation. Shared card elevation and scan textures also moved to theme-aware CSS utilities instead of being copied through page-local style objects.

### Fixed

- Driver-profile failures now render an actionable error instead of silently removing the stats section, and failed series requests on Analytics and Recommendations no longer masquerade as a valid empty-series response.

## [0.5.1] - 2026-08-10

### Changed

- Percentile badges and labels now share one conversion from a raw percentile rank to the displayed top-percent value. Pages pass the rank through unchanged, while the shared formatter owns rounding and the minimum `TOP 1%` clamp, preventing the week-detail and percentile-result displays from drifting apart at boundary values.

## [0.5.0] - 2026-08-09

### Changed

- The `/ship` workflow now evaluates the complete release impact before choosing a version: incompatible changes start a major line, backward-compatible capabilities start a minor line, and fixes or maintenance stay on the current line for the standard build increment. Major and minor decisions update both npm version files before the shared version script computes the exact tag.

## [0.4.55] - 2026-08-09

### Fixed

- Flag-gated iRacing routes no longer flash the Coming Soon page while feature flags are loading or the signed-in owner changes. The flag context now distinguishes unresolved state from a resolved disabled flag, failures settle ready and fail closed, and the route guard renders nothing until the current owner has a result. A single `useIracingSurface` hook now owns the `iracing-live`-or-`iracing-demo` rule used by navigation and driver/profile surfaces, preventing those consumers from drifting.

## [0.4.54] - 2026-08-09

### Fixed

- Demo cache rows now share one owned sentinel-range contract across the Seeder, verifier, API cleanup, and production purge SQL. The SQL lower bound is an explicit UTC `timestamptz` instant rather than a session-time-zone-dependent date, and routine cache cleanup explicitly preserves every row in the sentinel range even if its cutoff advances beyond year 9000. Tests pin the below/at/above boundary, the exact SQL operator and UTC value, and preservation of both threshold and writer-sentinel rows.

## [0.4.53] - 2026-08-09

### Changed

- Refresh-token issuance, rotation, revocation, active-token capping and retention cleanup now share one lifecycle owner and one injected clock. A token is active only while it is unrevoked and strictly unexpired; issue and rotation use the same random-token/hash factory, rotation persists the old-token revocation and replacement atomically, and raw credentials are returned to the caller without ever being stored. Exact-expiry, five-token cap, rotation exemption, revoke-all and purge boundaries now have direct database-backed coverage.

## [0.4.52] - 2026-08-09

### Changed

- The ingestion worker now delegates season, schedule, subsession and track-state persistence to focused modules instead of owning roughly fifty SDK-to-database field mappings inline. Persisted track state crosses the SDK boundary through an owned snapshot, so SDK model drift is isolated to one mapper rather than leaking into stored JSON. The extracted mapping and insert/update behavior now have direct field-level and database-backed coverage while the worker remains an orchestration shell.

## [0.4.51] - 2026-08-09

### Changed

- Authenticated iRacing endpoints now share one tested member-identity contract for optional personalization versus required linked-account data. The nine required-link controller paths no longer each reinterpret `null` and `0`; `MemberContext` owns that decision and the middleware preserves the existing `409` `{ code, message }` response used by the web client. Expected unlinked-account requests remain ordinary request warnings rather than producing a second exception warning with a stack trace.
- Feature-flag role eligibility now has one owner shared by the public flag list and the demo-driver identity override, so both paths apply the same enabled/minimum-role rules. The demo-aware identity path also drops from three database queries to two.

### Security

- Unknown or corrupt feature-flag minimum roles now fail closed instead of inheriting Standard-tier eligibility, while valid role names remain case-insensitive.

## [0.4.50] - 2026-08-09

### Changed

- Documented the percentile page's behaviour under the demo flag, which was missing from the demo-caveats list alongside the existing `/analytics`, race-guide and `/compare` entries. Under `iracing-demo` the page shows its manual customer-ID form rather than resolving the demo driver automatically, because the percentile endpoint deliberately accepts a caller-supplied customer id so the page can look up *any* driver, and the demo-aware resolver is deliberately not on that path. A demo user has no real iRacing customer id, so the JWT claim the page reads first is absent and it falls through to the form — entering `100001` shows the demo driver. **This is accepted behaviour, not a defect**; the omission from the caveats list was the actual problem, since it read as a bug to anyone comparing the page against the others. Noted explicitly so it is not "fixed" by routing the endpoint through the demo-aware resolver, which would remove the ability to look up another driver.

## [0.4.49] - 2026-08-09

### Changed

- The bearer-token settings are now bound once and shared by both sides of the contract. The issuing side and the validating side each read `JWT_ISSUER` and `JWT_AUDIENCE` and each carried their own copy of the fallback literals, with issuer and audience validation both switched on. Changing one default would have made every token this API mints be rejected by this same API — a total-auth outage from a one-word edit, with no compile error to catch it. `JwtSettings` also owns deriving the signing key, because both sides previously did their own UTF-8 encoding of it, making that a third thing that had to match. The null-forgiving cast on the signing key in `AuthService` is gone: the settings validate it on bind, matching what startup already did.

### Fixed

- Closed the test gap that made the above invisible. The auth suite set neither `JWT_ISSUER` nor `JWT_AUDIENCE`, so the issuing and validating sides both ran on their defaults and agreed by accident rather than by construction — a divergence between them would have passed every test. There is now a round-trip check that issues a real token through the auth service and validates it with the exact parameters startup builds, deliberately using **non-default** issuer and audience values so agreement has to come from the shared binding. Three negative cases (mismatched issuer, audience and signing key) confirm the positive ones are not passing vacuously. Verified by simulating the outage: changing the issuer in the issuing path to `ApexRacers.API` — one letter cased differently — now fails two tests, where previously nothing in the suite would have noticed.

## [0.4.48] - 2026-08-09

### Changed

- Resolving "which season and week does this series mean right now" now has one owner. The active-season lookup and its exception wording were written verbatim three times, the series-name lookup three times, and the active-week lookup with its Year/Quarter tie-break four times. `SeasonQueries` holds them as composable query fragments rather than methods returning a fixed record, because the duplication was in the filter and the ordering rather than the shape — each of the four week lookups projects different columns, so a record would have forced every caller to fetch the union of them and given up the projection pushdown. The Year/Quarter ordering is the load-bearing part: a series can have more than one season flagged active during a changeover, and getting the order wrong silently reads last quarter's data.
- **"Which week is the season in" had two different answers, and now has one.** The series list took the week with the latest start date; the standings page took the highest week number. Those coincide only while start dates and week numbers run in the same order, which nothing enforces — a duplicated or out-of-order start date would have made the two pages disagree about what week it is, with no shared code to fix. `ApexRacers.Core.SeasonCalendar` settles it as start date first, week number only to break a tie: strictly more defined than either original and identical on well-ordered data.
- What happens *before* a season starts is deliberately still the caller's choice, because the two surfaces want different things and both are right — the series list shows a blank cell, while the standings page has to render some week and falls back to the first. Both behaviours are unchanged.
- `SeriesService` now runs three queries instead of one containing six correlated subqueries per row. It repeated the same "weeks that have started, latest first" subquery six times over, and expressed the current-week rule in SQL where it could not be shared with the standings page answering the same question; resolving the week once fixes both.
- **No behaviour changes.** The 513 pre-existing tests passed against the refactor before any new test was added. The current-week rule now has direct coverage — previously it was reachable only through a three-week database fixture on one side and a full query projection on the other.

## [0.4.47] - 2026-08-09

### Changed

- The personal-best projection now has one owner, `PersonalBestQuery`. The same twenty-line query — project the lap rows, materialize, group by car and track configuration, then aggregate into `PersonalLapDto` — was written three times, for the My Laps page and the car and track catalog detail pages, differing only in the filter and the sort. `PersonalLapDto` is a positional record with seven fields, so adding one meant editing three places, and a mis-ordered argument at any of them would have been a runtime data bug rather than a compile error. Callers now pass their already-scoped query and the ordering they want.
- Two invariants that all three copies carried, and that none of them stated, now belong to the module. **Only valid laps count**: the `IsValidLap` filter is applied inside, so a caller cannot omit it and quietly report an invalidated lap as a personal best — a rule that previously existed as three lines of code and, as it turns out, zero tests, since nothing in the suite had ever seeded an invalid lap. And **the grouping must not be pushed into SQL**: its key spans navigation properties alongside the aggregates, which neither Npgsql nor SQLite can translate, so getting it wrong throws at runtime instead of failing to compile.
- Ordering is a required argument rather than something the caller applies afterwards. Grouping produces no guaranteed order, so leaving it optional would turn an omission into a silently arbitrary result; requiring it makes the choice explicit at each of the three call sites.
- **No behaviour changes.** The 505 pre-existing tests passed against the refactor before any new test was added. Also removed two pieces of dead code left behind by the 0.4.44 cache-key change: `DemoCacheSeeder`'s now-unused `IRatingChart` field and its SDK import.

## [0.4.46] - 2026-08-09

### Changed

- The field-percentile rank now has one owner, `ApexRacers.Core.FieldPercentile`. The formula was written five times under **two incompatible conventions**: two sites excluded the ranked driver by customer id, three counted against a bare list of lap times with no exclusion at all. Those two conventions produce the same number today *only because `>` is strict* — a driver's own lap is never slower than itself, so leaving it in the count happens to be harmless. Changing any one site to `>=`, to count a tie as beaten, would have made the unfiltered sites start counting the driver as slower than themselves while the filtered ones stayed correct, with nothing in the type system or the tests connecting them.
- The module takes the **other** drivers' laps rather than the whole field, which removes a parameter and a branch: once the ranked driver is excluded, the "is the driver in the field?" distinction disappears, because the old `driverInField ? total - 1 : total` denominator is just "how many other drivers are there" in both arms. The exclusion is now the first thing the signature asks for instead of something each caller has to remember — and it is not cosmetic, since a driver's own lap can be *slower* than the value being ranked when a personal lap supersedes their race result, in which case leaving it in the field counts as one more driver beaten.
- `FieldPercentile.MedianOfSorted` replaces three copies of the same even/odd midpoint code. The sorted precondition is stated in the name rather than enforced, because all three callers already sort for other reasons.
- **No behaviour changes.** The refactor is equivalent at all eight call sites; the 493 pre-existing tests passed against it before any new test was added. The arithmetic is now covered directly rather than only through full database fixtures — the percentile service tests previously documented it in comments precisely because it could not be asserted any other way.

## [0.4.45] - 2026-08-09

### Changed

- The two iRacing unit converters are now one module, `ApexRacers.Core.IRacingUnits`. The same Fahrenheit/Celsius and mph/m·s⁻¹→km/h conversions were written twice — once beside the subsession read path, once beside the schedule read path — each carrying the identical doc-comment ("0 = Fahrenheit, otherwise Celsius. Pure + testable") and each with its own tests. Both sets passed, because each was written against the copy it sat beside: the arithmetic was tested, but the load-bearing knowledge (the unit encoding, the constants) was stored twice. **No behaviour changes** — the two implementations differed in whether the already-metric branch rounded, but `Math.Round` on the integer input that branch received is a no-op, so the divergence was latent rather than live and no wrong temperature was ever served.
- `Subsession.WeatherJson` and `Week.WeatherSummaryJson` now hold owned `WeatherSnapshot`/`WeatherForecastSnapshot` records instead of raw Aydsko SDK types. The project's rule — cache mapped DTOs, never raw SDK types, because their wire shape drifts and they carry `[Obsolete]` fields — was enforced on the `ExternalDataCache` path but not on the persisted one, which is strictly worse: cache rows expire within 24 hours, but these persist forever and a subsession is ingested exactly once. An SDK upgrade renaming a `[JsonPropertyName]` would make every historical row deserialize into a default-valued object — a *successful* parse with zeros, not an exception — so the readers' `catch (JsonException)` would never fire and every historical race would silently report 0 °C. `ResultsWeather` already ships alias pairs (`TempValue`/`TemperatureValue`, `RelHumidity`/`RelativeHumidity`), which is that drift mid-flight.
- The snapshots pin their JSON property names to the SDK's existing snake_case wire names rather than inventing PascalCase ones. **Every row already written stays readable — no migration or backfill is required** — while ownership of the format moves from the SDK to this codebase. A wire-shape change now surfaces as a compile error in the new pure `WeatherIngest` mapper (the seam where the SDK stops, mirroring `CatalogIngest`) instead of as silent zeros years later. Neither read path imports an Aydsko namespace any more, and the demo seeder — previously a fourth author of the SDK shape — builds the snapshot too.

### Fixed

- Added the round-trip coverage this mapping never had: SDK wire type → owned snapshot → JSON → read path, for both weather blocks. The mapping previously lived inline in the ingestion worker, which is excluded from coverage as an I/O shell, so the code most likely to break on an SDK upgrade was the code nothing verified. Two further tests read byte-for-byte legacy payloads to hold the persisted contract; verified by mutation, where renaming a single `JsonPropertyName` fails both the format assertion and the legacy read.

## [0.4.44] - 2026-08-09

### Changed

- The iRacing cache key now has one owner, `IRacingCacheKeys`, returning a `CacheSpec(Key, Ttl)` for each of the 15 key families. The key is the interface between the API read paths and the demo seeder, and it was previously a bare interpolated string authored independently in three trees — the services, `DemoCacheSeeder`, and `DemoSeedVerifier` — with test literals as a fourth transcription, kept in step by a doc-comment asking editors to "keep the two in lockstep". That comment named only two of the three authors, and not the one that actually matters: the service that reads. The arrangement had already cost a bug, where the verifier derived expected `laps:` keys with a different filter than the seeder wrote them with and demanded a key that was never seeded. Key and TTL travel together because they are one decision — passing them as separate parameters let a caller take a key from one family and a TTL from another. The per-key TTL guidance that lived in prose is now code.
- `IRacingCacheKeys.DriverSearch` owns the driver-search normalization (trim, lowercase, two-character minimum) and returns null for a term too short to search, so a caller cannot cache a search it should have refused. That rule previously lived as code in `RivalService` and as a doc-comment in the demo seed data asking the author to hand-lowercase every dictionary key, with nothing enforcing that the two matched.
- `CachedIRacingClient` takes `IDataClient?` directly instead of resolving it from an `IServiceProvider`. Nullability already expressed "credentials absent", which was the only reason for service location, so the seam now sits on `IDataClient` — where NSubstitute already operates. **Twelve test files deleted an identical private stub** that returned the same object for any requested type. `IsConfigured`, which had no production callers, is gone. `Program.cs` constructs the client by hand because the SDK client is registered only when all four iRacing credentials are present, and container auto-wiring would fail to resolve the nullable parameter rather than pass null.

### Fixed

- A cold cache could return a 500 under concurrent load. Two callers that both read-missed a key with no row yet both reached the insert, and `CacheKey` is unique, so the loser took a `DbUpdateException` that `ExceptionStatusMapper` has no case for. The most exposed instance was the public `/live` board, whose single global `race-guide` key is uncached on a cold or freshly-purged cache. `GetOrFetchAsync` now handles the conflict for the insert case only — an expiry updates an existing row and cannot collide — and returns the value the losing caller fetched. Reproduced by a test before fixing: with the guard removed it fails with `UNIQUE constraint failed: ExternalDataCaches.CacheKey`.
- Added the round-trip test the seeder suite was missing: seed the demo surface, then read it back through the **real** services constructed with no iRacing client, so a cache miss throws instead of silently falling through to a live fetch. Every other seeder test asserts a hardcoded key literal — a transcription of the format rather than a check against the code that consumes it — so a typo in a service's key would have left them all green while the demo page returned 503. Verified by mutation: pointing one service at a different key fails it. A fourth case asserts an unseeded key throws, so the others cannot pass vacuously against an empty cache.

## [0.4.43] - 2026-08-09

### Changed

- The signed-in session is now one module, `web/src/services/session.ts`, owning the token pair, the claims decoded from it, its persistence and the silent refresh behind `restore`/`adopt`/`clear`/`refresh`/`subscribe`. It previously lived in two places — `api.ts` held `_token`/`_refreshToken`/`tryRefresh` while `AuthProvider` held `user.token`/`refreshTokenRef` and the IndexedDB writes — kept in step by five imperative setters called from ten sites plus two global callback slots. Neither half was a pass-through, so neither could simply be deleted: they were one concept wearing two hats, and the bug surface was the handshake between them, which nothing tested. `AuthProvider` drops 197 → 134 lines and is now a thin React binding; `api.ts` drops 1031 → 975.
- Storage sits behind a `KeyValueStore` seam with two real adapters: IndexedDB in the app, in-memory in tests. The refresh transport is injected too, so `session.ts` has no dependency on `api.ts` — and, more importantly, the refresh call cannot be routed through the intercepting HTTP client, which would call back into `refresh()` on a 401 and recurse.

### Fixed

- Registering a second `AuthProvider` silently disabled the first. `onTokenRefreshed`/`onSessionExpired` were single callback slots, so the last registration won globally and there was no way to deregister — meaning a React StrictMode double-invoke, a multi-provider test, or an unmounted provider all left the app listening on the wrong instance. `subscribe()` now keeps a list and returns an unsubscribe, which `AuthProvider` calls on unmount.
- A request issued during app boot could get a 401 with no retry. The refresh token was installed inside a `.then()` on an asynchronous IndexedDB read, so anything that raced that read found no refresh token and skipped the silent-refresh retry entirely. `restore()` is awaitable, so callers can order themselves against it.
- `login`, `updateSession` and `logout` each wrote a different subset of the session (five things, three, and two respectively), so a caller had to know which — the shape that let the refresh token fall out of step with the access token. `adopt` and `clear` are now the only writers.
- Silent-refresh mechanics — dedup of concurrent attempts, listener notification, refresh-token rotation, and clearing the session when a refresh token is spent — are covered by 29 direct tests instead of being reachable only through an `api` method. `AuthContext.test.tsx` now drives the real session against a mocked storage adapter and asserts the provider follows, rather than reaching in to invoke a captured callback slot.

## [0.4.42] - 2026-08-09

### Changed

- Extracted the HTTP core of the web client into a new `web/src/services/http.ts`, exposed as `createHttpClient({ fetch, getAccessToken, refresh })`. Auth headers, the single silent-refresh retry on 401, RFC-7807 error mapping, the typed 409 not-linked contract and 204 handling all move behind one `request<T>` method, with `fetch` and `refresh` injected rather than reached for. `ApiError`, `IRacingNotLinkedError`, `humanMessageFor` and `throwForResponse` move with it; `api.ts` re-exports the error classes, so all ~90 existing `from '…/services/api'` imports and the entire public `api` surface are unchanged. The full 616-test suite passed against the extraction before any test was touched — this is a refactor, not a rewrite. No runtime behaviour changes.
- Token state and the refresh mechanics deliberately stayed in `api.ts`: the client asks only for the current token and whether a refresh succeeded, so session ownership is untouched. Consolidating it with `AuthProvider` is a separate change.
- Why it was worth doing: `request<T>` was private, so its 401-retry branch could only be reached *through* one of the 50-odd `api` methods. That produced ten near-identical per-verb copies of the same test (GET/POST/PUT/DELETE/postForm/postJson, each in a succeeds/throws pair) — 628 test lines exercising five lines of implementation, with six of them still named for `postJson`/`putJson`/`del` helpers that stopped existing when the client collapsed to a single `request`. Those copies are gone; `http.test.ts` covers the branch verb-independently in 28 direct tests that touch no globals and run in ~18 ms. `api.test.ts` drops 1869 → 1476 lines, `http.ts` lands at 100% statements/functions/lines, and overall branch coverage is unmoved (86.90% → 86.88%).
- Test doubles for `services/api` now go through a shared `web/src/test/apiMock.ts`, adopted by 30 of 32 files. A bare `vi.mock` factory replaces the whole module, so a page's `err instanceof IRacingNotLinkedError` check compares against whatever class the factory invented — the test then passes because it supplied both halves, proving nothing about the real contract. That is exactly how the percentile page's dead 404 branch survived two dedicated tests in 0.4.41. `mockApiModule` keeps every real export and stubs only the `api` methods, so **no hand-rolled `ApiError`/`IRacingNotLinkedError` remains anywhere in the suite** (previously 5 files) and every `instanceof` check is exercised against the real class. It also stubs *all* `api` methods rather than an enumerated subset, so adding a call to a page no longer requires editing its test's mock factory. `AuthContext.test.tsx` and `ThemeContext.test.tsx` keep bespoke factories on purpose — the first mocks module-level token setters, the second needs a capturing implementation of `updateTheme`.

## [0.4.41] - 2026-08-09

### Changed

- The `react-frontend` agent's testing rules now warn against hand-rolling a stand-in `ApiError`/`IRacingNotLinkedError` inside a `vi.mock` factory. Replacing the whole `services/api` module resolves a page's `instanceof` check against the mock's class rather than the real one, so such a test can pass for the wrong reason — which is precisely how the 404 bug below survived two dedicated tests. The rule documents the `importOriginal` spread that keeps the real error exports.

### Fixed

- The percentile page's "no race lap found" state never rendered. `PercentileCarPage` decided a 404 by string-matching `'→ 404'` against the thrown error's message, but that status-line text is only produced when the response body is **not** a JSON object. `PercentileController` returns a bare `NotFound()`, which `[ApiController]` fills in as automatic ProblemDetails, so `humanMessageFor` stops at its `title` and the message is `"Not Found"` — the substring is never present. Every genuine 404 therefore fell through to the generic error branch and showed the bare words "Not Found" instead of the dedicated empty state. It now branches on `err instanceof ApiError && err.status === 404`, using the status `ApiError` has always carried; `ComparePage` already handled its 503 this way. This is the same automatic-ProblemDetails behaviour that produced the raw-JSON login error fixed in 0.4.39 — the second bug from that one root cause.
- The two tests covering that branch could not have caught it: they mocked the rejection as `new Error('GET ... → 404 Not Found')`, a hand-written string the client never actually throws. Because `vi.mock` replaced the whole `services/api` module, the page's `instanceof` check was resolving against the mock rather than the real class, so the test asserted the author's recollection of the contract instead of the contract. The mock now uses `importOriginal` to keep the **real** `ApiError`/`IRacingNotLinkedError` exports and rejects with `new ApiError(404, 'Not Found')` — what the client genuinely produces. Verified by mutation: both tests fail against the old string-matching branch and pass against the fix.
- Twelve data-fetching effects across eight pages could update state after unmount, because they had no cancellation guard — navigating away from a page with a request in flight left the response to resolve into an unmounted component. Fixed in `SeriesPage`, `WeekDetailPage`, `PercentileCarPage`, `MyLapsPage`, `AdminPage` (both effects), `AnalyticsPage` (all three), `DashboardPage` (both, the second covering three parallel fetches), and `ComparePage`. Twenty other effects already used the `let active = true` + cleanup pattern; these had simply been written without it, which is what a convention with no owning module tends to produce.
- `ComparePage`'s debounced driver search had a subtler form of the same defect: its cleanup called only `clearTimeout`, which stops a timer that has not fired yet but does nothing about a search already in flight. It now clears the timer **and** drops a late result.
- `AnalyticsPage` typed two rejection handlers as `.catch((e: Error) => …)`. A rejection is `unknown`, so that annotation was unsound — a non-`Error` rejection would have read `.message` off whatever was thrown. Both now narrow with `instanceof` and fall back to a message.

## [0.4.39] - 2026-08-08

### Added

- Configured the repo's Superpowers-style engineering skills (`triage`, `to-tickets`, `to-spec`, `domain-modeling`, `wayfinder`, and others) with repo-specific config under `docs/agents/`: `issue-tracker.md` (issues live in GitHub Issues at jwh3times/apexracers, via the `gh` CLI), `triage-labels.md` (maps the five canonical triage roles to this repo's label strings, currently identical to the canonical names), and `domain.md` (single-context layout — one `CONTEXT.md` + `docs/adr/` at the repo root, neither of which exist yet). `AGENTS.md` gained a new `## Agent skills` section pointing to these files, and `docs/README.md` documents `docs/agents/` in the doc-ownership map.

### Changed

- Migrated the frontend router from `react-router-dom` to `react-router` v8. This is a package swap plus an import rewrite across 62 files, not a version bump: React Router v8 **dropped** `react-router-dom`, which had existed only to re-export the DOM APIs during the v6→v7 upgrade, and no 8.x of it was ever published — so the advisory below could not be cleared by bumping the package the app actually depended on. Every export in use (`BrowserRouter`, `MemoryRouter`, `Routes`, `Route`, `Outlet`, `Navigate`, `Link`, `NavLink`, `useNavigate`, `useLocation`, `useParams`, `useSearchParams`) keeps its name, and the app uses no `RouterProvider`/`HydratedRouter`, so nothing needed the `react-router/dom` subpath. v8's floors were already met (React ≥ 19.2.7 against the app's 19.2.8; Node ≥ 22.22.0 against the repo-wide 26).
- `docker-compose.yml` now raises the API's per-IP rate limits for the local stack (`AUTH_RATE_LIMIT_PERMIT_PER_MINUTE` 1000, `GLOBAL_RATE_LIMIT_PERMIT_PER_MINUTE` 10000), mirroring what `.github/workflows/e2e.yml` already sets. The documented local E2E loop — `docker compose up` then `npm run test:e2e` — drives the stack in parallel from a single loopback IP, so at the production defaults (10/min and 300/min) the limiter began returning 429 partway through the run. That surfaced as unrelated-looking failures rather than as throttling: a registration would silently stay on `/login`, and four specs failed for what appeared to be routing reasons. Both remain overridable from `.env` to exercise the limiter itself.
- Removed the `shell-quote` npm `overrides` entry added in 0.4.25. `concurrently` 10.0.4 depends on the patched `shell-quote@1.9.0` directly, so the override no longer affects resolution and only obscured the real dependency graph.
- Flipped `scripts/sync-agent-configs.mjs`'s skill direction: `.agents/skills/<name>/**` is now the authored source and `.claude/skills/<name>/**` is generated from it — the opposite of every other row in the Agent Config Sync mapping. A third-party skill installer writes to `.agents/skills/`, so a symlink at `.claude/skills/<name>` pointing back into it was the tempting shortcut to keep both trees in sync — and the actual state of this repo before this change: every installed skill except `ship` was such a symlink. Two independent failure modes rule that out. First, `readdirSync(dir, { withFileTypes: true })` reports a symlink as `isSymbolicLink()`, not `isDirectory()`, so a directory-walking generator (this one included) sees zero skill sources through it and deletes every real file underneath as "orphaned" on the next run — reproduced while building this fix: regenerating against the live symlinks silently wrote the generated banner back into the authored `.agents/skills/*/SKILL.md` sources, because the "generated" output path resolved, via the symlink, to the same file. Second, on a Windows checkout where `git config core.symlinks` is `false`, `git add` walks through the symlink and stages the target's file contents under the link's path instead of recording a link, duplicating every file rather than linking it. The generator now mirrors the whole skill directory (not just `SKILL.md`) byte-for-byte for non-Markdown assets, and injects a `# GENERATED — DO NOT EDIT` YAML-comment banner as line 2 of each generated `SKILL.md`. Added a root `package.json` exposing `npm run sync:agents` (and `-- --check`) as a thin wrapper over the existing `node scripts/sync-agent-configs.mjs` invocation.

### Fixed

- Closed two backend tests that could not fail, found by auditing for the pattern behind the E2E assertion fixed in the previous release. `RivalServiceTests.RemoveAsync_NonExistent_IsNoOp` called `RemoveAsync` against an **empty** table with no assertion, so it proved only "did not throw" — never the no-op its name claims. Confirmed by mutation: it passed against a `RemoveAsync` rewritten to delete every row in the table. It now seeds a rival first and asserts the row survives, and fails against that same mutation.
- `AuthServiceTests.RevokeAsync_UnknownToken_DoesNotThrow` had the same shape with an honest name — it asserted nothing, so it would have passed against a `RevokeAsync` that revoked every token it could find. Renamed to `RevokeAsync_UnknownToken_IsIgnoredAndLeavesValidTokensUsable`; it now holds a live session across the call and asserts that session still refreshes.
- The audit found no other instances. Playwright has no remaining negative web-first assertions (those pass the instant they are evaluated, since the state has not changed yet); every `.rejects`/`.resolves` in the web suite is awaited; and all 18 Vitest negative DOM assertions with no preceding settle point are in mock-free files testing synchronous presentational components, where they are meaningful.
- A failed sign-in showed the user a raw JSON blob instead of a message. `AuthController.LoginAsync` returned a bare `Unauthorized()`, whose automatic ProblemDetails carries only `type`/`title`/`status`/`traceId` — no `detail`. The web client's `throwForResponse` looked for `detail`, found none, and fell back to printing the response body verbatim, so a wrong password rendered `{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.2","title":"Unauthorized","status":401,"traceId":"00-fcbe51ce…"}` on screen. Login now returns `Problem(detail: "Invalid email or password.")` — deliberately ambiguous about which half was wrong, so it can't be used to enumerate accounts.
- Hardened `throwForResponse` against the whole class: a JSON **object** body with no `detail`/`message` now falls back to `title` and then the status line, never to the raw body. Plain-text bodies (e.g. the 423 lockout string) are still shown as-is, and a JSON-encoded string body is unwrapped rather than displayed with its surrounding quotes. This matters beyond login — `AuthController` alone has 8 bare `Unauthorized()` results, with more in the Achievements, Compare, and ProfileStats controllers.
- Fixed a race in the `auth.spec.ts` password-reset E2E test. It clicked **Reset Password** and went straight into `login()`, which begins with a `page.goto()` — that navigation aborted the still-in-flight POST, so the password never changed and the subsequent sign-in failed for a reason that looked nothing like the cause (it surfaced as a Kestrel `Unexpected end of request content`). The test now waits for the on-screen success state first, which also asserts the success UI renders — something nothing previously checked. Verified by holding the request open for 3s: the old form fails every time, the new one passes.
- Replaced a vacuous assertion in the same test. `expect(page).not.toHaveURL(/\/dashboard$/)`, evaluated immediately after clicking sign-in, passed the instant it ran because the URL was still `/login` — it held even when the **correct** password was supplied, so "the old password no longer works" was never actually tested. It now waits for the login response, asserts a 401, and asserts the human-readable error is visible. That missing assertion is why the raw-JSON bug above went unnoticed.
- Client disconnects are no longer reported as server errors. A browser navigating away from a page with requests in flight aborts them, which unwinds as an exception — `ExceptionHandlingMiddleware` had no case for it, so each one was logged at Error as an unhandled exception and answered with a 500 that no client remained to receive. In a local E2E run, **all 25** unhandled exceptions in the API log were disconnects: 14 Npgsql `OperationCanceledException: Query was cancelled` (wrapping `PostgresException 57014`), 10 `OperationCanceledException: The operation was canceled.`, and one Kestrel `BadHttpRequestException: Unexpected end of request content.` The same suite now records 15 of these as 499 with zero Error-level entries.
- The new pure `ClientDisconnectDetector` matches those exception types **only** when `HttpContext.RequestAborted` is signalled, so a server-side timeout or a genuinely malformed request keeps its existing 500/400 and its Error log — the cancellation token is what separates "the connection dropped" from "we failed". `ExceptionHandlingMiddleware` records a disconnect at Debug, sets **499** (nginx's "Client Closed Request"), and writes no body; `RequestLoggingMiddleware` logs 499 at Information rather than letting it fall into the `>= 400` Warning bucket. Observability-only — no response a client can still receive changes.

### Security

- Cleared the two remaining high-severity advisories failing the `npm audit (web)` job, returning it to zero vulnerabilities:
  - `react-router` updated to 8.3.0, resolving an RSC-mode CSRF bypass that allows action execution before the 400 response (GHSA-qwww-vcr4-c8h2; affects ≥ 7.12.0, < 8.3.0). The advisory only reaches applications using the unstable RSC APIs — ApexRacers is a client-side SPA (`BrowserRouter`, no framework mode, no server actions), so it was never exposed. The upgrade clears the audit gate rather than closing a reachable hole.
  - `brace-expansion` updated 5.0.7 → 5.0.8, resolving a DoS via unbounded expansion length causing an out-of-memory crash (GHSA-mh99-v99m-4gvg). Dev-only, reaching the tree through `minimatch`. The 0.4.25 bump to 5.0.7 did not clear it: the advisory's affected range was later widened to include that version.
- `brace-expansion` updated 5.0.8 → 5.0.9, resolving a further DoS via unbounded intermediate arrays that bypasses the CVE-2026-14257 mitigation the 5.0.8 bump above relied on (GHSA-rgw5-rvv9-x895; affected range 4.0.0 – 5.0.8, so the previous fix landed squarely inside it). Same dev-only path through `eslint` → `minimatch`. `npm audit fix` resolved it entirely within the existing `package.json` semver range — only `package-lock.json` changed.
- `nanoid` updated 3.3.16 → 3.3.18, resolving custom generators looping indefinitely when passed a size of zero (GHSA-2v37-7h3g-55p8; affected range < 3.3.17). Dev-only, reaching the tree through `postcss`. `npm audit fix` resolved it entirely within the existing `package.json` semver range — only `package-lock.json` changed.

## [0.4.25] - 2026-07-24

### Added

- Codex parity for the repo's agent tooling, generated from the existing Claude Code sources so the two tools cannot drift. `scripts/sync-agent-configs.mjs` renders `.claude/agents/*.md` to `.codex/agents/*.toml`, and mirrors `.claude/skills/*/SKILL.md` and `.claude/hooks/*` to the paths Codex discovers (`.agents/skills/`, `.codex/hooks/`). A `tools:` list without `Write`/`Edit` becomes `sandbox_mode = "read-only"`; `model:` is dropped, since Claude model names are not Codex model names. The generator self-validates: it round-trips each generated TOML through an independent parser to catch an escaping regression, and lints the mirrored prose for `claude`→`Codex` substitution artifacts and relative links that would break at the mirrored path depth.
- An **Agent Config Sync** CI check (`.github/workflows/agent-config-sync.yml`) that re-runs the generator with `--check` and fails a PR whose generated tree has drifted from its sources or that leaves an orphaned generated file behind.
- `.codex/config.toml`, the Codex counterpart to Claude Code's `.claude/settings.json` permissions: `sandbox_mode = "workspace-write"` + `approval_policy = "on-request"` with `network_access = true` so the .NET/npm dev loop (restore, install) works while Codex still prompts before acting outside the workspace.

### Changed

- Agent and skill prose is now tool-neutral, so the generator can copy it verbatim instead of find/replacing tool names — the previous hand-made Codex files had been produced by a blind `claude`→`Codex` substitution that emitted broken paths (`.Codex/agents/*.md`), broken doc links (`code.Codex.com`), and self-referential sentences ("the canonical guide is `AGENTS.md`; `AGENTS.md` is only a bare `@AGENTS.md` import").
- The shared agent session-start hook now gates on capability (`apt-get` present and .NET 10 absent) instead of the Claude-specific `CLAUDE_CODE_REMOTE` env var, so the one script correctly bootstraps the .NET 10 SDK under both Claude Code's web sandbox and Codex cloud, and no-ops on local machines. Codex exposes no cloud/remote indicator to key off, and the capability gate needs none.

### Security

- Cleared both high-severity advisories failing the `npm audit (web)` job, which is now back to zero vulnerabilities. Both dependencies are dev-only and never shipped to users:
  - `shell-quote` forced to the patched `^1.9.0` via an npm `overrides` entry, resolving a quadratic-complexity DoS in `parse()` (GHSA-395f-4hp3-45gv). The advisory reaches the tree through `concurrently`, which exact-pins `shell-quote@1.8.4` on its 10.x line, so no bump of `concurrently` could resolve it; the override keeps `concurrently` current instead of downgrading it to 9.2.4 as `npm audit fix --force` proposes.
  - `brace-expansion` updated 5.0.6 → 5.0.7, resolving a DoS via exponential-time expansion of consecutive non-expanding `{}` groups (GHSA-3jxr-9vmj-r5cp). It reaches the tree through `eslint` → `minimatch`.

### Fixed

- Pinned the app's base sans-serif font (`--font-sans` → Inter) so the default typeface no longer inherits Tailwind's Preflight default, whose value changed in `tailwindcss` 4.3.3 and shifted rendering on every element that sets no font family of its own (notably the public landing, terms, and privacy pages).
- Pinned the base monospace font (`--font-mono`) to the generic stack it already resolved to, so — like `--font-sans` — it is app-owned and immune to future changes in Tailwind's Preflight default. No visual change; purely defensive.
- Fixed the public Terms of Service and Privacy Policy pages, whose title and body text used typography utility classes (`font-display-sm`/`text-display-sm` and `font-body-md`/`text-body-md`) that have no matching design-system tokens and therefore emitted no CSS — the text rendered with no defined size or font family. Remapped the page titles to the shared `.text-page-title` style and the body copy to the existing `body-lg` token.

## [0.4.15] - 2026-07-16

### Added

- Public documentation taxonomy, feature overview, and high-level roadmap pages under `docs/`.
- Structured per-request logging middleware (method, path, status code, elapsed time, client IP; log level scales with status), complementing the Application Insights codeless auto-instrumentation already active on the API App Service.

### Fixed

- Per-IP rate limiting now partitions by the real client IP behind the App Service front end (via the `ASPNETCORE_FORWARDEDHEADERS_ENABLED` forwarded-headers app setting), instead of collapsing all clients into one shared bucket.

### Changed

- Public and agent docs now separate public setup/product guidance from maintainer-only planning, deployment, and security runbooks.
- Main-branch release automation now creates standard SemVer `<major>.<minor>.<build>` tags and GitHub Releases, auto-incrementing the build per major/minor line while preserving intentional `x.y.0` bumps.
- Contributor workflow: added a `/ship` skill (`.claude/skills/ship/`) that refreshes docs, rolls `[Unreleased]` into a CHANGELOG section dated for the version the merge will mint, runs the fast checks (Prettier, ESLint, `npm run build`, `dotnet build`), and opens or updates the PR. The mint version now comes from a single `scripts/next-version.sh` helper that the release workflow (`version.yml`) also calls, and a new **Changelog Version** CI check (`.github/workflows/changelog-version.yml`) fails a PR whose dated CHANGELOG section has drifted from that version. This replaces the per-turn docs-freshness Stop hook, which has been removed.

## [0.3.0] - 2026-07-04

### Added

- Baseline security response headers on every API and SPA response (content-type sniffing protection, frame denial, referrer and permissions policies, HSTS over HTTPS) via a unit-tested middleware.
- Global per-IP API rate limit (300 requests/minute, fixed window) as a safety net in front of every endpoint; the stricter per-IP auth limit is unchanged.
- Health endpoints: `/healthz` (liveness) and `/ready` (database readiness), both anonymous and exempt from rate limiting.
- CI dependency-vulnerability audit workflow (npm audit + `dotnet list package --vulnerable`), running on PRs and weekly; non-blocking for now.
- `/admin` accessibility audit in the E2E suite — the panel is provisioned by promoting an in-test-registered user to Admin, then audited with axe-core (zero WCAG 2.1 A/AA violations).
- Seeder `--ci` mode that seeds a fully synthetic catalog (no captured iRacing response objects required) and auto-applies pending migrations, enabling demo-data seeding in CI.
- Accessibility (axe-core WCAG 2.1 A/AA) audits across all 18 iRacing-gated routes, rendered against synthetic demo data in CI.
- `/analytics` first-visit empty state now offers a "Compute my percentiles" action that computes and populates percentile data inline, instead of requiring a prior visit to Recommendations.
- Typed `ApiError` (carrying the HTTP status) in the frontend API client, and a guided "search unavailable" hint on `/compare` that distinguishes a 503 (search backend unavailable) from "no drivers matched" — with demo mode naming the searchable sample drivers.
- Seeder `--verify-demo` / `--verify-teardown` gates — mechanical exit-code checks that the demo surface is fully seeded (a prod `iracing-demo` rollout precondition) or fully torn down (the M2 purge check); `--demo` now self-verifies at the end.
- E2E functional specs — logout/session-protection and password-reset (via the Development token echo) auth flows, and `.ibt` telemetry upload → My Laps — plus a feature-flag gating spec that restores the ComingSoonPage axe audit (asserting gated routes render synthetic demo content when the flag is on, and ComingSoon when off).
- Anonymous/guest feature-flag read: `GET /api/feature-flags` is now public and returns the enabled Standard-tier flag set to signed-out visitors (a GA prerequisite so flag-gated public pages render for guests once `iracing-live` is enabled); the frontend flag provider fetches under a `guest` owner.
- A `--color-gold` design token (Tailwind `text-gold`/`bg-gold`/`border-gold`/`shadow-gold`) replacing hardcoded `#FFD700` across the analytics/profile/settings UI.
- CI-only Playwright visual-regression suite for the stable public pages (`/`, `/login`, `/terms`, `/privacy`) with committed Linux/Chromium screenshot baselines, refreshable via an `e2e.yml` `workflow_dispatch` input.

### Fixed

- Extended light/dark WCAG 2.1 AA link-distinction — a persistent `underline` on inline accent links —
  across Profile, Progression, Analytics, Recommendations, Races, Percentile, and Compare (WCAG 1.4.1);
  extended full-strength muted-text contrast (`on-surface-variant`) to Admin, Series, and Percentile
  (WCAG 1.4.3); and added `/reset-password` and `/verify-email` to the axe audit set.
- Corrected the PR-template coverage checklist figure (80% → 85%) and two stale demo-gating code comments
  (Dashboard/Profile fetch guards reference the live-OR-demo flag check they actually use).
- Admin panel role and minimum-role dropdowns now have accessible names (WCAG 2.1 select-name); the /admin E2E axe audit enforces this.
- Accessibility on iRacing-gated pages — replaced hardcoded red iRating/SR deltas with the semantic error token (darkened for light-mode AA contrast) on Progression, Races, Race Detail, and Compare, and removed a low-contrast opacity on the Strategy weather line.
- `/live` race board no longer shows misleading absolute start times for perpetually-live (sentinel/stale) sessions — a session "live" for over 24 hours renders `—` instead of a bogus start time.

### Changed

- Pinned the local pgAdmin image to a specific version tag (was `latest`) so Dependabot can track it.
- The per-IP auth rate limit is now configurable via `AUTH_RATE_LIMIT_PERMIT_PER_MINUTE` (default 10, unchanged in production).
- The global per-IP rate limit is now configurable via `GLOBAL_RATE_LIMIT_PERMIT_PER_MINUTE` (default 300, unchanged in production).

### Removed

- Retired `docs/IMPLEMENTATION_PLAN.md` — a committed roadmap snapshot now reconciled into the
  maintainer's local planning docs.
- Deleted the stale GT3 SQL seed scripts (`seed_gt3_series.sql`, `remove_gt3_seed.sql`) — they targeted
  the pre-June-2026 `LapTimeEntries` schema and no longer run; the Seeder's `--ci` mode replaces them.
- Removed the dead, unused `.tier-badge-gold` / `.tier-badge-green` CSS utility rules (zero usages).

## [0.2.0] - 2026-06-30

### Added

- Axe-core (`@axe-core/playwright`) accessibility audits in the Playwright E2E suite — asserts zero
  WCAG 2.1 A/AA violations across the public + authenticated page set (5 public + 7 authed pages);
  runs in the existing non-blocking E2E workflow.

### Fixed

- Light-mode color contrast now meets WCAG 2.1 AA — darkened the cyan accent tokens
  (`primary-container`, `primary-fixed-dim`, `primary`, `secondary-fixed-dim`, and companion fill/ink
  tokens) in the `html.theme-light` / `prefers-color-scheme: light` overrides in `index.css`; dropped
  the low-opacity modifier on hero stat captions and footer text; and added a persistent underline to
  inline links on the Privacy, Dashboard, My Laps, and Profile pages. Dark-mode accent colors are unchanged.

## [0.1.0] - 2026-06-30

The first feature release since the initial production deployment. It lands the
full iRacing member/race/competition feature set, the launch-gating and demo-data
preview system, account-security and transactional-email improvements, and a
substantial testing and tooling uplift.

> **Note:** every iRacing-data-backed feature ships behind the seeded-disabled
> `iracing-live` feature flag and is non-functional in production until iRacing
> service-account OAuth credentials are available. See the project roadmap.

### Added

#### iRacing member, race & profile insights

- **Progression** — per-category iRating, Safety Rating, CPI, and Time Trial
  ratings, with iRating history.
- **Driver profile** — enriched profile with identity, per-category license
  badges (with safety rating), career stats, a this-year summary, and recap
  favorites.
- **Race history** — recent official races, with car names resolved from the
  local catalog.
- **Race detail** — the full classified field for a subsession (public), plus an
  authenticated per-lap pace trace.
- **Achievements** — an awards/trophy case on the profile.

#### Schedule, records & competition

- **Season schedule** — active-season schedule with track, weather, and
  Balance-of-Performance per week, plus a personal-best overlay.
- **World records & leaderboards** — fastest car+track lap overlays and a global
  top-200 leaderboard by license category.
- **Standings** — championship, time-trial, and qualifying standings per car
  class (qualifying lap times parsed directly from result chunk files).
- **Race Now guide** — a board of official sessions starting in the next few
  hours.

#### Head-to-head, catalog & strategy

- **Compare & rivals** — driver-vs-driver head-to-head, plus following rivals
  (add/remove/search/suggestions).
- **Catalog explorer** — a browsable car and track catalog with detail pages and
  a "your best laps" overlay.
- **Strategy briefing** — per-week track/pit, weather risk, and per-car BoP +
  shift analysis (public; personalizes when signed in).

#### Accounts & security

- **Password management** — authenticated password change, plus public,
  enumeration-safe forgot/reset password with email-delivered links.
- **Verified email change** — a request → emailed confirmation link → confirm
  flow, with a security notice sent to the old address; active sessions are
  revoked on change.
- **Transactional email** — delivery via Azure Communication Services, with a
  logging fallback when unconfigured.
- **Refresh-token cap** — active refresh tokens are capped per user, revoking the
  oldest past the cap.

#### Launch gating & demo data

- **iRacing-live feature flag** — gates the entire iRacing-dependent surface;
  gated routes render a "Coming Soon" page and their nav items hide until the flag
  is enabled (no redeploy required to flip it).
- **iRacing demo preview** — an `iracing-demo` flag plus a synthetic-data seeder
  (`--demo`) that lets the full product be previewed without live iRacing
  credentials.

#### Platform

- **On-demand iRacing data layer** — a cached client over the iRacing API
  (`CachedIRacingClient` + `ExternalDataCache`) memoizing mapped DTOs with
  per-call TTLs, plus background cleanup of long-expired rows.
- **RFC-7807 error contract** — unhandled exceptions are returned as
  `application/problem+json` with a consistent status mapping.
- **Typed "iRacing not linked" response** — iRacing-linked endpoints return a
  typed `409` when the caller has not linked a customer ID.

#### UI & dashboard

- A support page, top-nav breadcrumbs, a dashboard KPI row, a notifications bell
  with client-derived alerts, a collapsible sidebar/icon rail, and a "Your pct"
  column on week detail.

#### Testing & tooling

- **Playwright E2E** — a harness with a register→dashboard smoke test and a
  non-blocking per-PR E2E CI workflow.

### Changed

- Test coverage gates raised from 80% to 85% (backend line and branch; frontend
  statements, branches, functions, and lines).
- Users are now restricted to a single role at a time (highest tier wins;
  enforced by a database unique index).
- Profile updates no longer change email directly — email changes go through the
  verified email-change flow.
- Backend tests now run against in-memory SQLite (a real relational provider) to
  validate SQL translatability.
- The frontend moved to the repository root and adopted a feature-based
  structure, with tests colocated alongside their modules.
- Numerous dependency updates across npm, NuGet, and GitHub Actions (grouped
  Dependabot).

### Security

- Local development stack ports are bound to `127.0.0.1` instead of all
  interfaces.
- Password reset revokes all of a user's active refresh tokens; reset and
  verification tokens are never logged.

## [0.0.1] - 2026-06-16

Initial release — the version currently deployed to production
(<https://apexracers.gg>).

### Added

#### Platform

- Lap time percentile tracking and car recommendations for iRacing weekly series.
- ASP.NET Core Web API with use-case-oriented controllers backed by focused
  service classes.
- PostgreSQL persistence via EF Core, with the full iRacing catalog modeled
  (series, seasons, weeks, tracks, cars, car classes, subsessions, and results).

#### Authentication & accounts

- User registration and login issuing JWT access tokens and rotating refresh
  tokens.
- Refresh token rotation, logout/revocation, profile updates, and theme
  preference persistence.
- iRacing OAuth 2.0 callback handling.
- Role-based access control with an `AdminOnly` policy.

#### Features

- **Series** — browse active weekly series.
- **Week detail** — cars and aggregate lap stats for a series week.
- **Percentile** — a driver's lap time percentile for a specific car and week,
  computed and cached.
- **Recommendations** — ranked car recommendations for the authenticated user.
- **Analytics** — per-car percentile history and stats.
- **Telemetry** — iRacing `.ibt` file upload with lap extraction, plus personal
  best laps per track and car.
- **Admin** — user role management and feature flag CRUD.
- **Feature flags** — per-user flag evaluation based on role.

#### Data ingestion & seeding

- Standalone ingestion background worker that pulls data from the iRacing API
  via `Aydsko.iRacingData`.
- Idempotent CLI seeder that loads catalog data and generates synthetic lap time
  data across all series for a usable UI without live data.

#### Frontend

- Vite + React + TypeScript single-page app with a typed API client.
- Public marketing landing page, login, terms, and privacy pages.
- Authenticated app shell (sidebar + top nav + footer) with dashboard, series,
  week detail, percentile, analytics, recommendations, my laps, telemetry,
  profile, settings, and admin pages.
- Fluid design system that scales with viewport width, plus light/dark/auto
  theming.

#### Infrastructure & tooling

- Docker Compose stack (PostgreSQL, pgAdmin, API) for local development.
- Azure deployment: API on App Service, ingestion worker as a Container App,
  with Azure Container Registry, Key Vault, and PostgreSQL Flexible Server.
- GitHub Actions CI/CD with enforced 80% test coverage gates (line and branch
  for the backend; statements, branches, functions, and lines for the frontend),
  Prettier formatting checks, and Dependabot dependency updates.

#### Project documentation

- README, contribution guidelines, code of conduct, support guide, and security
  policy.
- Licensed under the GNU Affero General Public License v3.0.

[Unreleased]: https://github.com/jwh3times/apexracers/compare/v16.6.19...HEAD
[16.6.19]: https://github.com/jwh3times/apexracers/compare/v16.6.18...v16.6.19
[16.6.18]: https://github.com/jwh3times/apexracers/compare/v16.6.17...v16.6.18
[16.6.17]: https://github.com/jwh3times/apexracers/compare/v16.6.16...v16.6.17
[16.6.16]: https://github.com/jwh3times/apexracers/compare/v16.6.15...v16.6.16
[16.6.15]: https://github.com/jwh3times/apexracers/compare/v16.6.14...v16.6.15
[16.6.14]: https://github.com/jwh3times/apexracers/compare/v16.6.13...v16.6.14
[16.6.13]: https://github.com/jwh3times/apexracers/compare/v16.6.12...v16.6.13
[16.6.12]: https://github.com/jwh3times/apexracers/compare/v16.6.11...v16.6.12
[16.6.11]: https://github.com/jwh3times/apexracers/compare/v16.6.10...v16.6.11
[16.6.10]: https://github.com/jwh3times/apexracers/compare/v16.6.9...v16.6.10
[16.6.9]: https://github.com/jwh3times/apexracers/compare/v16.6.8...v16.6.9
[16.6.8]: https://github.com/jwh3times/apexracers/compare/v16.6.7...v16.6.8
[16.6.7]: https://github.com/jwh3times/apexracers/compare/v16.6.6...v16.6.7
[16.6.6]: https://github.com/jwh3times/apexracers/compare/v16.6.5...v16.6.6
[16.6.5]: https://github.com/jwh3times/apexracers/compare/v16.6.4...v16.6.5
[16.6.4]: https://github.com/jwh3times/apexracers/compare/v16.6.3...v16.6.4
[16.6.3]: https://github.com/jwh3times/apexracers/compare/v16.6.2...v16.6.3
[16.6.2]: https://github.com/jwh3times/apexracers/compare/v16.6.1...v16.6.2
[16.6.1]: https://github.com/jwh3times/apexracers/compare/v16.6.0...v16.6.1
[16.6.0]: https://github.com/jwh3times/apexracers/compare/v16.5.8...v16.6.0
[16.5.8]: https://github.com/jwh3times/apexracers/compare/v16.5.7...v16.5.8
[16.5.7]: https://github.com/jwh3times/apexracers/compare/v16.5.6...v16.5.7
[16.5.6]: https://github.com/jwh3times/apexracers/compare/v16.5.5...v16.5.6
[16.5.5]: https://github.com/jwh3times/apexracers/compare/v16.5.4...v16.5.5
[16.5.4]: https://github.com/jwh3times/apexracers/compare/v16.5.3...v16.5.4
[16.5.3]: https://github.com/jwh3times/apexracers/compare/v16.5.2...v16.5.3
[16.5.2]: https://github.com/jwh3times/apexracers/compare/v16.5.1...v16.5.2
[16.5.1]: https://github.com/jwh3times/apexracers/compare/v16.5.0...v16.5.1
[16.5.0]: https://github.com/jwh3times/apexracers/compare/v16.4.33...v16.5.0
[16.4.33]: https://github.com/jwh3times/apexracers/compare/v16.4.32...v16.4.33
[16.4.32]: https://github.com/jwh3times/apexracers/compare/v16.4.31...v16.4.32
[16.4.31]: https://github.com/jwh3times/apexracers/compare/v16.4.30...v16.4.31
[16.4.30]: https://github.com/jwh3times/apexracers/compare/v16.4.29...v16.4.30
[16.4.29]: https://github.com/jwh3times/apexracers/compare/v16.4.28...v16.4.29
[16.4.28]: https://github.com/jwh3times/apexracers/compare/v16.4.27...v16.4.28
[16.4.27]: https://github.com/jwh3times/apexracers/compare/v16.4.26...v16.4.27
[16.4.26]: https://github.com/jwh3times/apexracers/compare/v16.4.25...v16.4.26
[16.4.25]: https://github.com/jwh3times/apexracers/compare/v16.4.24...v16.4.25
[16.4.24]: https://github.com/jwh3times/apexracers/compare/v16.4.23...v16.4.24
[16.4.23]: https://github.com/jwh3times/apexracers/compare/v16.4.22...v16.4.23
[16.4.22]: https://github.com/jwh3times/apexracers/compare/v16.4.21...v16.4.22
[16.4.21]: https://github.com/jwh3times/apexracers/compare/v16.4.20...v16.4.21
[16.4.20]: https://github.com/jwh3times/apexracers/compare/v16.4.19...v16.4.20
[16.4.19]: https://github.com/jwh3times/apexracers/compare/v16.4.18...v16.4.19
[16.4.18]: https://github.com/jwh3times/apexracers/compare/v16.4.17...v16.4.18
[16.4.17]: https://github.com/jwh3times/apexracers/compare/v16.4.16...v16.4.17
[16.4.16]: https://github.com/jwh3times/apexracers/compare/v16.4.15...v16.4.16
[16.4.15]: https://github.com/jwh3times/apexracers/compare/v16.4.14...v16.4.15
[16.4.14]: https://github.com/jwh3times/apexracers/compare/v16.4.13...v16.4.14
[16.4.13]: https://github.com/jwh3times/apexracers/compare/v16.4.12...v16.4.13
[16.4.12]: https://github.com/jwh3times/apexracers/compare/v16.4.11...v16.4.12
[16.4.11]: https://github.com/jwh3times/apexracers/compare/v16.4.10...v16.4.11
[16.4.10]: https://github.com/jwh3times/apexracers/compare/v16.4.9...v16.4.10
[16.4.9]: https://github.com/jwh3times/apexracers/compare/v16.4.8...v16.4.9
[16.4.8]: https://github.com/jwh3times/apexracers/compare/v16.4.7...v16.4.8
[16.4.7]: https://github.com/jwh3times/apexracers/compare/v16.4.6...v16.4.7
[16.4.6]: https://github.com/jwh3times/apexracers/compare/v16.4.5...v16.4.6
[16.4.5]: https://github.com/jwh3times/apexracers/compare/v16.4.4...v16.4.5
[16.4.4]: https://github.com/jwh3times/apexracers/compare/v16.4.3...v16.4.4
[16.4.3]: https://github.com/jwh3times/apexracers/compare/v16.4.2...v16.4.3
[16.4.2]: https://github.com/jwh3times/apexracers/compare/v16.4.1...v16.4.2
[16.4.1]: https://github.com/jwh3times/apexracers/compare/v16.4.0...v16.4.1
[16.4.0]: https://github.com/jwh3times/apexracers/compare/v16.3.5...v16.4.0
[16.3.5]: https://github.com/jwh3times/apexracers/compare/v16.3.4...v16.3.5
[16.3.4]: https://github.com/jwh3times/apexracers/compare/v16.3.3...v16.3.4
[16.3.3]: https://github.com/jwh3times/apexracers/compare/v16.3.2...v16.3.3
[16.3.2]: https://github.com/jwh3times/apexracers/compare/v16.3.1...v16.3.2
[16.3.1]: https://github.com/jwh3times/apexracers/compare/v16.3.0...v16.3.1
[16.3.0]: https://github.com/jwh3times/apexracers/compare/v16.2.2...v16.3.0
[16.2.2]: https://github.com/jwh3times/apexracers/compare/v16.2.1...v16.2.2
[16.2.1]: https://github.com/jwh3times/apexracers/compare/v16.2.0...v16.2.1
[16.2.0]: https://github.com/jwh3times/apexracers/compare/v16.1.1...v16.2.0
[16.1.1]: https://github.com/jwh3times/apexracers/compare/v16.1.0...v16.1.1
[16.1.0]: https://github.com/jwh3times/apexracers/compare/v16.0.74...v16.1.0
[16.0.74]: https://github.com/jwh3times/apexracers/compare/v16.0.73...v16.0.74
[16.0.73]: https://github.com/jwh3times/apexracers/compare/v16.0.72...v16.0.73
[16.0.72]: https://github.com/jwh3times/apexracers/compare/v16.0.71...v16.0.72
[16.0.71]: https://github.com/jwh3times/apexracers/compare/v16.0.70...v16.0.71
[16.0.70]: https://github.com/jwh3times/apexracers/compare/v16.0.69...v16.0.70
[16.0.69]: https://github.com/jwh3times/apexracers/compare/v16.0.68...v16.0.69
[16.0.68]: https://github.com/jwh3times/apexracers/compare/v16.0.67...v16.0.68
[16.0.67]: https://github.com/jwh3times/apexracers/compare/v16.0.66...v16.0.67
[16.0.66]: https://github.com/jwh3times/apexracers/compare/v16.0.65...v16.0.66
[16.0.65]: https://github.com/jwh3times/apexracers/compare/v16.0.64...v16.0.65
[16.0.64]: https://github.com/jwh3times/apexracers/compare/v16.0.63...v16.0.64
[16.0.63]: https://github.com/jwh3times/apexracers/compare/v16.0.62...v16.0.63
[16.0.62]: https://github.com/jwh3times/apexracers/compare/v16.0.61...v16.0.62
[16.0.61]: https://github.com/jwh3times/apexracers/compare/v16.0.60...v16.0.61
[16.0.60]: https://github.com/jwh3times/apexracers/compare/v16.0.59...v16.0.60
[16.0.59]: https://github.com/jwh3times/apexracers/compare/v16.0.58...v16.0.59
[16.0.58]: https://github.com/jwh3times/apexracers/compare/v16.0.57...v16.0.58
[16.0.57]: https://github.com/jwh3times/apexracers/compare/v16.0.56...v16.0.57
[16.0.56]: https://github.com/jwh3times/apexracers/compare/v16.0.55...v16.0.56
[16.0.55]: https://github.com/jwh3times/apexracers/compare/v16.0.54...v16.0.55
[16.0.54]: https://github.com/jwh3times/apexracers/compare/v16.0.53...v16.0.54
[16.0.53]: https://github.com/jwh3times/apexracers/compare/v16.0.52...v16.0.53
[16.0.52]: https://github.com/jwh3times/apexracers/compare/v16.0.51...v16.0.52
[16.0.51]: https://github.com/jwh3times/apexracers/compare/v16.0.50...v16.0.51
[16.0.50]: https://github.com/jwh3times/apexracers/compare/v16.0.49...v16.0.50
[16.0.49]: https://github.com/jwh3times/apexracers/compare/v16.0.48...v16.0.49
[16.0.48]: https://github.com/jwh3times/apexracers/compare/v16.0.47...v16.0.48
[16.0.47]: https://github.com/jwh3times/apexracers/compare/v16.0.46...v16.0.47
[16.0.46]: https://github.com/jwh3times/apexracers/compare/v16.0.45...v16.0.46
[16.0.45]: https://github.com/jwh3times/apexracers/compare/v16.0.44...v16.0.45
[16.0.44]: https://github.com/jwh3times/apexracers/compare/v16.0.43...v16.0.44
[16.0.43]: https://github.com/jwh3times/apexracers/compare/v16.0.42...v16.0.43
[16.0.42]: https://github.com/jwh3times/apexracers/compare/v16.0.41...v16.0.42
[16.0.41]: https://github.com/jwh3times/apexracers/compare/v16.0.40...v16.0.41
[16.0.40]: https://github.com/jwh3times/apexracers/compare/v16.0.39...v16.0.40
[16.0.39]: https://github.com/jwh3times/apexracers/compare/v16.0.38...v16.0.39
[16.0.38]: https://github.com/jwh3times/apexracers/compare/v16.0.37...v16.0.38
[16.0.37]: https://github.com/jwh3times/apexracers/compare/v16.0.36...v16.0.37
[16.0.36]: https://github.com/jwh3times/apexracers/compare/v16.0.35...v16.0.36
[16.0.35]: https://github.com/jwh3times/apexracers/compare/v16.0.34...v16.0.35
[16.0.34]: https://github.com/jwh3times/apexracers/compare/v16.0.33...v16.0.34
[16.0.33]: https://github.com/jwh3times/apexracers/compare/v16.0.32...v16.0.33
[16.0.32]: https://github.com/jwh3times/apexracers/compare/v16.0.31...v16.0.32
[16.0.31]: https://github.com/jwh3times/apexracers/compare/v16.0.30...v16.0.31
[16.0.30]: https://github.com/jwh3times/apexracers/compare/v16.0.29...v16.0.30
[16.0.29]: https://github.com/jwh3times/apexracers/compare/v16.0.28...v16.0.29
[16.0.28]: https://github.com/jwh3times/apexracers/compare/v16.0.27...v16.0.28
[16.0.27]: https://github.com/jwh3times/apexracers/compare/v16.0.26...v16.0.27
[16.0.26]: https://github.com/jwh3times/apexracers/compare/v16.0.25...v16.0.26
[16.0.25]: https://github.com/jwh3times/apexracers/compare/v16.0.24...v16.0.25
[16.0.24]: https://github.com/jwh3times/apexracers/compare/v16.0.23...v16.0.24
[16.0.23]: https://github.com/jwh3times/apexracers/compare/v16.0.22...v16.0.23
[16.0.22]: https://github.com/jwh3times/apexracers/compare/v16.0.21...v16.0.22
[16.0.21]: https://github.com/jwh3times/apexracers/compare/v16.0.20...v16.0.21
[16.0.20]: https://github.com/jwh3times/apexracers/compare/v16.0.19...v16.0.20
[16.0.19]: https://github.com/jwh3times/apexracers/compare/v16.0.18...v16.0.19
[16.0.18]: https://github.com/jwh3times/apexracers/compare/v16.0.17...v16.0.18
[16.0.17]: https://github.com/jwh3times/apexracers/compare/v16.0.16...v16.0.17
[16.0.16]: https://github.com/jwh3times/apexracers/compare/v16.0.15...v16.0.16
[16.0.15]: https://github.com/jwh3times/apexracers/compare/v16.0.14...v16.0.15
[16.0.14]: https://github.com/jwh3times/apexracers/compare/v16.0.13...v16.0.14
[16.0.13]: https://github.com/jwh3times/apexracers/compare/v16.0.12...v16.0.13
[16.0.12]: https://github.com/jwh3times/apexracers/compare/v16.0.11...v16.0.12
[16.0.11]: https://github.com/jwh3times/apexracers/compare/v16.0.10...v16.0.11
[16.0.10]: https://github.com/jwh3times/apexracers/compare/v16.0.9...v16.0.10
[16.0.9]: https://github.com/jwh3times/apexracers/compare/v16.0.8...v16.0.9
[16.0.8]: https://github.com/jwh3times/apexracers/compare/v16.0.7...v16.0.8
[16.0.7]: https://github.com/jwh3times/apexracers/compare/v16.0.6...v16.0.7
[16.0.6]: https://github.com/jwh3times/apexracers/compare/v16.0.5...v16.0.6
[16.0.5]: https://github.com/jwh3times/apexracers/compare/v16.0.4...v16.0.5
[16.0.4]: https://github.com/jwh3times/apexracers/compare/v16.0.0...v16.0.4
[16.0.0]: https://github.com/jwh3times/apexracers/compare/v15.2.0...v16.0.0
[15.2.0]: https://github.com/jwh3times/apexracers/compare/v15.1.70...v15.2.0
[15.1.68]: https://github.com/jwh3times/apexracers/compare/v15.1.67...v15.1.68
[15.1.67]: https://github.com/jwh3times/apexracers/compare/v15.1.66...v15.1.67
[15.1.66]: https://github.com/jwh3times/apexracers/compare/v15.1.65...v15.1.66
[15.1.65]: https://github.com/jwh3times/apexracers/compare/v15.1.64...v15.1.65
[15.1.63]: https://github.com/jwh3times/apexracers/compare/v15.1.62...v15.1.63
[15.1.61]: https://github.com/jwh3times/apexracers/compare/v15.1.60...v15.1.61
[15.1.60]: https://github.com/jwh3times/apexracers/compare/v15.1.59...v15.1.60
[15.1.59]: https://github.com/jwh3times/apexracers/compare/v15.1.58...v15.1.59
[15.1.58]: https://github.com/jwh3times/apexracers/compare/v15.1.56...v15.1.58
[15.1.56]: https://github.com/jwh3times/apexracers/compare/v15.1.52...v15.1.56
[15.1.52]: https://github.com/jwh3times/apexracers/compare/v15.1.49...v15.1.52
[15.1.49]: https://github.com/jwh3times/apexracers/compare/v15.1.46...v15.1.49
[15.1.46]: https://github.com/jwh3times/apexracers/compare/v15.1.45...v15.1.46
[15.1.45]: https://github.com/jwh3times/apexracers/compare/v15.1.44...v15.1.45
[15.1.44]: https://github.com/jwh3times/apexracers/compare/v15.1.43...v15.1.44
[15.1.43]: https://github.com/jwh3times/apexracers/compare/v15.1.42...v15.1.43
[15.1.42]: https://github.com/jwh3times/apexracers/compare/v15.1.41...v15.1.42
[15.1.41]: https://github.com/jwh3times/apexracers/compare/v15.1.40...v15.1.41
[15.1.40]: https://github.com/jwh3times/apexracers/compare/v15.1.38...v15.1.40
[15.1.38]: https://github.com/jwh3times/apexracers/compare/v15.1.35...v15.1.38
[15.1.35]: https://github.com/jwh3times/apexracers/compare/v15.1.34...v15.1.35
[15.1.34]: https://github.com/jwh3times/apexracers/compare/v15.1.33...v15.1.34
[15.1.33]: https://github.com/jwh3times/apexracers/compare/v15.1.32...v15.1.33
[15.1.32]: https://github.com/jwh3times/apexracers/compare/v15.1.29...v15.1.32
[15.1.29]: https://github.com/jwh3times/apexracers/compare/v15.1.28...v15.1.29
[15.1.28]: https://github.com/jwh3times/apexracers/compare/v15.1.27...v15.1.28
[15.1.27]: https://github.com/jwh3times/apexracers/compare/v15.1.26...v15.1.27
[15.1.25]: https://github.com/jwh3times/apexracers/compare/v15.1.24...v15.1.25
[15.1.24]: https://github.com/jwh3times/apexracers/compare/v15.1.23...v15.1.24
[15.1.23]: https://github.com/jwh3times/apexracers/compare/v15.1.22...v15.1.23
[15.1.21]: https://github.com/jwh3times/apexracers/compare/v15.1.20...v15.1.21
[15.1.20]: https://github.com/jwh3times/apexracers/compare/v15.1.19...v15.1.20
[15.1.19]: https://github.com/jwh3times/apexracers/compare/v15.1.18...v15.1.19
[15.1.16]: https://github.com/jwh3times/apexracers/compare/v15.1.15...v15.1.16
[15.1.15]: https://github.com/jwh3times/apexracers/compare/v15.1.14...v15.1.15
[15.1.13]: https://github.com/jwh3times/apexracers/compare/v15.1.12...v15.1.13
[15.1.10]: https://github.com/jwh3times/apexracers/compare/v15.1.9...v15.1.10
[15.1.9]: https://github.com/jwh3times/apexracers/compare/v15.1.8...v15.1.9
[15.1.8]: https://github.com/jwh3times/apexracers/compare/v15.1.7...v15.1.8
[15.1.7]: https://github.com/jwh3times/apexracers/compare/v15.1.6...v15.1.7
[15.1.6]: https://github.com/jwh3times/apexracers/compare/v15.1.5...v15.1.6
[15.1.5]: https://github.com/jwh3times/apexracers/compare/v15.1.4...v15.1.5
[15.1.4]: https://github.com/jwh3times/apexracers/compare/v15.1.3...v15.1.4
[15.1.3]: https://github.com/jwh3times/apexracers/compare/v15.1.2...v15.1.3
[15.1.2]: https://github.com/jwh3times/apexracers/compare/v15.1.1...v15.1.2
[15.1.0]: https://github.com/jwh3times/apexracers/compare/v15.0.1...v15.1.0
[15.0.1]: https://github.com/jwh3times/apexracers/compare/v15.0.0...v15.0.1
[15.0.0]: https://github.com/jwh3times/apexracers/compare/v14.0.20...v15.0.0
[14.0.20]: https://github.com/jwh3times/apexracers/compare/v14.0.19...v14.0.20
[14.0.19]: https://github.com/jwh3times/apexracers/compare/v14.0.18...v14.0.19
[14.0.18]: https://github.com/jwh3times/apexracers/compare/v14.0.17...v14.0.18
[14.0.17]: https://github.com/jwh3times/apexracers/compare/v14.0.16...v14.0.17
[14.0.16]: https://github.com/jwh3times/apexracers/compare/v14.0.15...v14.0.16
[14.0.15]: https://github.com/jwh3times/apexracers/compare/v14.0.14...v14.0.15
[14.0.14]: https://github.com/jwh3times/apexracers/compare/v14.0.13...v14.0.14
[14.0.13]: https://github.com/jwh3times/apexracers/compare/v14.0.12...v14.0.13
[14.0.12]: https://github.com/jwh3times/apexracers/compare/v14.0.11...v14.0.12
[14.0.11]: https://github.com/jwh3times/apexracers/compare/v14.0.10...v14.0.11
[14.0.10]: https://github.com/jwh3times/apexracers/compare/v14.0.9...v14.0.10
[14.0.9]: https://github.com/jwh3times/apexracers/compare/v14.0.8...v14.0.9
[14.0.8]: https://github.com/jwh3times/apexracers/compare/v14.0.7...v14.0.8
[14.0.7]: https://github.com/jwh3times/apexracers/compare/v14.0.6...v14.0.7
[14.0.6]: https://github.com/jwh3times/apexracers/compare/v14.0.5...v14.0.6
[14.0.5]: https://github.com/jwh3times/apexracers/compare/v14.0.4...v14.0.5
[14.0.4]: https://github.com/jwh3times/apexracers/compare/v14.0.3...v14.0.4
[14.0.3]: https://github.com/jwh3times/apexracers/compare/v14.0.2...v14.0.3
[14.0.0]: https://github.com/jwh3times/apexracers/compare/v13.1.1...v14.0.0
[13.1.0]: https://github.com/jwh3times/apexracers/compare/v13.0.4...v13.1.0
[13.0.3]: https://github.com/jwh3times/apexracers/compare/v13.0.2...v13.0.3
[13.0.2]: https://github.com/jwh3times/apexracers/compare/v13.0.1...v13.0.2
[13.0.0]: https://github.com/jwh3times/apexracers/compare/v12.0.0...v13.0.0
[12.0.0]: https://github.com/jwh3times/apexracers/compare/v11.0.0...v12.0.0
[11.0.0]: https://github.com/jwh3times/apexracers/compare/v10.0.2...v11.0.0
[10.0.2]: https://github.com/jwh3times/apexracers/compare/v10.0.1...v10.0.2
[10.0.1]: https://github.com/jwh3times/apexracers/compare/v10.0.0...v10.0.1
[10.0.0]: https://github.com/jwh3times/apexracers/compare/v9.0.54...v10.0.0
[9.0.54]: https://github.com/jwh3times/apexracers/compare/v9.0.53...v9.0.54
[9.0.53]: https://github.com/jwh3times/apexracers/compare/v9.0.52...v9.0.53
[9.0.50]: https://github.com/jwh3times/apexracers/compare/v9.0.49...v9.0.50
[9.0.48]: https://github.com/jwh3times/apexracers/compare/v9.0.47...v9.0.48
[9.0.32]: https://github.com/jwh3times/apexracers/compare/v9.0.31...v9.0.32
[9.0.23]: https://github.com/jwh3times/apexracers/compare/v9.0.22...v9.0.23
[9.0.21]: https://github.com/jwh3times/apexracers/compare/v9.0.20...v9.0.21
[9.0.20]: https://github.com/jwh3times/apexracers/compare/v9.0.19...v9.0.20
[9.0.17]: https://github.com/jwh3times/apexracers/compare/v9.0.16...v9.0.17
[9.0.16]: https://github.com/jwh3times/apexracers/compare/v9.0.15...v9.0.16
[9.0.12]: https://github.com/jwh3times/apexracers/compare/v9.0.11...v9.0.12
[9.0.11]: https://github.com/jwh3times/apexracers/compare/v9.0.10...v9.0.11
[9.0.9]: https://github.com/jwh3times/apexracers/compare/v9.0.8...v9.0.9
[9.0.8]: https://github.com/jwh3times/apexracers/compare/v9.0.7...v9.0.8
[9.0.7]: https://github.com/jwh3times/apexracers/compare/v9.0.6...v9.0.7
[9.0.6]: https://github.com/jwh3times/apexracers/compare/v9.0.5...v9.0.6
[9.0.5]: https://github.com/jwh3times/apexracers/compare/v9.0.4...v9.0.5
[9.0.4]: https://github.com/jwh3times/apexracers/compare/v9.0.3...v9.0.4
[9.0.3]: https://github.com/jwh3times/apexracers/compare/v9.0.2...v9.0.3
[9.0.2]: https://github.com/jwh3times/apexracers/compare/v9.0.1...v9.0.2
[9.0.1]: https://github.com/jwh3times/apexracers/compare/v9.0.0...v9.0.1
[9.0.0]: https://github.com/jwh3times/apexracers/compare/v8.0.13...v9.0.0
[8.0.12]: https://github.com/jwh3times/apexracers/compare/v8.0.11...v8.0.12
[8.0.11]: https://github.com/jwh3times/apexracers/compare/v8.0.10...v8.0.11
[8.0.10]: https://github.com/jwh3times/apexracers/compare/v8.0.9...v8.0.10
[8.0.9]: https://github.com/jwh3times/apexracers/compare/v8.0.8...v8.0.9
[8.0.8]: https://github.com/jwh3times/apexracers/compare/v8.0.7...v8.0.8
[8.0.7]: https://github.com/jwh3times/apexracers/compare/v8.0.6...v8.0.7
[8.0.2]: https://github.com/jwh3times/apexracers/compare/v8.0.1...v8.0.2
[8.0.1]: https://github.com/jwh3times/apexracers/compare/v8.0.0...v8.0.1
[8.0.0]: https://github.com/jwh3times/apexracers/compare/v7.0.2...v8.0.0
[7.0.2]: https://github.com/jwh3times/apexracers/compare/v7.0.1...v7.0.2
[7.0.1]: https://github.com/jwh3times/apexracers/compare/v7.0.0...v7.0.1
[7.0.0]: https://github.com/jwh3times/apexracers/compare/v6.1.3...v7.0.0
[6.1.3]: https://github.com/jwh3times/apexracers/compare/v6.1.2...v6.1.3
[6.1.2]: https://github.com/jwh3times/apexracers/compare/v6.1.1...v6.1.2
[6.1.0]: https://github.com/jwh3times/apexracers/compare/v6.0.0...v6.1.0
[6.0.0]: https://github.com/jwh3times/apexracers/compare/v5.0.1...v6.0.0
[5.0.1]: https://github.com/jwh3times/apexracers/compare/v5.0.0...v5.0.1
[5.0.0]: https://github.com/jwh3times/apexracers/compare/v4.0.2...v5.0.0
[4.0.2]: https://github.com/jwh3times/apexracers/compare/v4.0.1...v4.0.2
[4.0.1]: https://github.com/jwh3times/apexracers/compare/v4.0.0...v4.0.1
[4.0.0]: https://github.com/jwh3times/apexracers/compare/v3.0.0...v4.0.0
[3.0.0]: https://github.com/jwh3times/apexracers/compare/v2.0.4...v3.0.0
[2.0.4]: https://github.com/jwh3times/apexracers/compare/v2.0.3...v2.0.4
[2.0.0]: https://github.com/jwh3times/apexracers/compare/v1.0.10...v2.0.0
[1.0.9]: https://github.com/jwh3times/apexracers/compare/v1.0.8...v1.0.9
[1.0.8]: https://github.com/jwh3times/apexracers/compare/v1.0.7...v1.0.8
[1.0.4]: https://github.com/jwh3times/apexracers/compare/v1.0.3...v1.0.4
[1.0.3]: https://github.com/jwh3times/apexracers/compare/v1.0.2...v1.0.3
[1.0.2]: https://github.com/jwh3times/apexracers/compare/v1.0.1...v1.0.2
[1.0.0]: https://github.com/jwh3times/apexracers/compare/v0.9.3...v1.0.0
[0.9.0]: https://github.com/jwh3times/apexracers/compare/v0.8.2...v0.9.0
[0.8.2]: https://github.com/jwh3times/apexracers/compare/v0.8.1...v0.8.2
[0.8.1]: https://github.com/jwh3times/apexracers/compare/v0.8.0...v0.8.1
[0.8.0]: https://github.com/jwh3times/apexracers/compare/v0.7.1...v0.8.0
[0.7.1]: https://github.com/jwh3times/apexracers/compare/v0.7.0...v0.7.1
[0.7.0]: https://github.com/jwh3times/apexracers/compare/v0.6.14...v0.7.0
[0.6.9]: https://github.com/jwh3times/apexracers/compare/v0.6.8...v0.6.9
[0.6.8]: https://github.com/jwh3times/apexracers/compare/v0.6.7...v0.6.8
[0.6.7]: https://github.com/jwh3times/apexracers/compare/v0.6.6...v0.6.7
[0.6.5]: https://github.com/jwh3times/apexracers/compare/v0.6.4...v0.6.5
[0.6.4]: https://github.com/jwh3times/apexracers/compare/v0.6.3...v0.6.4
[0.6.3]: https://github.com/jwh3times/apexracers/compare/v0.6.2...v0.6.3
[0.6.2]: https://github.com/jwh3times/apexracers/compare/v0.6.1...v0.6.2
[0.6.1]: https://github.com/jwh3times/apexracers/compare/v0.6.0...v0.6.1
[0.6.0]: https://github.com/jwh3times/apexracers/compare/v0.5.20...v0.6.0
[0.5.20]: https://github.com/jwh3times/apexracers/compare/v0.5.19...v0.5.20
[0.5.19]: https://github.com/jwh3times/apexracers/compare/v0.5.18...v0.5.19
[0.5.18]: https://github.com/jwh3times/apexracers/compare/v0.5.17...v0.5.18
[0.5.17]: https://github.com/jwh3times/apexracers/compare/v0.5.16...v0.5.17
[0.5.16]: https://github.com/jwh3times/apexracers/compare/v0.5.15...v0.5.16
[0.5.14]: https://github.com/jwh3times/apexracers/compare/v0.5.13...v0.5.14
[0.5.13]: https://github.com/jwh3times/apexracers/compare/v0.5.12...v0.5.13
[0.5.12]: https://github.com/jwh3times/apexracers/compare/v0.5.11...v0.5.12
[0.5.10]: https://github.com/jwh3times/apexracers/compare/v0.5.9...v0.5.10
[0.5.9]: https://github.com/jwh3times/apexracers/compare/v0.5.8...v0.5.9
[0.5.5]: https://github.com/jwh3times/apexracers/compare/v0.5.4...v0.5.5
[0.5.4]: https://github.com/jwh3times/apexracers/compare/v0.5.3...v0.5.4
[0.5.3]: https://github.com/jwh3times/apexracers/compare/v0.5.2...v0.5.3
[0.5.2]: https://github.com/jwh3times/apexracers/compare/v0.5.1...v0.5.2
[0.5.1]: https://github.com/jwh3times/apexracers/compare/v0.5.0...v0.5.1
[0.5.0]: https://github.com/jwh3times/apexracers/compare/v0.4.55...v0.5.0
[0.4.55]: https://github.com/jwh3times/apexracers/compare/v0.4.54...v0.4.55
[0.4.54]: https://github.com/jwh3times/apexracers/compare/v0.4.53...v0.4.54
[0.4.53]: https://github.com/jwh3times/apexracers/compare/v0.4.52...v0.4.53
[0.4.52]: https://github.com/jwh3times/apexracers/compare/v0.4.51...v0.4.52
[0.4.51]: https://github.com/jwh3times/apexracers/compare/v0.4.50...v0.4.51
[0.4.50]: https://github.com/jwh3times/apexracers/compare/v0.4.49...v0.4.50
[0.4.49]: https://github.com/jwh3times/apexracers/compare/v0.4.48...v0.4.49
[0.4.48]: https://github.com/jwh3times/apexracers/compare/v0.4.47...v0.4.48
[0.4.47]: https://github.com/jwh3times/apexracers/compare/v0.4.46...v0.4.47
[0.4.46]: https://github.com/jwh3times/apexracers/compare/v0.4.45...v0.4.46
[0.4.45]: https://github.com/jwh3times/apexracers/compare/v0.4.44...v0.4.45
[0.4.44]: https://github.com/jwh3times/apexracers/compare/v0.4.43...v0.4.44
[0.4.43]: https://github.com/jwh3times/apexracers/compare/v0.4.42...v0.4.43
[0.4.42]: https://github.com/jwh3times/apexracers/compare/v0.4.41...v0.4.42
[0.4.41]: https://github.com/jwh3times/apexracers/compare/v0.4.40...v0.4.41
[0.4.39]: https://github.com/jwh3times/apexracers/compare/v0.4.38...v0.4.39
[0.4.25]: https://github.com/jwh3times/apexracers/compare/v0.4.24...v0.4.25
[0.4.15]: https://github.com/jwh3times/apexracers/compare/v0.4.14...v0.4.15
[0.3.0]: https://github.com/jwh3times/apexracers/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/jwh3times/apexracers/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/jwh3times/apexracers/compare/v0.0.1...v0.1.0
[0.0.1]: https://github.com/jwh3times/apexracers/releases/tag/v0.0.1
