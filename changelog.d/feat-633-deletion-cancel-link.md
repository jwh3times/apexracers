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
