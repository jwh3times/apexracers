### Changed

- Agent and contributor docs: `web/e2e/` Playwright tests can now be proven by `test-prover`, and run
  locally, against an isolated stack instead of the `docker compose` one. The stack is a throwaway
  PostgreSQL container seeded with `--ci --demo`, the built SPA, and the Release API that
  Playwright starts itself, following `e2e.yml`. `docs/agents/test-proof.md` no longer calls these
  tests unprovable, and the `react-frontend` agent gains the recipe beside its `docker compose` one.
  The specs that run SQL through `e2e/helpers/db.ts`, and `web/privacy-e2e/`, still need more
  than this stack. No product behavior changes.
