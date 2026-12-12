# Test proof

How `test-prover` runs one test on its own here, and how it tells a run that tested nothing from a
pass.

## Test commands

- `web/`: Vitest, `src/**/*.{test,spec}.{ts,tsx}`.
  - One file: `npx vitest run <file>`; one test by name: `npx vitest run <file> -t "<name>"`.
  - The count is Vitest's `Tests  N passed (N)` line, which `mutate.mjs` reads already.
  - The scratch worktree links `web/node_modules`.
- repo root: the .NET suite, `src/ApexRacers.Tests/**/*Tests.cs` (xUnit v3 on Microsoft Testing
  Platform).
  - One test class (a file holds one):
    `dotnet test --project src/ApexRacers.Tests/ApexRacers.Tests.csproj --filter-class <class>`,
    with `<class>` fully qualified (`ApexRacers.Tests.Models.FieldPercentileTests`); one test by
    name: the same with `--filter-method <class>.<name>`. A bare class name matches nothing.
  - The count is MTP's `Test run summary:` block, which `mutate.mjs` reads already.
  - The scratch worktree needs nothing: `dotnet test` restores and builds on its own (about 30
    seconds the first time).
  - Not provable without a running Docker engine: the classes in `PostgreSqlCollection` (they use
    `PostgreSqlFixture`) or with `IClassFixture<AzuriteFixture>` start containers, and fail at
    fixture start without one. The `Restore/` tests also need the pinned legacy commit in the
    history (`docs/research/driver-migration-restore.md`), and the `References/` browser rehearsal
    needs a built `web/dist`.
- repo root: `scripts/*.test.mjs`, node's built-in test runner.
  - One file: `node --test <file>`; one test by name:
    `node --test --test-name-pattern="<name>" <file>`, with `<name>` regex-escaped.
  - The count is node's `ℹ tests N` line, which `mutate.mjs` reads already.
  - The scratch worktree needs nothing: the root `package.json` has no dependencies.
- repo root: `scripts/*_tests.py`, Python `unittest`. CI runs only
  `scripts/driver_privacy_contract_tests.py` (Driver Privacy Contract); the others belong to
  research probes.
  - One file: `python3 -m unittest <file>`; one test by name:
    `python3 -m unittest <file> -k <name>`.
  - The count is unittest's `Ran N tests` line, which `mutate.mjs` reads already.
  - The scratch worktree needs nothing.
- `web/`: Playwright, `e2e/*.spec.ts` (`playwright.config.ts`), against an isolated stack rather
  than `docker compose`.
  - One file: `npx playwright test <file> --workers=1`; one test by name: the same with
    `-g "<name>"`. Set the environment the isolated-stack recipe lists (`VAR=value` before the
    command, or a script the command runs). The recipe is the `react-frontend` agent's "Running
    E2E against an isolated stack" (`.claude/agents/react-frontend.md`).
  - The count is Playwright's summary, which `mutate.mjs` reads already. A Demo spec run without
    `E2E_DEMO=1` skips itself and reads as a zero match.
  - The scratch worktree links `web/node_modules`; never run `npm ci` in it, which would wipe the
    checkout's linked folder. It also needs the recipe's seeded throwaway Postgres, and the SPA
    built and copied into the worktree's own `src/ApexRacers.Api/wwwroot/`, redone in the command
    for a mutation under `web/src/`. With nothing on `:8080`, Playwright's `webServer` starts the
    worktree's Release API.
  - `ports: 8080`, where `webServer` starts the API. `mutate.mjs` refuses a run while something
    listens there, such as the compose API, and names the port: the config reuses a server only
    outside CI, and every run sets `CI=true`, so a busy port would otherwise fail as a bare
    `error`. The recipe's throwaway Postgres is not listed: it must be up for the run.
  - Not provable this way: the specs that call `e2e/helpers/db.ts` (`admin.spec.ts`,
    `gating.spec.ts`) need `E2E_DATABASE_URL` and a local `psql`; without them they fall back to
    `docker compose exec` and the compose database.
- `web/privacy-e2e/` (`playwright.privacy.config.ts`): not provable here. It needs a Release build
  and its synthetic hosts.
