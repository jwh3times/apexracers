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
