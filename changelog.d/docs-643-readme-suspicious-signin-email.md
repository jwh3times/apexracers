### Changed

- Contributor docs: the README's Transactional email section now lists every account email the API
  sends (#643). It named four kinds and missed the suspicious sign-in notice, which carries a
  password-reset link, the notice to an already-registered address, the email-change notice to the
  old address and the confirmation that a deletion was cancelled. The README and `.env.example`
  also said that with no email provider configured the API logs each email's subject; it logs only
  a warning that the message was withheld, and both now say so. The `APP_BASE_URL` comment in
  `.env.example` now says it builds every link in account emails, deletion and security notices
  included.

  No product behavior changes.
