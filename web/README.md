# ApexRacers — Frontend

React + TypeScript + Vite frontend for ApexRacers. All `/api` requests are proxied to the backend API by the Vite dev server.

## Tech stack

- React 19, React Router v8
- TypeScript 7, Vite 8
- Tailwind CSS v4
- Vitest + Testing Library
- Node.js 26+ (required; enforced via `engines` in `package.json`)

## Dev servers

Run from this directory (`web/`):

```bash
npm install

npm run dev          # Proxy → http://localhost:5000  (local dotnet API)
npm run dev:all      # Starts dotnet API + Vite together via concurrently
npm run dev:docker   # Proxy → http://localhost:8080  (API in Docker)
npm run dev:cloud    # Proxy → https://apexracers.gg  (deployed API)
```

The dev server runs on `http://localhost:5173`. The proxy target is set by `API_TARGET` in the relevant `.env.*` file; the default (`dev` / `dev:all`) needs no env file.

## Building

```bash
npm run build    # tsc + Vite production build → dist/
npm run preview  # Serve the production build locally
npm run lint     # Oxlint recommended correctness rules + TypeScript 7 type-aware rules
```

## Testing

### Unit / integration (Vitest)

```bash
npm run test          # Vitest one-shot run
npm run test:watch    # Vitest in watch mode
npx vitest run --coverage   # Coverage report (85% threshold enforced)
npx prettier --check .      # Formatting check (also runs in CI)
npx prettier --write .      # Auto-fix formatting
```

Coverage is enforced at **85%** across statements, branches, functions, and lines in `vite.config.ts`. Keep all four metrics above the threshold when adding new source files.

CI runs `npx prettier --check .` in its own `Format` job (blocks both deploy jobs) and `npm run lint`
in a separate `Lint` job — both in `.github/workflows/deploy.yml`, alongside `Test`. `npm run lint`
only fails on Oxlint _errors_; warnings don't affect its exit code. Both `Format` and `Lint` are
required status checks, so either one red blocks the merge.

Oxlint enables the recommended correctness category across its ESLint, TypeScript, React,
JSX-accessibility, import, promise, unicorn, Vitest, and Oxc plugins, then layers the project's
type-aware and policy rules on top. Keep exceptions scoped to the narrowest files that require them;
test mocks are required to supply type parameters (`vitest/require-mock-type-parameters` is an
`error`, not a warning — a regression fails the `Lint` job).

### End-to-end (Playwright)

Tests live in `web/e2e/`. They run against the full local stack served at `http://localhost:8080`.

```bash
# Start the full stack first (Postgres + API serving the SPA at :8080)
docker compose up -d

npm run test:e2e      # Playwright headless run (Chromium)
npm run test:e2e:ui   # Playwright UI mode (interactive)
```

Config is `web/playwright.config.ts` (single Chromium project; `baseURL` `http://localhost:8080`;
`reuseExistingServer: !process.env.CI` so Playwright attaches to the running stack locally and always
starts a fresh server in CI). A plain `docker compose up -d` is not enough for a full local run: the
API image must be rebuilt after backend changes, the database seeded with `--ci --demo`, the
`iracing-demo` flag enabled and `E2E_DEMO=1` set. The `react-frontend` agent
(`.claude/agents/react-frontend.md`, "Running E2E locally") lists the steps. E2E tests are excluded from Vitest coverage (`vite.config.ts` scopes
Vitest to `src/**`). The suite also runs in CI via a non-blocking per-PR workflow
(`.github/workflows/e2e.yml`) — it is not yet a required check.

**Browser privacy:** run `dotnet build --configuration Release` from the repository root, build the SPA, then run
`npx playwright test --config playwright.privacy.config.ts`. This separate configuration starts
dedicated synthetic protected hosts and an ordinary credential-free Demo host through the Tests
executable; Docker and the repository's .NET SDK are required. The cases exercise actual built-page
display expiry, withdrawal, resumption and useful Demo behavior. CI runs them after ordinary E2E.
Read the [browser validity record](../docs/research/driver-browser-validity.md) for topology,
commands and limits; these cases do not certify Live authorization or deployed backup expiry.

**Accessibility audits:** `web/e2e/a11y.spec.ts` runs WCAG 2.1 A/AA axe-core checks across 8 public
pages and 7 authenticated pages, plus the Settings account-deletion dialog, the Pending Deletion
sign-in state (a throwaway account requests its deletion, then cancels it) and every state of the
emailed cancel-link page `/cancel-deletion` (another throwaway account follows the link it is
emailed), and asserts zero violations. The shared helper
`web/e2e/helpers/a11y.ts` exports `auditA11y(page, opts?)` (runs `@axe-core/playwright` against the
`wcag2a`/`wcag2aa` tagset), `formatViolations(violations)` (human-readable summary for test
failure output) and `gotoAndSettle(page, path)` (waits for the route to render before an audit).

**Functional specs:** `auth.spec.ts` (logout; registration-enumeration, unconfirmed-account, and
throttled-sign-in coverage for GHSA-72v6-mw4c-q96r and GHSA-28pc-cx5w-g6jp; password reset — reading the emailed link back out of
the Development mail drop via `e2e/helpers/mail.ts` — set `E2E_MAIL_DIR` if the API's
`DEV_MAIL_DROP_PATH` is not the compose default),
`telemetry.spec.ts` (unavailable upload and My Laps responses, including valid `.ibt` recordings,
forged Demo namespace headers and unknown catalog IDs),
`account-reauth.spec.ts` (changing the iRacing identity or verifying the email requires the current
password), `admin.spec.ts` (provisions an Admin, then axe-audits `/admin`, the opened but unsubmitted
start-deletion form, the Pending Deletions tab and the Field Exclusions tab with its unsubmitted
apply form), and `gating.spec.ts` (feature-flag
gating — gated routes render synthetic demo content when `iracing-demo` is on, ComingSoon when off).

**Content Security Policy:** `csp.spec.ts` checks the built SPA with enforcement enabled, including
local font loading, theme initialization, authenticated navigation, blocked injections, and the
Development-only Scalar reference. Run it against the API serving `dist/`, not Vite or `npm run preview`.
See the [CSP audit and maintenance guide](../docs/content-security-policy.md) before changing resource dependencies.

**Visual regression:** `web/e2e/visual.spec.ts` captures full-page screenshot baselines for the
stable public pages (`/`, `/login`, `/terms`, `/privacy`). It is **CI-only**
(`test.skip(!process.env.CI)`) — the committed baselines under `e2e/visual.spec.ts-snapshots/` are
Linux/Chromium PNGs, and screenshot defaults (animations off, caret hidden, 2% pixel tolerance) live
in `playwright.config.ts`. A branch that changes the text or layout of one of those pages refreshes
its baseline on the branch before the PR is ready; otherwise the `Playwright E2E` check goes red at
`visual.spec.ts`. Refresh them by running `e2e.yml` via `workflow_dispatch` with
`update_snapshots=true`, downloading the `visual-baselines` artifact, and committing it. The
dispatch rewrites only a baseline that fails the 2% comparison, so a smaller deliberate change
(a footer date) stays green and leaves the committed PNG as it was.

## Project structure

```
e2e/
  fixtures/
    demo-session.ibt  ← committed .ibt telemetry fixture (from FakeIbtBuilder)
  helpers/
    a11y.ts           ← auditA11y() / formatViolations() / gotoAndSettle() — shared axe-core helper
    admin.ts          ← promoteToAdmin() — swaps a test user to the Admin role
    db.ts             ← runSql() — psql / docker-compose SQL runner
    gatedRoutes.ts    ← PUBLIC_GATED / AUTHED_GATED — every iRacing-gated route, from the CI catalog ids
    mail.ts           ← waitForEmail(), waitForEmailedLink(), waitForEmailedToken() — Development mail drop reader
    users.ts          ← registerNewUser(), confirmEmail(), login(), logout() test-user helpers
  a11y.spec.ts        ← WCAG 2.1 A/AA audits: 8 public + 7 authed pages, account deletion (axe-core)
  a11y-gated.spec.ts  ← axe audits of every iRacing-gated route under iracing-demo (E2E_DEMO=1)
  account-reauth.spec.ts ← current-password re-authentication for iRacing identity and email changes
  admin.spec.ts       ← provisions an Admin and axe-audits /admin, its deletion form, Pending Deletions and Field Exclusions
  auth.spec.ts        ← logout, registration/confirm-email, and password-reset auth flows
  csp.spec.ts         ← built-SPA resource policy, Demo route groups (E2E_DEMO=1) and Development Scalar checks
  demo-provenance.spec.ts ← credential-free Demo evidence and server-selected namespace (E2E_DEMO=1)
  gating.spec.ts      ← feature-flag gating (demo content vs ComingSoon)
  smoke.spec.ts       ← register → dashboard smoke test
  telemetry.spec.ts   ← unavailable uploads/My Laps; forged namespace and unknown catalog IDs
  visual.spec.ts      ← CI-only visual regression (baselines in visual.spec.ts-snapshots/)
public/
  theme-bootstrap.js  ← synchronous same-origin theme initialization before React
  README.md           ← app icon pack: colors, files, PNG/ICO sizes (favicon/apple-touch-icon
                          links live in index.html)
  licenses/           ← bundled font licenses and provenance
src/
  features/           ← feature-grouped pages, each with a colocated *.test.tsx sibling
    auth/ series/ racing/ driver/ rivals/ catalog/ telemetry/ profile/ admin/
  pages/              ← public/static pages only (Home, Terms, Privacy, ComingSoon)
  pages/__tests__/    ← Vitest tests for the static pages
  components/         ← shared UI (Sidebar, TopNav, Footer, ResourceView, LoadingIndicator, DriverDisclosure, …)
                          + colocated *.test.tsx siblings
  context/            ← AuthContext + AuthProvider, ThemeContext, FeatureFlagContext, PaceSourceContext
                          + provider components and colocated
                          *.test.tsx siblings
  hooks/              ← useResource + resourceRequest (independent reads),
                          useDriverResource + driverResource (bounded sensitive reads)
                          + colocated *.test.ts(x) siblings
  services/           ← api.ts (typed fetch client), http.ts (request core + error classes),
                          session.ts (signed-in session: tokens, claims, persistence, silent
                          refresh), driverDisclosure.ts (browser invalidation and pending
                          withdrawal veto), db.ts (IndexedDB helpers) + colocated *.test.ts siblings
  utils/              ← formatLapTime, topShareLabel/percentileLabel/expectedPercentileLabel,
                          deriveAlerts, breadcrumbs,
                          raceWeekNumber/raceWeekLabel (0-based Race Week Index → 1-based Race Week
                          Number), splitLabel (Split Index/Count → display label, null when unknown),
                          fieldSizeMessage (undersized-Field presentation copy),
                          unrepresentedEntriesNote (Team/AI entries a Field cannot show),
                          lapEvidenceLabel/lapEvidenceDescription/isUploadedEvidence (which evidence
                          produced a personal best), seriesWeekPath (a series' current-week link:
                          Week Detail on the Demo surface, the schedule otherwise),
                          deletionDateLabel/DELETION_GRACE_DAYS (an account's deletion due date)
                          + colocated *.test.ts siblings
  test/               ← setup.ts (Vitest global setup), apiMock.ts (shared api.ts mock factory for tests)
  App.tsx             ← route definitions, AppShell layout
  index.css           ← Tailwind base + fluid design token utilities
```

`PercentileBadge` takes the API's server-computed, lower-is-better `topSharePercent` and displays it
as `TOP X%` with no client-side conversion: the share cannot be recovered from the higher-is-better
percentile rank. Use `topShareLabel` when only the formatted Top Share label is needed, and
`percentileLabel` to format a Percentile Rank. Callers must honor the API's
`isPercentilePresentable` value before rendering percentile, position, or top-share headlines; use
`fieldSizeMessage` for the undersized-Field explanation. The threshold itself belongs to
`ApexRacers.Core.FieldPercentile`, not the frontend.

Week Detail's compact "Your pct" result also carries `personalBestLapEvidence`. Keep the evidence
attached to the same row as its percentile, and render `lapEvidenceLabel` beneath the chip with
`lapEvidenceDescription` as its explanatory title; a summary can omit the lap time without hiding
which Personal Best evidence produced its reading.

Recommendation responses keep the current Race Week's `percentileRank` separate from the historical
`expectedPercentile` used for pace projection. A projected-only car has no place in the current Field,
so its `percentileRank`, `topSharePercent`, and `fieldSize` are null; label its Expected Percentile
instead of presenting it as a current Field result, and format it with `expectedPercentileLabel`,
never `percentileLabel`.

## API client

All fetch calls go through `src/services/api.ts`, which builds on the request core in `src/services/http.ts`. Never call `fetch()` directly in pages or components. Response types in `api.ts` must stay in sync with `ResponseDtos.cs` in `src/ApexRacers.Api/Dtos/`.

The scoped Driver methods use authenticated discovery/Follow lists and body-based, purpose-bound
references for detail, comparison and Follow requests. They support `AbortSignal`; Dashboard and
Compare include protected personal/shared cards and own-User withdrawal. Ordinary API startup
keeps their protected catalog unavailable. Read the
[reference integration contract](../docs/research/driver-scoped-references.md) and
[browser validity record](../docs/research/driver-browser-validity.md) before changing these flows.

The telemetry preview response contains only `persisted`, lap counts and best time. Its page
distinguishes saved private laps from an unsaved preview; recorder identity and untrusted catalog
labels are not response fields. Production upload/My Laps routes remain unavailable while real
ownership proof and protected private dispatch are integrated.

Race-week response fields, request parameters, and route state use `raceWeekIndex`; keep that value
unchanged when calling the API and use `raceWeekNumber` / `raceWeekLabel` only for presentation. See
[`CONTEXT.md`](../CONTEXT.md) for the canonical Race Week Index / Race Week Number vocabulary.

The client requests `cache: 'no-store'`, including retries. Its **401 interceptor** silently
exchanges the stored refresh token for a new JWT via `POST /api/auth/refresh`, then retries once
only if the original User still owns the session. Concurrent 401s within one tab share one refresh.

Independent read-only page requests use `src/hooks/useResource.ts`. Its fetcher receives an `AbortSignal`; pass
that signal through the matching `api` method so dependency changes and unmounts cancel the request.
The hook owns loading, stale-result suppression, typed `IRACING_NOT_LINKED` classification, and generic
errors. Render those non-data states with `ResourceView`, and declare deliberately optional overlays
with the hook's typed `onNotLinked` / `onError` fallbacks. Mutation-owned lists, debounced searches,
uploads, and domain workflows keep their focused local state machines.

Sensitive Driver reads use `src/hooks/useDriverResource.ts` and `driverResource.ts`: each current
read repeats at 15 seconds, and display expires within 30 seconds of its check start on wall and
monotonic clocks. Selection/owner replacement, withdrawal, offline and browser suspension discard
the current display; resumption rechecks. Stale success/error cannot publish and failed reads cannot
substitute cached Driver data. `driverDisclosure.ts` coordinates those events across tabs. Its
User-keyed pending withdrawal contains only the original operation UUID and scope, and remains a
display veto across reload until confirmed. A frozen browser cannot erase pixels while no code
runs; resume clears state before redisplay. `features/rivals/useRivalComparison.ts` uses the same
bounded hook while owning selection and successful-removal invalidation.

## Authentication

The signed-in session — tokens, decoded claims, persistence, and the silent refresh — is owned by `src/services/session.ts`, not by a React context. `AuthContext` (`src/context/AuthContext.tsx` + `AuthProvider.tsx`) is a thin binding over it. Use the `useAuth()` hook — never read tokens or decode JWT claims outside `session.ts`.

- **Access token** (15-min JWT) and **refresh token** (7-day, rotating) are both stored in IndexedDB via `src/services/db.ts` under keys `ar_token` and `ar_refresh_token`.
- On app load, `AuthProvider` awaits `session.restore()`, which checks whether the stored JWT is expired. If it is but a refresh token exists, it silently calls the refresh endpoint to restore the session without re-login.
- `logout()` revokes the refresh token server-side (`POST /api/auth/logout`) before clearing local state via `session.clear()`.

## Contexts

| Context              | Hook(s)                                                           | Purpose                                                                                                                                                                                   |
| -------------------- | ----------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `AuthContext`        | `useAuth()`                                                       | User (binding over `session.ts`), login/logout, profile updates, role, alerts toggle                                                                                                      |
| `ThemeContext`       | `useTheme()`                                                      | `auto`/`light`/`dark` theme; applies class to `<html>`; persists to API                                                                                                                   |
| `FeatureFlagContext` | `useFeatureFlags()`, `useFeatureFlag(key)`, `useIracingSurface()` | Fetches the public/current-user flag set; exposes `isEnabled` + owner-specific `ready`, a single-key helper, and the shared iRacing surface (provenance; catalog vs Driver data)          |
| `PaceSourceContext`  | `usePaceSource()`                                                 | App-lifetime Personal Best evidence choice shared by percentile, week, recommendations, analytics, dashboard, and alerts; defaults to official Race Laps and resets when the User changes |

## Design system

All sizing scales continuously with viewport width via `clamp()`. Use the utility classes from `index.css` — do not use ad-hoc Tailwind classes for the same purposes.

**Primary accent is cyan** — use `text-primary-container` / `bg-primary-container` / `border-primary-container`. The old green tokens (`text-primary-fixed-dim`, `#00FF88`) are removed.

**Typography:** `text-page-title`, `text-section-head`, `text-eyebrow`, `text-body-fluid`, `text-small-fluid`, `text-th`, `text-kpi-value`, `text-mono-fluid`

Inter, JetBrains Mono, Sora, and Material Symbols Outlined are self-hosted through the Fontsource
imports in `src/main.tsx`. Font license provenance and upgrade instructions live in
[`public/licenses/README.md`](public/licenses/README.md).

**Gold accent** — `text-gold` / `bg-gold` / `border-gold` / `shadow-gold` are the only sanctioned gold tokens, reserved for the ELITE/premium tier accent on badges and trophies. Never hardcode `#FFD700`.

**Layout:** `page-wrap`, `card-r`, `card-shadow`, `scan-texture`, `card-p`, `card-hp`, `kpi-p`, `td-p`, `th-p`, `gap-fluid`, `gap-fluid-lg`, `btn-fluid`, `btn-fluid-sm`, `grid-kpi`, `grid-cards`

Use `card-shadow` for shared card elevation and `scan-texture` for the optional diagonal header/hero
texture. Their theme-aware values live in `index.css`; do not copy the underlying CSS literals into
components.

**Loading messages:** render a data-loading label with `LoadingIndicator`, which keeps the label
static at full contrast and pulses only a decorative dot. Other in-progress text, such as a button's
pending label, stays plain text. Never put `animate-pulse` on text: its half-opacity keyframe fails
WCAG AA contrast (#671).
