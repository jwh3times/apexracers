### Changed

- Contributor docs: the private-upload lifecycle research note, the `RemoveUserAsync` summary and
  the PostgreSQL User-removal test summary now describe the whole User-delete fence (#640). They
  said a User with no Driver grant always passes it. The fence also refuses the account while a
  publication admission on the User's grants is unfinished, or while an unfinished publication
  release names the User, so a User with no grant can still be refused.

  No product behavior changes.
