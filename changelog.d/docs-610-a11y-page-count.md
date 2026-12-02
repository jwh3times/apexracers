### Fixed

- Frontend README: the accessibility-audit description now says `web/e2e/a11y.spec.ts` audits 7
  public pages, not 5 (#610). Both the **Accessibility audits** paragraph and the `e2e/`
  file-structure listing match the spec's `PUBLIC_PAGES` and `AUTHED_PAGES` lists (7 public, 7
  authenticated). The `e2e/` listing also gains the tracked files it was missing
  (`helpers/mail.ts`, `a11y-gated.spec.ts`, `account-reauth.spec.ts`), and the shared a11y helper's
  description names `gotoAndSettle()`. No product behavior changes.
