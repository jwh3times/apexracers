### Added

- `AGENTS.md` says how the Microsoft Testing Platform runner combines test filters: repeating
  `--filter-class` runs every class named, but adding `--filter-method` keeps only the tests that
  match a class and the method pattern too, so a method outside the named classes ends
  `Zero tests ran` (exit code 8) and needs a run of its own. No product behavior changes.
