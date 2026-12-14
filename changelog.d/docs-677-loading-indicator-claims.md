### Changed

- The frontend guides now say `LoadingIndicator` renders data-loading messages, not every busy
  state: a button's pending label and the telemetry drop zone's heading stay plain text that never
  pulses. The guard test's note on the telemetry pulse now describes the upload icon pulsing while
  files upload.
- The verification guide records that an accessibility check which passes on retry, or measures a
  different value on each try, points at an animated state to read before calling it a flake (#671).
