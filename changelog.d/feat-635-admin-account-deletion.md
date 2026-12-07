### Added

- An Admin can start an account deletion for a User who asked by email from the account's address
  (#635). On the Admin page's Users tab, **Delete account** asks for a reason, which is required
  and recorded with the Admin who started it. From there the request is exactly a self-service
  one: the only Admin account is refused, the account enters Pending Deletion for 7 days, every
  session is signed out, and the User is emailed the same link that cancels it. Starting one for an
  account already pending changes nothing, and the page says no new email was sent. The new route
  is `POST api/admin/users/{userId}/deletion`.
- A **Pending Deletions** tab on the Admin page lists every account in Pending Deletion, soonest due
  first: its due date, whether the User or an Admin started it (with the Admin and their reason),
  and whether the cleanup has started removing it or is stuck on it, with when and why. The new
  route is `GET api/admin/pending-deletions`. Both new routes are Admin-only.

### Changed

- The Privacy Policy says an email request from the account's address starts the same deletion,
  including the email with the link that cancels it.

### Fixed

- The notifications bell's accessible name now includes its alert count ("Notifications, 2
  alerts") whenever the badge shows one. Before, a screen reader announced only "Notifications",
  which didn't match the visible count.
