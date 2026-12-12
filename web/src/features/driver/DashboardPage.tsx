import { Link } from 'react-router';
import { PersonalDriverCard } from '../../components/DriverDisclosure';
import { api, type DriverProfile, type UploadedBest } from '../../services/api';
import { useAuth } from '../../context/AuthContext';
import { useIracingSurface } from '../../context/FeatureFlagContext';
import { seriesWeekPath } from '../../utils/seriesLink';
import { NotLinkedCard } from '../../components/ResourceView';
import { useResource } from '../../hooks/useResource';
import { useDriverResource } from '../../hooks/useDriverResource';
import { formatLapTime } from '../../utils/lapTime';
import { topShareLabel } from '../../utils/percentile';
import { raceWeekLabel, raceWeekNumber } from '../../utils/raceWeek';
import { usePaceSource } from '../../context/PaceSourceContext';
import LoadingIndicator from '../../components/LoadingIndicator';

function trackLabel(lap: UploadedBest): string {
  return lap.configName ? `${lap.trackName} — ${lap.configName}` : lap.trackName;
}

export default function DashboardPage() {
  const { user } = useAuth();
  const displayName = user?.displayName ?? 'Driver';
  // The catalog (series) opens under live or demo data; the legacy Driver reads (profile,
  // analytics) are Demo-only, since live data alone refuses them (#590).
  const { catalog: showCatalog, driverData: showIracing } = useIracingSurface();
  const { evidenceOptions } = usePaceSource();

  const lapsResource = useDriverResource(signal => api.getMyUploadedBests(signal), [], {
    onError: { fallback: [] },
  });
  const seriesResource = useResource(signal => api.getSeries(signal), [showCatalog], {
    enabled: showCatalog,
    onError: { fallback: [] },
  });
  const profileResource = useDriverResource<DriverProfile | null>(
    signal => api.getProfileStats(signal),
    [showIracing],
    {
      enabled: showIracing,
      onError: { fallback: null },
    }
  );
  const analyticsResource = useDriverResource(
    signal => api.getMyAnalytics(undefined, evidenceOptions, signal),
    [showIracing, evidenceOptions],
    {
      enabled: showIracing,
      onError: { fallback: [] },
    }
  );

  const laps = lapsResource.status === 'ok' ? lapsResource.data : [];
  const series = seriesResource.status === 'ok' ? seriesResource.data : [];
  const profile = profileResource.status === 'ok' ? profileResource.data : null;
  const analytics = analyticsResource.status === 'ok' ? analyticsResource.data : [];
  const lapsLoading = lapsResource.status === 'loading';
  const seriesLoading = seriesResource.status === 'loading';
  const profileLoading = profileResource.status === 'loading';
  const analyticsLoading = analyticsResource.status === 'loading';
  const notLinked =
    profileResource.status === 'not-linked' || analyticsResource.status === 'not-linked';

  const recentLaps = laps.slice(0, 5);
  const totalLaps = laps.reduce((sum, l) => sum + l.lapCount, 0);
  const bestLap =
    laps.length > 0
      ? laps.reduce((best, l) => (l.bestLapSeconds < best.bestLapSeconds ? l : best))
      : null;

  // Headline driver stats come from the category the driver has the highest iRating in.
  const topLicense =
    profile && profile.licenses.length > 0
      ? profile.licenses.reduce((best, l) => (l.iRating > best.iRating ? l : best))
      : null;
  const topCareer = topLicense
    ? (profile!.career.find(c => c.categoryId === topLicense.categoryId) ?? null)
    : null;

  // Best placement = the strongest (lowest) top share across all the driver's cars.
  const bestTopSharePercent =
    analytics.length > 0 ? Math.min(...analytics.map(a => a.bestTopSharePercent)) : null;

  return (
    <main className="page-wrap">
      {/* Page head */}
      <div className="flex items-start justify-between mb-6">
        <div>
          <p className="text-eyebrow text-primary-container">Race Center</p>
          <h1 className="text-page-title text-on-surface mt-2 mb-1">
            Welcome back, <span className="text-on-surface font-bold">{displayName}</span>
          </h1>
          <p className="text-body-fluid text-on-surface-variant">
            Here&rsquo;s where your pace stands right now.
          </p>
        </div>
        <div className="flex items-center gap-3 mt-1">
          <Link
            to="/telemetry"
            className="inline-flex items-center gap-2 btn-fluid border border-line-2 bg-surface-container text-on-surface font-semibold transition-all hover:bg-surface-container-high"
          >
            <span className="material-symbols-outlined text-[17px]" aria-hidden="true">
              upload_file
            </span>
            Upload telemetry
          </Link>
          <Link
            to="/recommendations"
            className="inline-flex items-center gap-2 btn-fluid border-transparent bg-primary-container text-on-primary-fixed font-semibold transition-all"
            style={{ boxShadow: '0 0 26px -8px var(--color-primary-container)' }}
          >
            <span className="material-symbols-outlined text-[17px]" aria-hidden="true">
              auto_awesome
            </span>
            Find my edge
          </Link>
        </div>
      </div>

      <PersonalDriverCard />
      {showIracing && notLinked && (
        <div className="mb-6">
          <NotLinkedCard reason="Link your iRacing account to personalize the Race Center." />
        </div>
      )}

      {/* KPI row — lap/series tiles + driver-stat tiles (iRating / SR / avg finish) */}
      <div className="grid-kpi mb-4">
        {/* Active series */}
        {showCatalog && (
          <div className="bg-surface border border-line-2 card-r card-shadow kpi-p relative overflow-hidden">
            <div className="text-small-fluid text-on-surface-variant font-medium flex items-center gap-[7px]">
              <span className="material-symbols-outlined text-[15px]" aria-hidden="true">
                sports_motorsports
              </span>
              Active series
            </div>
            <div className="text-kpi-value mt-2 text-on-surface">
              {seriesLoading ? '—' : series.length}
            </div>
          </div>
        )}

        {/* Laps recorded */}
        <div className="bg-surface border border-line-2 card-r card-shadow kpi-p relative overflow-hidden">
          <div className="text-small-fluid text-on-surface-variant font-medium flex items-center gap-[7px]">
            <span className="material-symbols-outlined text-[15px]" aria-hidden="true">
              timer
            </span>
            Laps recorded
          </div>
          <div className="text-kpi-value mt-2 text-on-surface">{lapsLoading ? '—' : totalLaps}</div>
        </div>

        {/* Cars tracked — distinct car count, not car+track combos */}
        <div className="bg-surface border border-line-2 card-r card-shadow kpi-p relative overflow-hidden">
          <div className="text-small-fluid text-on-surface-variant font-medium flex items-center gap-[7px]">
            <span className="material-symbols-outlined text-[15px]" aria-hidden="true">
              directions_car
            </span>
            Cars tracked
          </div>
          <div className="text-kpi-value mt-2 text-on-surface">
            {new Set(laps.map(l => l.carId)).size}
          </div>
        </div>

        {/* Best percentile — strongest rank across the driver's cars */}
        {showIracing && (
          <div className="bg-surface border border-line-2 card-r card-shadow kpi-p relative overflow-hidden">
            <div className="text-small-fluid text-on-surface-variant font-medium flex items-center gap-[7px]">
              <span className="material-symbols-outlined text-[15px]" aria-hidden="true">
                social_leaderboard
              </span>
              Best percentile
            </div>
            <div className="text-kpi-value mt-2 text-on-surface">
              {analyticsLoading
                ? '—'
                : bestTopSharePercent != null
                  ? topShareLabel(bestTopSharePercent)
                  : '—'}
            </div>
          </div>
        )}

        {/* iRating — headline (highest-iRating category) */}
        {showIracing && (
          <div className="bg-surface border border-line-2 card-r card-shadow kpi-p relative overflow-hidden">
            <div className="text-small-fluid text-on-surface-variant font-medium flex items-center gap-[7px]">
              <span className="material-symbols-outlined text-[15px]" aria-hidden="true">
                trending_up
              </span>
              iRating
            </div>
            <div className="text-kpi-value mt-2 text-on-surface">
              {profileLoading ? '—' : (topLicense?.iRating ?? '—')}
            </div>
          </div>
        )}

        {/* Safety Rating — same category */}
        {showIracing && (
          <div className="bg-surface border border-line-2 card-r card-shadow kpi-p relative overflow-hidden">
            <div className="text-small-fluid text-on-surface-variant font-medium flex items-center gap-[7px]">
              <span className="material-symbols-outlined text-[15px]" aria-hidden="true">
                shield
              </span>
              Safety Rating
            </div>
            <div className="text-kpi-value mt-2 text-on-surface">
              {profileLoading ? '—' : topLicense ? topLicense.safetyRating.toFixed(2) : '—'}
            </div>
          </div>
        )}

        {/* Average finish — same category career */}
        {showIracing && (
          <div className="bg-surface border border-line-2 card-r card-shadow kpi-p relative overflow-hidden">
            <div className="text-small-fluid text-on-surface-variant font-medium flex items-center gap-[7px]">
              <span className="material-symbols-outlined text-[15px]" aria-hidden="true">
                sports_score
              </span>
              Avg finish
            </div>
            <div className="text-kpi-value mt-2 text-on-surface">
              {profileLoading ? '—' : topCareer ? topCareer.avgFinishPosition.toFixed(1) : '—'}
            </div>
          </div>
        )}
      </div>

      {/* Main content — 2 col on lg+ when the catalog shows, single col otherwise */}
      <div
        className={`grid grid-cols-1 ${showCatalog ? 'lg:grid-cols-[1.55fr_1fr]' : ''} gap-fluid`}
      >
        {/* Left column */}
        <div className="flex flex-col gap-fluid">
          {/* This week */}
          {showCatalog && (
            <div className="card-r card-shadow border border-line-2 bg-surface overflow-hidden">
              <div className="scan-texture flex items-center justify-between card-hp border-b border-line-2">
                <h3 className="text-section-head text-on-surface">This week</h3>
                <Link
                  to="/series"
                  className="text-small-fluid text-primary-container font-semibold hover:opacity-80 transition-opacity"
                >
                  Browse all →
                </Link>
              </div>

              {seriesLoading && (
                <LoadingIndicator
                  label="Loading…"
                  className="px-5 py-4 text-body-fluid text-on-surface-variant"
                />
              )}
              {!seriesLoading && series.length === 0 && (
                <p className="px-5 py-4 text-body-fluid text-on-surface-variant">
                  No active series available.
                </p>
              )}
              {!seriesLoading && series.length > 0 && (
                <div className="divide-y divide-white/[0.06]">
                  {series.slice(0, 5).map(s => (
                    <div key={s.id} className="flex items-center justify-between px-5 py-[13px]">
                      <div>
                        <div className="text-body-fluid font-medium text-on-surface">{s.name}</div>
                        <div className="text-small-fluid text-on-surface-variant mt-0.5">
                          {s.currentRaceWeekIndex != null
                            ? `Season ${s.seasonId} · ${raceWeekLabel(s.currentRaceWeekIndex)}`
                            : 'Season upcoming'}
                        </div>
                      </div>
                      {s.currentRaceWeekIndex != null && (
                        <Link
                          to={seriesWeekPath(s.id, s.currentRaceWeekIndex, showIracing)}
                          className="inline-flex items-center gap-2 btn-fluid-sm border border-line-2 bg-surface-container text-on-surface font-semibold transition-all hover:bg-surface-container-high whitespace-nowrap"
                        >
                          {showIracing ? 'View Week' : 'View Schedule'}
                        </Link>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}

          {/* Uploaded bests */}
          <div className="card-r card-shadow border border-line-2 bg-surface overflow-hidden">
            <div className="scan-texture flex items-center justify-between card-hp border-b border-line-2">
              <h3 className="text-section-head text-on-surface">Uploaded bests</h3>
              <Link
                to="/my-laps"
                className="text-small-fluid text-primary-container font-semibold hover:opacity-80 transition-opacity"
              >
                View all →
              </Link>
            </div>

            {lapsLoading && (
              <LoadingIndicator
                label="Loading…"
                className="px-5 py-4 text-body-fluid text-on-surface-variant"
              />
            )}

            {!lapsLoading && recentLaps.length === 0 && (
              <div className="flex flex-col items-center gap-3 py-10 text-center px-5">
                <span
                  className="material-symbols-outlined text-3xl text-on-surface-variant"
                  aria-hidden="true"
                >
                  timer_off
                </span>
                <p className="text-body-fluid text-on-surface-variant">
                  No laps yet.{' '}
                  <Link
                    to="/telemetry"
                    className="text-primary-container underline hover:opacity-80"
                  >
                    Upload a telemetry file
                  </Link>{' '}
                  to get started.
                </p>
              </div>
            )}

            {!lapsLoading && recentLaps.length > 0 && (
              <div className="overflow-x-auto">
                <table className="w-full text-left">
                  <thead>
                    <tr>
                      <th className="text-th text-on-surface-variant th-p border-b border-line-2 whitespace-nowrap text-left">
                        Car
                      </th>
                      <th className="text-th text-on-surface-variant th-p border-b border-line-2 whitespace-nowrap text-left">
                        Track
                      </th>
                      <th className="text-th text-on-surface-variant th-p border-b border-line-2 whitespace-nowrap text-right">
                        Best Lap
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {recentLaps.map((lap, i) => (
                      <tr key={i}>
                        <td className="td-p border-b border-line-2 last:border-b-0 text-body-fluid text-on-surface font-medium">
                          {lap.carName}
                        </td>
                        <td className="td-p border-b border-line-2 last:border-b-0 text-body-fluid text-on-surface-variant">
                          {trackLabel(lap)}
                        </td>
                        <td className="td-p border-b border-line-2 last:border-b-0 text-body-fluid text-primary-container font-mono text-right">
                          {formatLapTime(lap.bestLapSeconds)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>

                {bestLap && (
                  <div className="px-4 py-3 border-t border-line-2 flex items-center justify-between">
                    <div>
                      <p className="text-th text-on-surface-variant">Overall Best</p>
                      <p className="text-small-fluid text-on-surface-variant mt-0.5">
                        {bestLap.carName} &middot; {trackLabel(bestLap)}
                      </p>
                    </div>
                    <span className="font-mono text-[22px] font-bold text-primary-container">
                      {formatLapTime(bestLap.bestLapSeconds)}
                    </span>
                  </div>
                )}
              </div>
            )}
          </div>
        </div>

        {/* Right column: Active series list */}
        {showCatalog && (
          <div>
            <div className="card-r card-shadow border border-line-2 bg-surface overflow-hidden h-full">
              <div className="scan-texture flex items-center justify-between card-hp border-b border-line-2">
                <h3 className="text-section-head text-on-surface">Active series</h3>
                <Link
                  to="/series"
                  className="text-small-fluid text-on-surface-variant hover:text-on-surface transition-colors"
                >
                  All
                </Link>
              </div>

              {seriesLoading && (
                <LoadingIndicator
                  label="Loading…"
                  className="px-5 py-4 text-body-fluid text-on-surface-variant"
                />
              )}

              {!seriesLoading && (
                <div className="flex flex-col divide-y divide-white/[0.06]">
                  {series.length === 0 && (
                    <p className="px-5 py-4 text-body-fluid text-on-surface-variant">
                      No active series.
                    </p>
                  )}
                  {series.map(s => {
                    // 0 means "not started" here, which is why this converts rather than
                    // defaulting: an upcoming season and the opening week were both 0 before.
                    const weekNum =
                      s.currentRaceWeekIndex != null ? raceWeekNumber(s.currentRaceWeekIndex) : 0;
                    const progressPct = Math.min(100, (weekNum / 12) * 100);
                    return (
                      <Link
                        key={s.id}
                        to={
                          s.currentRaceWeekIndex != null
                            ? seriesWeekPath(s.id, s.currentRaceWeekIndex, showIracing)
                            : '/series'
                        }
                        className="block px-5 py-4 hover:bg-surface-container transition-colors"
                      >
                        <div className="flex items-center justify-between mb-2">
                          <span className="text-small-fluid font-mono text-primary-container font-semibold">
                            {s.currentRaceWeekIndex != null
                              ? raceWeekLabel(s.currentRaceWeekIndex)
                              : 'Upcoming'}
                          </span>
                          <span
                            className="material-symbols-outlined text-[16px] text-on-surface-variant"
                            aria-hidden="true"
                          >
                            chevron_right
                          </span>
                        </div>
                        <p className="text-body-fluid font-medium text-on-surface truncate mb-3">
                          {s.name}
                        </p>
                        <div className="w-full bg-surface-container-highest h-[3px] rounded-full overflow-hidden">
                          <div
                            className="bg-primary-container h-full transition-all"
                            style={{ width: `${progressPct}%` }}
                          />
                        </div>
                        <div className="flex justify-between text-small-fluid text-on-surface-variant mt-1.5">
                          <span>Week {weekNum} / 12</span>
                          <span>S{s.seasonId}</span>
                        </div>
                      </Link>
                    );
                  })}
                </div>
              )}
            </div>
          </div>
        )}
      </div>
    </main>
  );
}
