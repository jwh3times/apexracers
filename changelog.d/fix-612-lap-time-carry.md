### Fixed

- Lap times whose seconds round up to a whole minute now carry into the minutes (#612). A time
  such as 59.9999 s showed as `0:60.000` and now shows `1:00.000`, wherever the app formats lap
  times: series, catalog, driver, telemetry and comparison pages. Every other lap time displays
  exactly as before, including how half-millisecond values round. The shared formatter now has its
  own colocated test.
