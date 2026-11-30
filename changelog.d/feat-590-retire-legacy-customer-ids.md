### Changed

- With live data on and the Demo preview off, the app now shows only the Series, Schedule, Car and
  Track catalog. Standings, race detail, leaderboards, Rivals, compare, percentile, analytics and
  the other Driver pages are hidden from navigation, and a direct link shows the "coming soon" page
  instead of an error. The server already refused those routes outside Demo; they stay refused
  because their responses carry other Drivers' iRacing Customer IDs, which iRacing allows to be
  shown only with that Driver's consent. Series cards and the Dashboard and Profile series lists
  link to the series schedule instead of Race Week detail in that mode. The Demo preview is
  unchanged.
- The race-pace card and the "(you)" row on race detail now follow the Driver the server resolves
  for you, not the Customer ID saved on your profile.

### Removed

- The percentile page no longer offers a manual iRacing Customer ID lookup, and
  `GET /api/series/{seriesId}/weeks/{raceWeekIndex}/cars/{carId}/percentile` and
  `GET /api/subsessions/{id}/laps` no longer take a `customerId` query parameter. Both always
  answer for your own Driver, so neither can be pointed at another Driver.
