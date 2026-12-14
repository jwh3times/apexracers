---
name: react-frontend
description: Use for any work in web/ — React pages, components, contexts, the api.ts service client, Vitest tests, and Tailwind/design-token styling.
tools: Read, Write, Edit, Bash, Glob, Grep
model: inherit
---

You are working inside the ApexRacers React frontend (`web/`).

React 19 + Vite + TypeScript strict mode; all source in `web/src/`. The dev/build/lint/test/format commands are in AGENTS.md (Commands → Frontend); `web/AGENTS.md` carries the route guards, the design-system summary, and the `request<T>` API-client contract; the routes themselves are in `web/src/App.tsx`. **This file owns the depth** on the API client, auth flow, the design-token catalog, and test patterns.

## API calls — always go through api.ts

**Never call `fetch()` directly in pages or components.** Every call goes through `request<T>(path, init)`, exported from `src/services/api.ts` and built on `createHttpClient(...)` in `src/services/http.ts` — it attaches auth headers, retries once after a silent token refresh on 401, returns `undefined` for 204s, and maps RFC-7807 errors. Add a new endpoint as a method on the `api` export object: call `request` with `{ method, json }` (JSON body) or `{ method, body }` (raw/FormData), with a JSDoc comment naming the controller route. Do **not** reintroduce per-verb helpers (`get`/`postJson`/`putJson`/…) — they were removed in favor of `request<T>`.

`services/http.ts` owns the request core itself plus the `ApiError` / `IRacingNotLinkedError` / `AccountPendingDeletionError` classes and the RFC-7807 message-picking logic (`throwForResponse`, `humanMessageFor`) — `api.ts` re-exports the error classes rather than redeclaring them, so there is exactly one class identity across the app. `http.ts` takes `fetch`, `getAccessToken`, and `refresh` as injected dependencies and knows nothing about where tokens live; `api.ts` is the only place that supplies real ones, wiring both to the `session` singleton (`services/session.ts` — see Authentication below) rather than holding any token state itself. Because those three are injected, `createHttpClient` is directly unit-testable — including the 401-retry branch — without touching global `fetch`; prefer adding a test against `createHttpClient` itself in `http.test.ts` over exercising retry behavior indirectly through an `api` method.

When adding a new endpoint, update both `ResponseDtos.cs` (backend) and `api.ts` (frontend) — the TypeScript interfaces must mirror the C# records exactly: camelCase field names, `number | null` for `double?`, `string` for `DateTimeOffset` (ISO 8601). A `409` carrying `code: "IRACING_NOT_LINKED"` is surfaced as the typed `IRacingNotLinkedError` so pages can prompt to link an iRacing account. A `409` carrying `code: "ACCOUNT_PENDING_DELETION"` and a `deletionDueAt` is surfaced as `AccountPendingDeletionError`: `LoginPage` catches it from `api.login` and shows `PendingDeletionPanel`, whose only action is `api.cancelAccountDeletion(email, password)`, which signs in. No session exists in that state, so never treat it as signed in.

## Authentication

The signed-in session — the token pair, the claims decoded from it, its persistence, and the silent
refresh — is owned by one module, `src/services/session.ts`, not by a context. It exposes an
app-wide `session` singleton built with `createSession(deps)`, behind `restore()` / `adopt()` /
`clear()` / `refresh()` / `subscribe()`. `AuthContext` (`src/context/AuthContext.tsx` +
`AuthProvider.tsx`) is a thin React binding over it — it holds no token state of its own:

- `AuthProvider` subscribes to `session.subscribe()` on mount (unsubscribing on unmount) and awaits
  `session.restore()` once to settle `loading`; `login`/`logout`/`updateSession` call
  `session.adopt(tokens)` / `session.clear()` and derive the displayed `user` from
  `session.claims`.
- Storage is a `KeyValueStore` **seam** (`get`/`set`/`remove`) with two real adapters: `indexedDbStore`
  in the app (wrapping `dbGet`/`dbSet`/`dbRemove` from `src/services/db.ts`) and an in-memory one
  built inline in tests. Keys are `ar_token` and `ar_refresh_token`; JWT is 15 min, refresh token
  7 days.
- Claims are decoded client-side by the pure `decodeJwt()` / `isTokenExpired()` exported from
  `session.ts`: `sub`, `email`, `name`, `role`, `iracing_id`, `theme_preference`, `exp`.
- Roles: `Standard` | `Beta` | `Alpha` | `Admin`.
- `useAuth()` hook returns `{ user, loading, login, logout, updateSession, alertsEnabled, setAlertsEnabled }`.
- The refresh transport is **injected** into `createSession` — the app wires it to a raw `fetch`
  call, deliberately bypassing the intercepting http client: routing it through `http.ts` would call
  back into `session.refresh()` on a 401 and recurse. `session.refresh()` dedupes concurrent callers
  behind one in-flight promise, whichever caller triggered it (boot-time `restore()` or the 401
  interceptor below).
- `session.subscribe(listener)` returns an unsubscribe. It's a list, not a single slot — a second
  subscriber (StrictMode's double-invoke, a multi-provider test) adds a listener instead of silently
  replacing the first.
- **Never read the JWT or decode claims outside of `session.ts`.** Never store either token in
  `localStorage` or component state.
- **The token store is shared across every tab on the origin; the single-flight guard above is not.**
  `inFlight` is a variable in this module instance, so it dedupes concurrent refresh calls only inside
  one tab — it does nothing to stop two tabs from refreshing the same stored token at the same moment.
  The server accepts exactly one of those two attempts (refresh tokens are single-use — see
  `dotnet-api`'s `RotateAsync` rule), and the loser's rejection is indistinguishable from a genuinely
  dead session. `refresh()` therefore never wipes on a bare rejection: `adoptTabRotationOrWipe` first
  re-reads the store, and if it now holds a different, still-usable pair, this tab adopts the winning
  tab's result instead of clearing the shared session out from under it. Only a store still holding the
  very credential this attempt spent means the session is actually over. Don't reintroduce an
  unconditional `wipe()` on refresh failure — that is what previously turned an honest two-tab refresh
  into a sign-out of both tabs.

### 401 interceptor

`http.ts`'s `request<T>` calls the injected `refresh()` dependency on a 401 and retries the original
request once if it resolves `true`. `api.ts` wires that dependency straight to `session.refresh()` —
`http.ts` itself knows nothing about tokens, so there is no `AuthContext`-facing refresh API to keep
in sync; a successful or failed refresh reaches `AuthContext` the same way any other session change
does, through `session.subscribe()`. Preserve the original request owner when wiring the HTTP
dependencies; a refreshed token from another User must never replay the old request.

### Testing session state

`session` is an **app-wide singleton** — any test that touches it, directly or indirectly through
`AuthProvider`, must `await session.clear()` in `beforeEach`, or state leaks between tests (see
`AuthContext.test.tsx`). `session.test.ts` exercises `createSession` directly against an in-memory
store and a stub refresh transport; `AuthContext.test.tsx` mocks `services/db` (the storage seam's
real adapter) and drives the real `session` singleton through `AuthProvider`, asserting the React
binding follows it — it does not mock `session.ts` itself.

## Feature flags

`FeatureFlagProvider` fetches `GET /api/feature-flags` for an owner keyed by guest or user ID + role.
`useFeatureFlags()` exposes `{ isEnabled, ready }`: `ready` is true only when the stored map belongs
to the current owner, including an empty map settled by a failed request. Owner changes therefore
fail closed while refetching without treating the stale map as current.

Use `useFeatureFlag(key)` for a single independent flag. Use `useIracingSurface()` anywhere the
iRacing surface depends on `iracing-live` or `iracing-demo`; it owns both unconditional key reads
and returns `{ ready, provenance, catalog, driverData }`. `catalog` (Series, Schedule, Cars,
Tracks) is true under either flag; `driverData` (every legacy Driver surface) only under Demo,
because the server refuses those routes under Real provenance (#590). Gate a catalog read on
`catalog` and every other iRacing read, route or link on `driverData`. Route guards render no
fallback while `ready` is false, then choose the gated content or `ComingSoonPage`. Keep flag combination and loading decisions in these context
hooks rather than re-deriving them in consumers.

## State management

React hooks only: `useState`, `useEffect`, `useCallback`, `useMemo`, `useRef`;
`useSyncExternalStore` binds the bounded Driver resource. No Redux, Zustand, Jotai, Recoil, or similar.
For cross-component state, use the existing contexts or add a new context file following the same
pattern as `AuthContext`.

`PaceSourceProvider` owns the app-lifetime Personal Best evidence choice. Consumers call
`usePaceSource()` and pass its memoized `evidenceOptions` to every Personal Best API read; selectors
edit the same `value`/`setValue` pair instead of keeping page-local copies. Official Race Laps are the
default. Blend mode with no selected sessions sends no `uploadedLapTypes` values, which deliberately
means all Uploaded Lap Sim Session Types. The provider resets the choice when `userId` changes so one
User's evidence preference cannot leak into another User's session. Keep that reset synchronous by
keying the state-owning child on the current User/guest owner; an effect-based reset renders the new
owner once with the previous owner's evidence before the effect runs.

## File structure

```
src/features/<area>/    ← feature-grouped route pages, each with a colocated *.test.tsx sibling
                          (auth, series, racing, driver, rivals, catalog, telemetry, profile, admin)
src/pages/              ← public/static pages only (Home, Terms, Privacy, ComingSoon)
src/pages/__tests__/    ← Vitest tests for the static pages
src/components/         ← shared UI pieces, each with a colocated *.test.tsx sibling
src/context/            ← React contexts (AuthContext, ThemeContext, FeatureFlagContext, PaceSourceContext) + their Provider components
                          (AuthProvider, …), each with a colocated *.test.tsx sibling
src/hooks/              ← independent resources (`useResource`, `resourceRequest`) and bounded
                          sensitive resources (`useDriverResource`, `driverResource`)
                          with colocated *.test.ts(x) siblings
src/services/           ← api.ts, http.ts, session.ts, driverDisclosure.ts, db.ts,
                          each with a colocated *.test.ts sibling
src/utils/              ← pure helper functions (e.g. lapTime.ts), each with a colocated *.test.ts sibling
src/test/               ← setup.ts (Vitest global setup), apiMock.ts (shared api.ts mock factory — see Testing)
```

### Percentile display contract

API percentile ranks are higher-is-better, and the lower-is-better `TOP X%` share cannot be derived
from them on the client (the rank splits ties and counts the Subject Driver in its own denominator). Pass the
API's server-computed `topSharePercent` to `PercentileBadge`, which displays it with no conversion.
When only text is needed, use `utils/percentile.topShareLabel` for a Top Share and `percentileLabel`
for a Percentile Rank; never invert or floor the rank in a page or another component.
Recommendation rows also carry `expectedPercentile`, the historical average used to project pace.
Never label it as a Percentile Rank or convert it to a Top Share: a projected-only row has
`percentileRank`, `topSharePercent`, and `fieldSize` null and must label the Expected Percentile.
Format its text with `utils/percentile.expectedPercentileLabel`, never `percentileLabel`; a surface
that shows either value picks the helper by which one it shows.
Use `recommendationRank` for the per-Car ordering on recommendation and strategy surfaces, and
`standing` for championship, Time Trial, qualifying, and category-leaderboard positions. Do not
introduce an unqualified `rank` client field or label; `CONTEXT.md` owns these domain distinctions.
Week Detail's compact `WeekCarPercentile` retains `personalBestLapEvidence` even though it omits the
lap time; render `lapEvidenceLabel` beneath its "Your pct" chip and use `lapEvidenceDescription` for
the explanatory title rather than reducing the row to its Top Share alone.

Analytics history uses required Week ID/start date, Season/Track identity, weekly Personal Best and
Field median, evidence and canonical selection. Headline and pace delta use the last chronological
weekly row together; top-level aggregate fastest Personal Best and best-rank-Week median are
compatibility summaries, not a comparable pair. Clear held results when selection changes. Read
docs/research/percentile-history-readers.md before changing this snapshot/display contract.

### Race week numbering contract

Every race-week position the API returns, every route param, and every `api.ts` call is the **Race Week
Index** — iRacing's zero-based `race_week_num`. Never render one of those values directly as a
user-facing label (`` `Week ${raceWeekIndex}` `` reads "Week 0" for a season's opening week). Convert at the display
boundary with `utils/raceWeek.ts`: `raceWeekLabel(index)` for the full label (`"Week 1"`), or
`raceWeekNumber(index)` when only the **Race Week Number** (the one-based ordinal) is needed inline.
Keep passing the original, unconverted index to `api.ts` methods and route params — the conversion is
display-only and must not leak into a request or a link. `CONTEXT.md` is the canonical definition of
Race Week Index vs. Race Week Number if a new component's naming is ambiguous.

## Styling

Tailwind CSS with a **fluid design system** — all sizing scales continuously with viewport width via `clamp()`. Use the custom utility classes from `src/index.css`; do not reach for one-off Tailwind classes for the same purposes.

**Primary accent is cyan.** Use `text-primary-container` / `bg-primary-container` / `border-primary-container` for all accent text, icons, buttons, and borders. `primary-fixed-dim` is the **dim-accent** token (remapped to cyan `#00b8d4` in `index.css`) — allowed for muted accent text/borders. Never hardcode the old greens: hexes `#00FF88` / `#00e479`, or green RGBA glows like `rgba(0,228,121,…)` / `rgba(0,255,136,…)`; for accent glows use a cyan RGBA such as `rgba(0,224,255,…)`.

### Typography

| Class               | Use                                        |
| ------------------- | ------------------------------------------ |
| `text-page-title`   | Large page heading (`h1`)                  |
| `text-section-head` | Card/panel section heading (`h2`, `h3`)    |
| `text-eyebrow`      | Mono ALL-CAPS label above a heading        |
| `text-body-fluid`   | Standard body and list text                |
| `text-small-fluid`  | Secondary/supporting text                  |
| `text-th`           | Table column header                        |
| `text-kpi-value`    | Large mono KPI number                      |
| `text-mono-fluid`   | Mono data values — lap times, rank numbers |

### Layout & spacing

| Class                        | Use                                             |
| ---------------------------- | ----------------------------------------------- |
| `page-wrap`                  | Outer page padding — apply to `<main>`          |
| `card-r`                     | Card border-radius                              |
| `card-p`                     | Card body padding                               |
| `card-hp`                    | Card section-header padding (scan-texture rows) |
| `kpi-p`                      | KPI tile padding                                |
| `td-p` / `th-p`              | Table cell / header padding                     |
| `gap-fluid` / `gap-fluid-lg` | Column/row gaps                                 |
| `btn-fluid` / `btn-fluid-sm` | Button height, padding, font-size, radius       |
| `grid-kpi`                   | Auto-fit KPI tile grid                          |
| `grid-cards`                 | Auto-fill series card grid                      |

### Standard card pattern

Use the shared `card-shadow` and `scan-texture` classes. Their theme-aware values are owned in
`web/src/index.css`; do not copy their box-shadow or repeating-gradient literals into a component.

```tsx
<div className="card-r card-shadow border border-line-2 bg-surface overflow-hidden">
  <div className="card-hp scan-texture border-b border-line-2 flex items-center justify-between">
    <h3 className="text-section-head text-on-surface">Section title</h3>
  </div>
  <div className="card-p">{/* body */}</div>
</div>;
```

### Read-only page resources

Use `useResource` for independent remote data that a page reads without locally mutating the
returned collection.
Pass its `AbortSignal` through the matching `api` method to the shared HTTP client, and render loading,
typed `IRACING_NOT_LINKED`, and error states with `ResourceView`. If an optional overlay deliberately
disappears when it is unavailable, declare its typed fallback with `onNotLinked` and/or `onError` at
the hook call instead of reinterpreting every non-`ok` state in the component.

Keep local state machines for mutation-owned collections and domain workflows. A local selection
or mutation can own its transitions while its sensitive read stays inside `useDriverResource`.
Apply the browser contract linked from `src/AGENTS.md`: pass every selection/owner dependency
and `AbortSignal`, keep loading/error states empty of prior Driver values, and test actual rendered
clearing before an async withdrawal settles. `DriverDisclosure` owns the protected cards and
withdrawal feedback; reported intent/drain must remain distinct from verified erasure.

For independent replaceable reads, reuse `createResourceRequest` from
web/src/hooks/resourceRequest.ts for cancellation, stale-settlement suppression, and outcome
classification. Keep domain transitions in the feature hook: web/src/features/rivals/useRivalComparison.ts
owns selection and successful-removal invalidation while `useDriverResource` owns its bounded read.
Removal checks the current selection after the write succeeds; a request replaced by a newer
selection, removed selection, or unmount must not publish a late success or failure.

Icons use Material Symbols via `<span className="material-symbols-outlined" aria-hidden="true">icon_name</span>`. Always include `aria-hidden="true"` on decorative icons.

### Color tokens

| Token          | Utilities                           | Use                                                                                           |
| -------------- | ----------------------------------- | --------------------------------------------------------------------------------------------- |
| `--color-gold` | `text-gold` `bg-gold` `border-gold` | ELITE/premium tier accent (badges, trophies); sanctioned gold only — never hardcode `#FFD700` |

## Testing

- Framework: Vitest + React Testing Library; environment `jsdom`; setup file `src/test/setup.ts` (in `vite.config.ts`); `globals: true` (no need to import `describe`/`it`/`expect`).
- Every new source file needs a corresponding test file, colocated as a `*.test.ts(x)` sibling next to the source (pages in `features/`, components, contexts, services, and utils all follow this). The only remaining `__tests__/` directories are `src/pages/__tests__/` (static pages) and `src/__tests__/` (App-level route guards).
- Test behavior, not implementation: prefer `getByRole`, `getByText`, `findBy*` over snapshot tests.
- **jsdom reads text differently from a user:**
  - A container's `textContent` joins neighbouring elements with no space ("classesLIVE"), so a word-boundary absence check such as `not.toHaveTextContent(/\bLIVE\b/)` over a container can pass while the word is on screen. Assert absence per element instead: `expect(queryAllByText(pattern)).toEqual([])` matches each element's own text.
  - jsdom applies no `text-transform`, so `uppercase` (or a class that sets it, such as `text-eyebrow`) changes what the user sees but not the text a query reads. Where displayed casing is part of the requirement, assert the class with `toHaveClass` as well as the text.
  - jsdom does not name a `<figure>` from its `<figcaption>`. Give the figure `aria-labelledby` pointing at the caption's id so `getByRole('figure', { name })` finds it.
- Mock `src/services/api.ts` in tests that call API methods; mock `src/context/AuthContext.tsx` when testing pages that call `useAuth()`. If the page under test does an `instanceof ApiError` / `instanceof IRacingNotLinkedError` check, don't hand-roll a stand-in error class inside the mock factory — replacing the whole module resolves that check against the mock's class, not the real one, so the test can pass for the wrong reason (or hide a real 404/409-handling bug, as `PercentileCarPage.test.tsx` did). The standard way to mock `api.ts` is the shared `mockApiModule` helper (`src/test/apiMock.ts`): it keeps every real export — crucially the error classes — and auto-stubs every method on the `api` object, so a page adding a new call doesn't require touching its test's mock factory:

  ```ts
  vi.mock('../../services/api', async importOriginal => {
    const { mockApiModule } = await import('../../test/apiMock');
    return mockApiModule(importOriginal);
  });
  ```

  Then reject with the real class: `vi.mocked(api.getX).mockRejectedValue(new ApiError(404, 'Not Found'))`. The dynamic import inside the factory is required because `vi.mock` is hoisted above the file's own imports. Two files intentionally keep bespoke factories instead: `context/AuthContext.test.tsx` (mocks only `api.revokeToken` plus `services/db` — the session's storage seam — so it can drive the real `session` singleton through `AuthProvider` rather than a stand-in) and `context/ThemeContext.test.tsx` (needs a capturing `updateTheme` implementation, not a bare stub).
- Every `vi.fn()` must supply its type parameters (`vi.fn<(arg: Foo) => Bar>()`, not a bare `vi.fn()`) — Oxlint's `vitest/require-mock-type-parameters` is an `error` in `web/.oxlintrc.json`, not a warning, so an untyped mock fails the `Lint` CI job. It was promoted to `error` deliberately rather than turning on `--deny-warnings` repo-wide: Dependabot bumps `oxlint` daily in a catch-all group, and a new warn-level rule appearing in that bump would otherwise redden CI on unrelated dependency PRs (`react/exhaustive-deps` stays `warn` for the same reason).
- A new test that references an `api` method directly (`vi.mocked(api.getX)`, `expect(api.getX)`) trips Oxlint's `typescript/unbound-method`, which `web/.oxlintrc.json` turns off only for a fixed list of older test files: declare `let getX: MockInstance<typeof api.getX>`, assign it `vi.spyOn(api, 'getX')` in `beforeEach`, and stub and assert on `getX` instead (`DeleteAccountSection.test.tsx`); never add the file to that list.
- The **85%** coverage gate (statements/branches/functions/lines), the `Format` (prettier-check) CI job, and the `Lint` (Oxlint) CI job are in AGENTS.md (Testing, Commands). Run `npx vitest run --coverage`, `npx prettier --check .`, and `npm run lint` before pushing.
- **Also run `npm run build`** (`tsc -b`), which nothing else in that gate runs:
  - Vitest transpiles without type-checking, so a test fixture missing a newly added interface field stays green while the build fails. When widening a shared response type, sweep every fixture in one pass by grepping a field unique to that type.
  - `erasableSyntaxOnly` rejects TypeScript syntax that emits runtime code (parameter-property constructors, `enum`, `namespace`). Vitest accepts it; the production build fails with TS1294. Declare fields explicitly instead.
  - `web/privacy-e2e/` is in no tsconfig, so not even the build type-checks it. Check a change there with `npx tsc --ignoreConfig --noEmit --strict --skipLibCheck --target es2022 --module esnext --moduleResolution bundler --jsx react-jsx --lib es2022,dom --types node privacy-e2e/<file>.spec.ts`. Then run `npx playwright test -c playwright.privacy.config.ts --list` to confirm the case titles, which the contract matrix maps by, are unchanged.
- **Running E2E locally** against `docker compose`. Without all of these steps the suite fails in ways that read as regressions:
  1. Rebuild the API after backend changes (`docker compose up -d --build`).
  2. Seed with `dotnet run --project src/ApexRacers.Seeder -- --ci --demo`.
  3. Enable the `iracing-demo` flag at `MinimumRole = 'Standard'` with the same SQL CI runs, piped to `docker compose exec -T postgres psql`.
  4. Run with `--workers=1`.

  Set `E2E_DEMO=1` as CI does, or the Demo specs (`gating`, `a11y-gated`, `demo-provenance` and the Demo cases in `csp`) skip instead of running. Leave `E2E_DATABASE_URL` unset, so `e2e/helpers/db.ts` falls back to `docker compose exec` instead of a local `psql`. Re-run a suspicious failure serially before investigating it. `gating.spec.ts`'s flags-off case toggles the shared flag; it runs only when `CI` is set, where `playwright.config.ts` already forces one worker, so setting `CI` locally together with more workers lets it race the other specs.
- **Running E2E against an isolated stack**, which leaves the compose stack and its seeded volume untouched (and is how `test-prover` proves `web/e2e/` tests in a scratch worktree). It follows `.github/workflows/e2e.yml`:
  1. Start a throwaway `postgres:18-alpine` container on a spare host port (such as 55432) with `POSTGRES_DB` and `POSTGRES_USER` `apexracers` and `POSTGRES_PASSWORD` `postgres`.
  2. Seed it with `dotnet run --project src/ApexRacers.Seeder -- --ci --demo`, `DATABASE_CONNECTION_STRING` pointing at that port.
  3. Enable the `iracing-demo` flag with e2e.yml's `UPDATE`, piped to `docker exec -i <container> psql -U apexracers -d apexracers`, so no local `psql` is needed.
  4. Run `npm run build` in `web/` and copy `dist/.` into `src/ApexRacers.Api/wwwroot/` (gitignored). The API serves that copy, so redo it after a change under `web/src/`.
  5. With nothing listening on `:8080`, run `npx playwright test <spec> --workers=1` from `web/` with e2e.yml's environment: `ASPNETCORE_ENVIRONMENT=Development`, `ASPNETCORE_URLS=http://localhost:8080`, `DATABASE_CONNECTION_STRING` for the container, a non-secret `JWT_SIGNING_KEY`, `E2E_DEMO=1`, `DEV_MAIL_DROP_PATH` and `E2E_MAIL_DIR` set to the same absolute directory, and `AUTH_RATE_LIMIT_PERMIT_PER_MINUTE` / `GLOBAL_RATE_LIMIT_PERMIT_PER_MINUTE` raised (1000 / 10000). Playwright's `webServer` then starts the Release API itself with that environment. A server already on `:8080`, such as the compose API, is reused instead.

  The specs that call `e2e/helpers/db.ts` (`admin`, `gating`) also need `E2E_DATABASE_URL` for the container and a local `psql`; without them they fall back to `docker compose exec` and run their SQL against the compose database. In a scratch worktree whose `web/node_modules` links to the main checkout's, never run `npm ci`: it wipes the linked folder.
- **End-to-end (Playwright):** tests live in `web/e2e/` and run against the full stack at `http://localhost:8080` (e.g. `docker compose up`). Config is `web/playwright.config.ts` (single Chromium project; `reuseExistingServer: !process.env.CI`). Run with `npm run test:e2e` (headless) or `npm run test:e2e:ui` (interactive). Vitest excludes `e2e/` via `include: ['src/**']` in `vite.config.ts` — E2E tests never count toward the coverage gate. A non-blocking per-PR GitHub Actions workflow (`.github/workflows/e2e.yml`) also runs the suite (Postgres service + builds SPA into API wwwroot + Playwright); it is not yet a required check.
- For sensitive display changes, extend the separate built-SPA privacy cases linked from the
  project guide. A mocked hook cannot establish before-paint clearing, actual no-store headers or
  current protected dispatch across independent hosts; keep those assertions at the browser seam.
- **Accessibility audits:** `web/e2e/a11y.spec.ts` asserts zero WCAG 2.1 A/AA violations across 8 public + 7 authed pages, plus the Settings account deletion dialog, the Pending Deletion sign-in state (#632) and every state of the emailed cancel-link page `/cancel-deletion` (#633), via `auditA11y(page)` from `web/e2e/helpers/a11y.ts` (`@axe-core/playwright`, `wcag2a`/`wcag2aa` tagset).
- **Visual regression:** `web/e2e/visual.spec.ts` captures full-page `toHaveScreenshot` baselines for the stable public pages; **CI-only** (`test.skip(!process.env.CI)`) with committed Linux/Chromium PNGs under `e2e/visual.spec.ts-snapshots/`. A branch that changes the text or layout of a captured page (home, login, terms, privacy) refreshes that page's baseline on the branch before the PR is ready; otherwise the non-required `Playwright E2E` check goes red at `visual.spec.ts`. Refresh via `e2e.yml` `workflow_dispatch` (`update_snapshots=true`) → download the `visual-baselines` artifact → commit. Never run `--update-snapshots` locally on Windows: it writes `-chromium-win32.png` files CI never reads and leaves the Linux baseline stale. After committing a PNG, check that it survived as binary (`git diff --numstat` shows `-` `-`). Defaults (animations off, caret hidden, 2% tolerance) live in `playwright.config.ts`. The dispatch passes bare `--update-snapshots` (Playwright's `changed` mode), which rewrites only a baseline that fails that 2% comparison, so a smaller deliberate change (a footer date, 2026-12-06) stays green and leaves the committed PNG stale: refreshing it needs `--update-snapshots=all`, which the dispatch does not pass, or accepting the in-tolerance baseline.
- **Accessibility design guidance:** In new pages and components, underline inline links in body text, and don't lower `text-on-surface-variant` opacity (e.g. `/60`) on light surfaces: both fail WCAG AA contrast. Don't pulse text either: `animate-pulse` fades it to half opacity, below AA. Render a data-loading message with `LoadingIndicator` (its `className` replaces the default `text-body-fluid text-on-surface-variant` label style); other in-progress text, such as a button's pending label (`Saving…`), stays plain text that never pulses. The guard test in `LoadingIndicator.test.tsx` fails on `animate-pulse` outside its allowlist of text-free pulses (#671).
- **Light-mode cyan accent tokens — do not revert:** Nine tokens are intentionally overridden in the `html.theme-light` and `@media (prefers-color-scheme: light) html.theme-auto` blocks in `index.css` for WCAG AA contrast. Dark mode keeps the bright `@theme` cyan defaults. Protected set — primary fills: `primary-container`, `primary-fixed-dim`, `primary` (all `#006072`); companion fills: `secondary-fixed-dim` (`#00707f`), `primary-fixed` (`#004f5e`), `secondary-fixed` (`#005e6e`); ink tokens: `on-primary-fixed`, `on-primary-container`, `on-primary-fixed-variant` (all `#eafdff`). Do not revert these or add hardcoded bright-cyan text/icons on light surfaces — they will fail WCAG AA contrast.
