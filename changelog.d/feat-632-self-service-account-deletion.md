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
