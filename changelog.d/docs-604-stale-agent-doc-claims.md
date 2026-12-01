### Fixed

- Contributor docs: two stale agent-doc claims are corrected (#604).
  - The board guide now says `gh project item-list` lowercases only the first character of each
    field name, built-in fields included (`status`, `linked pull requests`), instead of claiming
    built-in fields come back camelCase.
  - The react-frontend agent and the header of `web/src/test/jest-dom-matchers.d.ts` no longer say
    the jest-dom Vitest 5 fix is unreleased. jest-dom 8.0.0 ships it, but only through the
    `@testing-library/jest-dom/vitest` entry point, which the test setup does not import, so the
    shim is still needed. The header gives the steps to retire it. No product behavior changes.
