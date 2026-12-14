import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import LoadingIndicator from './LoadingIndicator';

/**
 * Pulsing text drops below WCAG AA contrast for part of every cycle (#671): Tailwind's
 * `animate-pulse` takes opacity to 0.5, and `--text-dim` then reads at about 2.1–2.6:1. A
 * data-loading message renders through `LoadingIndicator`, which pulses only a decorative dot,
 * and other in-progress text stays plain. These are the only places allowed to use
 * `animate-pulse`, each holding no text.
 */
const ALLOWED_PULSES = [
  // LoadingIndicator's aria-hidden dot.
  { file: 'src/components/LoadingIndicator.tsx', fragment: 'bg-primary-container animate-pulse' },
  // The telemetry drop zone's upload-icon circle while files upload; hovering adds only a
  // still glow.
  { file: 'src/features/telemetry/TelemetryPage.tsx', fragment: "'animate-pulse shadow-[" },
  // The telemetry page's aria-hidden cloud_sync icon.
  {
    file: 'src/features/telemetry/TelemetryPage.tsx',
    fragment: 'material-symbols-outlined text-secondary-fixed-dim text-xl animate-pulse',
  },
];

function sourceFiles(dir: string): string[] {
  return readdirSync(dir, { withFileTypes: true }).flatMap(entry => {
    const path = join(dir, entry.name);
    if (entry.isDirectory()) return sourceFiles(path);
    return /\.tsx?$/.test(entry.name) && !/\.test\.tsx?$/.test(entry.name) ? [path] : [];
  });
}

describe('animate-pulse in web/src', () => {
  it('appears only on decorative elements, never on text', () => {
    const uses = sourceFiles('src').flatMap(file =>
      readFileSync(file, 'utf8')
        .split('\n')
        .map((text, index) => ({ file: file.replaceAll('\\', '/'), number: index + 1, text }))
        .filter(({ text }) => text.includes('animate-pulse'))
    );
    const allows = (use: (typeof uses)[number], allowed: (typeof ALLOWED_PULSES)[number]) =>
      use.file === allowed.file && use.text.includes(allowed.fragment);

    const unexpected = uses
      .filter(use => !ALLOWED_PULSES.some(allowed => allows(use, allowed)))
      .map(use => `${use.file}:${use.number}: ${use.text.trim()}`);
    expect(unexpected).toEqual([]);

    // Every allowlisted fragment still exists, so a stale entry cannot quietly widen the list.
    const stale = ALLOWED_PULSES.filter(allowed => !uses.some(use => allows(use, allowed)));
    expect(stale).toEqual([]);
  });
});

describe('LoadingIndicator', () => {
  it('announces its label as a polite status', () => {
    render(<LoadingIndicator label="Loading analytics…" />);

    const status = screen.getByRole('status');
    expect(status).toHaveTextContent('Loading analytics…');
  });

  it('keeps the label static and pulses only a decorative dot', () => {
    render(<LoadingIndicator label="Loading…" />);

    const status = screen.getByRole('status');
    // The label must never fade: a pulse takes its opacity below WCAG AA contrast (#671).
    expect(status).not.toHaveClass('animate-pulse');
    expect(screen.getByText('Loading…')).not.toHaveClass('animate-pulse');

    const dot = status.querySelector('[aria-hidden="true"]');
    expect(dot).not.toBeNull();
    expect(dot).toHaveClass('animate-pulse');
    expect(dot).toHaveClass('motion-reduce:animate-none');
    expect(dot).toHaveClass('bg-primary-container');
    expect(dot).toHaveTextContent('');
  });

  it('uses the dim body style by default', () => {
    render(<LoadingIndicator label="Loading…" />);

    expect(screen.getByRole('status')).toHaveClass('text-body-fluid', 'text-on-surface-variant');
  });

  it('lets the caller replace the label style', () => {
    render(
      <LoadingIndicator
        label="Loading sessions…"
        className="px-6 py-8 font-body-sm text-body-sm text-on-surface-variant"
      />
    );

    const status = screen.getByRole('status');
    expect(status).toHaveClass('px-6', 'py-8', 'font-body-sm', 'text-body-sm');
    expect(status).not.toHaveClass('text-body-fluid');
  });
});
