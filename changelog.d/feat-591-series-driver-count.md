### Changed

- The series list no longer reports an exact count of the Drivers racing each series this week,
  except in the synthetic Demo preview. Outside Demo, `GET /api/series` returns `driverCount: null`
  (not zero) for every series, and the series cards show no Driver count. The Car count is
  unchanged. An exact Driver count is a grouped figure that the accepted Driver ownership design
  releases only after review, and this public route is reachable without signing in, so it stays
  withheld once live data exists.
