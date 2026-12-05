### Changed

- Pages format a Percentile Rank through the shared `percentileLabel` helper instead of inline
  (#618): the Percentile Car page's headline and stat grid, and the Percentile Rank on the
  Recommendations page. An Expected Percentile, which is not a Percentile Rank, now has its own
  `expectedPercentileLabel`, used on the Recommendations and Strategy pages. Every page shows the
  same text as before; win percentages keep their own formatting.
