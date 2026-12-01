import { useId } from 'react';
import { Link } from 'react-router';
import { formatLapTime } from '../utils/lapTime';

const MAKE_COLOR: Record<string, string> = {
  Ferrari: '#ff3b30',
  Porsche: '#cBA24a',
  BMW: '#3b82f6',
  Mercedes: '#13c2c2',
  Audi: '#e0457b',
};

const TIMING_ROWS = [
  { p: 1, drv: 'you', car: 'Ferrari 296 GT3', t: 111.418, gap: 0, make: 'Ferrari' },
  { p: 2, drv: 'M. Tervonen', car: 'Porsche 911 GT3 R', t: 111.602, gap: 0.184, make: 'Porsche' },
  { p: 3, drv: 'Y. Tanaka', car: 'BMW M4 GT3', t: 111.744, gap: 0.326, make: 'BMW' },
  { p: 4, drv: 'D. Reyes', car: 'Mercedes-AMG GT3', t: 111.91, gap: 0.492, make: 'Mercedes' },
  { p: 5, drv: 'S. Halberg', car: 'Audi R8 LMS EVO II', t: 112.087, gap: 0.669, make: 'Audi' },
];

// An illustration of what a weekly timing board could show. Every driver, lap time and standing
// in it is invented sample data, and the caption says so: no live iRacing data is collected (#598).
function TimingStrip() {
  const captionId = useId();
  return (
    <figure
      aria-labelledby={captionId}
      className="card-r scan-texture border border-line-2 bg-surface overflow-hidden w-full max-w-[clamp(320px,38vw,580px)] shrink-0"
    >
      <figcaption
        id={captionId}
        className="flex items-center justify-between px-[18px] py-[15px] border-b border-line-2"
      >
        <div className="flex items-center gap-[9px]">
          <span className="w-2 h-2 rounded-full bg-primary-container" />
          <span className="font-mono text-[11px] tracking-[.16em] uppercase text-primary-container font-semibold">
            ILLUSTRATION · IMSA GT3 · WATKINS GLEN
          </span>
        </div>
        <span className="font-mono text-[11px] text-on-surface-variant/50">Sample data</span>
      </figcaption>

      {TIMING_ROWS.map(r => (
        <div
          key={r.p}
          className={`flex items-center justify-between px-[18px] py-3 border-b border-line-2 last:border-b-0 ${
            r.drv === 'you' ? 'bg-primary-container/[0.16]' : ''
          }`}
        >
          <div className="flex items-center gap-[13px] min-w-0">
            <span
              className={`font-mono text-[13px] font-bold w-[18px] shrink-0 ${
                r.p === 1 ? 'text-primary-container' : 'text-on-surface-variant/50'
              }`}
            >
              P{r.p}
            </span>
            <span
              className="w-[9px] h-[9px] rounded-[3px] shrink-0"
              style={{ background: MAKE_COLOR[r.make] }}
            />
            <div className="min-w-0">
              <div
                className={`font-semibold text-[13.5px] text-on-surface ${
                  r.drv === 'you' ? 'uppercase tracking-[.06em]' : ''
                }`}
              >
                {r.drv}
              </div>
              <div className="text-[11.5px] text-on-surface-variant/60 truncate">{r.car}</div>
            </div>
          </div>
          <div className="flex items-center gap-4 shrink-0">
            <span className="font-mono text-[13.5px] font-semibold">{formatLapTime(r.t)}</span>
            <span className="font-mono text-[12px] text-on-surface-variant/50 w-[52px] text-right">
              {r.gap === 0 ? '—' : `+${r.gap.toFixed(3)}`}
            </span>
          </div>
        </div>
      ))}

      <div className="flex items-center justify-between px-[18px] py-[14px]">
        <span className="text-[12.5px] text-on-surface-variant">Example standing</span>
        <span className="font-mono text-[10px] font-bold tracking-[.18em] px-3 py-1 rounded-[7px] bg-primary-container text-on-primary-fixed">
          TOP 4%
        </span>
      </div>
    </figure>
  );
}

// Each feature states where it stands today, so the page never promises more than the app does:
// the two analytics run only on the synthetic-data preview, and telemetry uploads are switched off.
const FEATURES = [
  {
    icon: 'speed',
    title: 'Performance Percentiles',
    status: 'Preview · synthetic data',
    description:
      'See where a lap time ranks against the field for a car in a series week, surfaced as TOP X% badges.',
  },
  {
    icon: 'recommend',
    title: 'Edge Recommendations',
    status: 'Preview · synthetic data',
    description:
      'Cars ranked by the lap time a driver is projected to set in each, so you can see where the edge is.',
  },
  {
    icon: 'monitoring',
    title: 'Telemetry, Decoded',
    status: 'Planned',
    description:
      'Upload your .ibt files for best vs. median deltas, lap volume, and trend — all in one place. Uploads are switched off for now.',
  },
];

export default function HomePage() {
  return (
    <div className="min-h-screen flex flex-col bg-background text-on-surface">
      {/* ── Header ────────────────────────────────────────────── */}
      <header
        className="h-[70px] flex items-center px-[clamp(20px,5vw,64px)] border-b border-line-2 sticky top-0 z-20 backdrop-blur-[12px]"
        style={{ background: 'color-mix(in oklab, var(--color-background) 84%, transparent)' }}
      >
        <div className="flex items-center gap-[11px]">
          <div
            className="w-7 h-7 shrink-0 rounded-[7px] bg-primary-container grid place-items-center text-on-primary-fixed font-extrabold text-[17px]"
            style={{ boxShadow: '0 0 22px -4px var(--color-primary-container)' }}
          >
            A
          </div>
          <span className="font-bold tracking-[-0.02em] text-[16px] whitespace-nowrap">
            APEX<b className="text-primary-container font-bold">//</b>RACERS
          </span>
        </div>

        <nav className="ml-11 hidden md:flex gap-1">
          <Link
            to="/series"
            className="inline-flex items-center h-[34px] px-4 rounded-[10px] font-medium text-[14px] text-on-surface-variant hover:text-on-surface hover:bg-surface-container transition-colors"
          >
            Series
          </Link>
        </nav>

        <div className="ml-auto flex items-center gap-[10px]">
          <Link
            to="/login"
            className="btn-fluid inline-flex items-center border border-line-2 font-semibold text-on-surface-variant hover:bg-surface-container hover:text-on-surface transition-colors"
          >
            Sign in
          </Link>
          <Link
            to="/login"
            className="btn-fluid inline-flex items-center gap-2 font-semibold text-on-primary-fixed bg-primary-container hover:brightness-105 transition-all"
            style={{ boxShadow: '0 0 26px -8px var(--color-primary-container)' }}
          >
            Start free
            <span className="material-symbols-outlined text-[16px]">chevron_right</span>
          </Link>
        </div>
      </header>

      {/* ── Hero ──────────────────────────────────────────────── */}
      <section className="max-w-[1240px] mx-auto w-full px-[clamp(20px,5vw,64px)] py-[clamp(40px,7vw,88px)] pb-[60px] flex flex-col lg:flex-row gap-14 lg:items-center">
        <div className="flex-1 min-w-0">
          <div className="inline-flex items-center gap-[9px] px-3 py-[6px] rounded-full border border-primary-container/40 bg-primary-container/[0.16] font-mono text-[11px] tracking-[.16em] uppercase text-primary-container font-semibold">
            <span className="material-symbols-outlined fill text-[13px]">bolt</span>
            COMPANION APP FOR iRACING
          </div>

          <h1
            className="font-bold leading-[.98] tracking-[-0.03em] mt-[22px] mb-0"
            style={{ fontSize: 'clamp(38px, 5.6vw, 68px)' }}
          >
            Find the
            <br />
            tenths that
            <br />
            <span className="text-primary-container">win races.</span>
          </h1>

          <p className="text-[17px] text-on-surface-variant mt-[22px] max-w-[44ch] leading-[1.55]">
            ApexRacers is being built to turn iRacing results into percentile intelligence — so you
            know which car and which series give you the best shot at the win. Live iRacing data
            isn&apos;t connected yet: anything you see about races and drivers today is labelled
            synthetic demo data.
          </p>

          <div className="flex gap-3 mt-[30px] flex-wrap">
            <Link
              to="/login"
              className="inline-flex items-center gap-2 h-[clamp(38px,3.2vw,56px)] px-[clamp(16px,1.8vw,28px)] text-[clamp(14px,1vw,17px)] rounded-[clamp(8px,0.8vw,12px)] font-semibold text-on-primary-fixed bg-primary-container hover:brightness-105 transition-all"
              style={{ boxShadow: '0 0 26px -8px var(--color-primary-container)' }}
            >
              Start free
              <span className="material-symbols-outlined text-[17px]">chevron_right</span>
            </Link>
            <Link
              to="/series"
              className="inline-flex items-center gap-2 h-[clamp(38px,3.2vw,56px)] px-[clamp(16px,1.8vw,28px)] text-[clamp(14px,1vw,17px)] rounded-[clamp(8px,0.8vw,12px)] font-semibold border border-line-2 bg-surface-container text-on-surface hover:bg-surface-container-high transition-all"
            >
              Browse series
            </Link>
          </div>

          <div className="flex flex-wrap gap-x-7 gap-y-4 mt-[38px]">
            {[
              ['Free', 'for Standard drivers'],
              ['Synthetic', 'preview data'],
              ['Planned', 'live iRacing data'],
            ].map(([v, l]) => (
              <div key={l}>
                <div className="font-mono text-[23px] font-bold">{v}</div>
                <div className="text-[12px] text-on-surface-variant mt-[3px]">{l}</div>
              </div>
            ))}
          </div>
        </div>

        <TimingStrip />
      </section>

      {/* ── Features ──────────────────────────────────────────── */}
      <section className="max-w-[1240px] mx-auto w-full px-[clamp(20px,5vw,64px)] pb-10">
        <div className="grid gap-4 grid-cols-1 md:grid-cols-3">
          {FEATURES.map(f => (
            <div
              key={f.title}
              className="card-r card-shadow border border-line-2 bg-surface card-p flex flex-col gap-fluid"
            >
              <div className="flex items-center justify-between gap-3">
                <div className="w-11 h-11 rounded-[12px] grid place-items-center bg-primary-container/[0.16] text-primary-container border border-primary-container/40">
                  <span className="material-symbols-outlined text-[22px]">{f.icon}</span>
                </div>
                <span className="font-mono text-[10px] tracking-[.14em] uppercase font-semibold px-[10px] py-1 rounded-full border border-line-2 text-on-surface-variant">
                  {f.status}
                </span>
              </div>
              <h3 className="m-0 text-[18px] font-bold tracking-[-0.01em]">{f.title}</h3>
              <p className="m-0 text-[13.5px] text-on-surface-variant leading-[1.55]">
                {f.description}
              </p>
            </div>
          ))}
        </div>
      </section>

      {/* ── CTA band ──────────────────────────────────────────── */}
      <section className="max-w-[1240px] mx-auto w-full px-[clamp(20px,5vw,64px)] mt-5 pb-[70px]">
        <div
          className="card-r border border-line-2 text-center px-[clamp(24px,4vw,64px)] py-[clamp(36px,4.5vw,72px)]"
          style={{
            backgroundImage: [
              'var(--scan-texture)',
              'linear-gradient(180deg, var(--color-surface) 0%, var(--color-surface-container-low) 100%)',
            ].join(', '),
          }}
        >
          <h2
            className="font-bold tracking-[-0.025em] m-0"
            style={{ fontSize: 'clamp(26px, 4vw, 40px)' }}
          >
            Know your edge. Every week.
          </h2>
          <p className="text-[14px] text-on-surface-variant mt-[14px] mb-[26px] max-w-[60ch] mx-auto leading-[1.55]">
            Free for Standard drivers. Create an account to get started.
          </p>
          <Link
            to="/login"
            className="inline-flex items-center gap-2 h-[clamp(38px,3.2vw,56px)] px-[clamp(16px,1.8vw,28px)] text-[clamp(14px,1vw,17px)] rounded-[clamp(8px,0.8vw,12px)] font-semibold text-on-primary-fixed bg-primary-container hover:brightness-105 transition-all"
            style={{ boxShadow: '0 0 26px -8px var(--color-primary-container)' }}
          >
            Create your account
          </Link>
        </div>
      </section>

      {/* ── Footer ────────────────────────────────────────────── */}
      <footer className="mt-auto border-t border-line-2 px-[clamp(20px,5vw,64px)] py-[26px] flex items-center gap-4 text-on-surface-variant text-[12.5px] flex-wrap">
        <span className="font-bold tracking-[-0.02em] text-[14px] whitespace-nowrap text-on-surface-variant">
          APEX<b className="text-primary-container font-bold">//</b>RACERS
        </span>
        <span className="ml-auto">© 2026 ApexRacers · Not affiliated with iRacing.com</span>
        <Link to="/terms" className="hover:text-on-surface-variant transition-colors">
          Terms
        </Link>
        <Link to="/privacy" className="hover:text-on-surface-variant transition-colors">
          Privacy
        </Link>
      </footer>
    </div>
  );
}
