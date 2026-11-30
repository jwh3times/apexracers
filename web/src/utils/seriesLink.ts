/**
 * Where a series' current week links. Race Week detail is a legacy Driver surface the Demo
 * surface alone serves (#590); under live data alone the link opens the series' schedule, which
 * the catalog serves under either provenance. Pass `useIracingSurface().driverData`.
 */
export function seriesWeekPath(
  seriesId: number,
  raceWeekIndex: number,
  driverData: boolean
): string {
  return driverData ? `/series/${seriesId}/weeks/${raceWeekIndex}` : `/series/${seriesId}/schedule`;
}
