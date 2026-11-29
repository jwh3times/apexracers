### Changed

- The project guides, README, features page and research notes now describe real iRacing data
  collection as closed. The ingestion worker and the API's on-demand fetches stop before any iRacing
  call, and turning on `iracing-live` makes the legacy Driver pages report that they are
  unavailable. They no longer present ingestion, live fetching or account deletion as working.
- The README's iRacing credential instructions point to iRacing's OAuth client registration page,
  which currently says new client IDs are paused, instead of telling readers to contact iRacing
  support. They also note that the API uses the same credentials as the worker.
- The two dated iRacing terms notes record that the October 2026 Terms of Use no longer offer a
  written-consent route for derivative or commercial use of iRacing data. No behavior changes.
