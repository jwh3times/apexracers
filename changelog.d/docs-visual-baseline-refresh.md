### Changed

- Contributor docs: the react-frontend agent's testing rules and `web/README.md` say when a visual
  baseline needs refreshing. A branch that changes the text or layout of a page the screenshot tests
  capture (home, login, terms, privacy) refreshes that page's baseline on the branch before its PR
  is ready; otherwise the `Playwright E2E` check goes red, as it did on #632 and #644.

  No product behavior changes.
