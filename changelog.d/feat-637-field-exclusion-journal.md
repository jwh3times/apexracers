### Added

- A Field Exclusion now survives a database restore (#637). Each one is also written to the
  independent write-once journal, recording only the operation, the Customer ID, the date the
  Driver asked and when it was applied: no User, Admin or note. At startup, and on every 30-minute
  cleanup pass, the API compares the database with the journal. It puts back any exclusion a
  restore dropped, keeping its original dates, and invalidates the stored copies that counted the
  Driver again. It also journals any exclusion applied before this release.

### Changed

- Applying a Field Exclusion writes to the journal before the database records it. When the
  journal can't confirm it, the Admin page shows a 503, "Field Exclusion is unavailable: the
  journal couldn't confirm it, so it isn't in force yet. Retry later.", and nothing is recorded. A
  server with no journal configured, such as a local or CI one, refuses every new exclusion.
- Until the API has reconciled Field Exclusions with the journal, every Real Field returns 503
  rather than one that might count an excluded Driver again. That covers Percentile Rank, Car
  recommendations, Week Detail Car stats, series Car counts, Rival suggestions and comparisons,
  and race summaries. Reconciling takes moments after a start. When it fails, it is retried every
  minute, and output is closed again by any later pass that can't confirm the exclusions. Demo
  data is unaffected.
