/**
 * Every iRacing-gated route, as the Demo surface renders it with the synthetic catalog that
 * `dotnet run --project src/ApexRacers.Seeder -- --ci --demo` seeds. The accessibility and CSP
 * specs both walk these routes; the CSP spec checks that its route groups cover exactly this set.
 *
 * Ids mirror src/ApexRacers.Seeder/CiCatalogSeeder.cs (CiCatalog) — keep in sync.
 */
const SERIES_ID = 9900;
const SEASON_ID = 99001;
const WEEK = 1;
const CAR_ID = 9911;
const TRACK_ID = 9951;
const SUBSESSION_ID = -(SEASON_ID * 10000 + WEEK * 100); // week 1, car index 0

/** Gated catalog and race routes. */
export const PUBLIC_GATED = [
  '/series',
  `/series/${SERIES_ID}/schedule`,
  `/series/${SERIES_ID}/standings`,
  `/series/${SERIES_ID}/weeks/${WEEK}`,
  `/series/${SERIES_ID}/weeks/${WEEK}/strategy`,
  `/races/${SUBSESSION_ID}`,
  '/cars',
  `/cars/${CAR_ID}`,
  '/tracks',
  `/tracks/${TRACK_ID}`,
];

/** Gated routes that render the signed-in Driver's own data. */
export const AUTHED_GATED = [
  '/analytics',
  '/progression',
  '/recommendations',
  '/races',
  '/leaderboards',
  '/compare',
  '/live',
  `/series/${SERIES_ID}/weeks/${WEEK}/cars/${CAR_ID}/percentile`,
];
