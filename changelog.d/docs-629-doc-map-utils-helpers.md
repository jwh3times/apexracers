### Changed

- The docs refresh now updates the frontend docs that list the `web/src/utils/` helpers when a
  helper is added, renamed or removed (#629). Before, it updated them only for contexts, components
  and services. The Doc map in `docs/agents/docs.md` now sends such a change to the `web/README.md`
  project structure and to the `react-frontend` agent sections that name helpers. The app is
  unchanged.
