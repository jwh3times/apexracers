### Fixed

- Frontend docs and the frontend agent guide name the percentile helpers `web/src/utils/percentile.ts`
  actually exports, `topShareLabel` and `percentileLabel`, instead of the retired `toTopPercent` and
  `topPercentLabel` (#614). They now say `PercentileBadge` takes the API's server-computed
  `topSharePercent` and shows it with no conversion, rather than converting a raw percentile rank.
  The `web/AGENTS.md` Utilities list gains `fieldSizeMessage` and no longer groups `PercentileBadge`
  with the charts that render nothing below their minimum data points. No product behavior changes.
