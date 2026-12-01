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

// The Field Positions around the User's in an imagined Field of 4,820 Drivers. P192 of 4,820 is a
// Top Share of 4% (rounded up), which the footer states. No row names another Driver (#598).
const USER_POSITION = 192;
const TIMING_ROWS = [
  { p: 190, car: 'Porsche 911 GT3 R', t: 106.448, make: 'Porsche' },
  { p: 191, car: 'BMW M4 GT3', t: 106.481, make: 'BMW' },
  { p: USER_POSITION, car: 'Ferrari 296 GT3', t: 106.512, make: 'Ferrari' },
  { p: 193, car: 'Mercedes-AMG GT3', t: 106.539, make: 'Mercedes' },
  { p: 194, car: 'Audi R8 LMS EVO II', t: 106.573, make: 'Audi' },
];
const USER_BEST = TIMING_ROWS.find(r => r.p === USER_POSITION)!.t;

function gapToUser(t: number): string {
  const gap = t - USER_BEST;
  if (gap === 0) return '—';
  return `${gap > 0 ? '+' : '−'}${Math.abs(gap).toFixed(3)}`;
}

// The hero visual is an illustration, and its caption says so: no live iRacing data is collected.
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
        <span className="font-mono text-[11px] tracking-[.16em] uppercase text-primary-container font-semibold">
          ILLUSTRATION · IMSA GT3 · WATKINS GLEN
        </span>
        <span className="font-mono text-[11px] text-on-surface-variant/50">
          WK 9 · 4,820 drivers
        </span>
      </figcaption>

      <ol>
        {TIMING_ROWS.map(r => {
          const isUser = r.p === USER_POSITION;
          return (
            <li
              key={r.p}
              className={`flex items-center justify-between px-[18px] py-3 border-b border-line-2 ${
                isUser ? 'bg-primary-container/[0.16]' : ''
              }`}
            >
              <div className="flex items-center gap-[13px] min-w-0">
                <span
                  className={`font-mono text-[13px] font-bold w-[38px] shrink-0 ${
                    isUser ? 'text-primary-container' : 'text-on-surface-variant/50'
                  }`}
                >
                  P{r.p}
                </span>
                <span
                  className="w-[9px] h-[9px] rounded-[3px] shrink-0"
                  style={{ background: MAKE_COLOR[r.make] }}
                />
                <div className="min-w-0">
                  {isUser && (
                    <div className="font-semibold text-[13.5px] text-on-surface uppercase tracking-[.06em]">
                      You
                    </div>
                  )}
                  <div
                    className={
                      isUser
                        ? 'text-[11.5px] text-on-surface-variant/60 truncate'
                        : 'font-semibold text-[13.5px] text-on-surface truncate'
                    }
                  >
                    {r.car}
                  </div>
                </div>
              </div>
              <div className="flex items-center gap-4 shrink-0">
                <span className="font-mono text-[13.5px] font-semibold">{formatLapTime(r.t)}</span>
                <span className="font-mono text-[12px] text-on-surface-variant/50 w-[52px] text-right">
                  {gapToUser(r.t)}
                </span>
              </div>
            </li>
          );
        })}
      </ol>

      <div className="flex items-center justify-between px-[18px] py-[14px]">
        <span className="text-[12.5px] text-on-surface-variant">Your Top Share this week</span>
        <span className="font-mono text-[10px] font-bold tracking-[.18em] px-3 py-1 rounded-[7px] bg-primary-container text-on-primary-fixed">
          TOP 4%
        </span>
      </div>
    </figure>
  );
}

// Each card pitches what live iRacing data will bring, and its tag says so: today these exist
// only on the opt-in synthetic preview, and telemetry upload is unavailable (#598).
const FEATURES = [
  {
    icon: 'speed',
    title: 'Performance Percentiles',
    description:
      'Your Personal Best ranked against every Driver’s Personal Best in the Field for that Car and Race Week, shown as a Top Share.',
  },
  {
    icon: 'recommend',
    title: 'Edge Recommendations',
    description: 'The Cars ordered by your fastest Projected Lap, so you know where your edge is.',
  },
  {
    icon: 'monitoring',
    title: 'Telemetry, Decoded',
    description:
      'Drag in your .ibt files for best vs. median deltas, lap volume, and trend — all in one place.',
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
            ApexRacers will turn iRacing&apos;s official race results into your Percentile Rank in
            every Field — so you know which car and which series give you your best shot at the win.
            Live iRacing data isn&apos;t connected yet: today you can browse the series catalog, or
            sign in and opt into the synthetic preview.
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
        </div>

        <TimingStrip />
      </section>

      {/* ── Features ──────────────────────────────────────────── */}
      <section className="max-w-[1240px] mx-auto w-full px-[clamp(20px,5vw,64px)] pb-10">
        <div className="grid gap-4 grid-cols-1 md:grid-cols-3">
          {FEATURES.map(f => (
            <article
              key={f.title}
              aria-labelledby={`feature-${f.icon}`}
              className="card-r card-shadow border border-line-2 bg-surface card-p flex flex-col gap-fluid"
            >
              <div className="flex items-center justify-between gap-3">
                <div className="w-11 h-11 rounded-[12px] grid place-items-center bg-primary-container/[0.16] text-primary-container border border-primary-container/40">
                  <span aria-hidden="true" className="material-symbols-outlined text-[22px]">
                    {f.icon}
                  </span>
                </div>
                {/* Sentence case on purpose: an `uppercase` class would show "LIVE" (#598). */}
                <span className="font-mono text-[11px] font-semibold px-[10px] py-1 rounded-full border border-line-2 text-on-surface-variant">
                  With live data
                </span>
              </div>
              <h3 id={`feature-${f.icon}`} className="m-0 text-[18px] font-bold tracking-[-0.01em]">
                {f.title}
              </h3>
              <p className="m-0 text-[13.5px] text-on-surface-variant leading-[1.55]">
                {f.description}
              </p>
            </article>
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
            Free. Create an account to get started.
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
