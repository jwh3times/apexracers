### Fixed

- An uploaded `.ibt` recording whose lap counter falls back and climbs again is no longer refused
  with `400` (#624). In real recordings iRacing's `LapCompleted` count drops and rises over laps
  already counted: a one-sample reset to the pits, the swings after the checkered flag, a lap
  counted on pit road and then taken back. Each climb recorded the same lap number again. A lap now
  completes only when the count passes the highest lap already completed in its Sim Session, so
  each lap is read once; across 386 real recordings, none is refused (56 were).
- Each lap read from an `.ibt` recording now carries its own lap time, not the previous lap's
  (#626). iRacing posts a lap's time 2 to 144 samples after the lap completes, never on the same
  sample, so the parser was reading the time one lap late and losing the last lap's time. A lap's
  time is now the next time iRacing posts after it completes; a lap that never gets one is kept as
  an untimed, invalid lap. Telemetry uploads are still turned away in every environment, so no
  stored lap carries the shifted times.
