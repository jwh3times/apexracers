### Added

- An account linked to a Driver can now delete itself from Settings → Delete account (#634); it was
  refused before. Its Driver data stops being used the moment deletion is requested: nothing reads
  it, writes a new copy of it or grants new access to it. The account's Driver grants are left as
  they are for the 7 days, so cancelling the deletion gives Driver access back exactly as it was.
- When the 7 days end, the 30-minute cleanup first records the deletion in the independent
  enforcement journal, then closes every Driver association the account has ever had, and removes the
  account once any writer still working on its data has finished. The deletion counts from the end
  of the 7 days however late the cleanup gets to it, so the account's own Driver data is erased
  within 7 days of that, at most 14 days from the request.
- If the journal can't record the deletion, the request stays in Pending Deletion, is marked stuck
  with the reason, and is retried on every pass. It is handed back, so its owner can still cancel
  it, only when the journal confirms it recorded nothing; a write that may have landed keeps the
  deletion going.

### Changed

- The privacy acceptance matrix's COPY-04 row now says that Driver-data access stops at the request,
  that the 7 days are a window for cancelling in which nothing is processed (not the dormant grace),
  and that owned live data is erased within 7 days of the window ending, at most 14 days from the
  request, and backup copies within 14 days of it.
- Only one cleanup pass works through due account deletions at a time, so two hosts running side by
  side during a deploy never act on the same request.
