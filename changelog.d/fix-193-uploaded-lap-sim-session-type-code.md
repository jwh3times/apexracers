### Fixed

- An uploaded `.ibt` lap is now typed by the Sim Session it was driven in, not by the event (#193).
  The type comes from the session the recording's `SessionNum` channel names in its session info:
  practice and lone practice are Practice, open and lone qualifying are Qualifying, a race is
  Race, and anything else, or a recording with no session data, is Unknown. A qualifying run
  driven at a race event no longer counts as a Race lap, and the event's `EventType` is no longer
  read or stored.
- A recording that spans several Sim Sessions, such as practice, qualifying and the race of one
  event, is stored as one private upload per Sim Session in a single step, so each set of laps
  carries its own type. Uploading the same recording again stores nothing new. A new
  `SimSessionNumber` column on private uploads is part of each upload's identity and cannot change
  once stored; the migration that adds it is forward-only.

### Changed

- The uploaded-lap filter on percentile calculations offers Practice, Qualifying and Race only.
  `TimeTrial` and `LoneQualify` are retired in place, as `docs/adr/0009-retired-upload-session-types-stay-in-policy-v1.md`
  decided: a request that names either is refused with `400`, while their stored numbers and
  existing percentile selection keys stay valid, and the selection policy stays at version 1.
