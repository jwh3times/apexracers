import { describe, it, expect } from 'vitest';
import { seriesWeekPath } from './seriesLink';

describe('seriesWeekPath', () => {
  it('opens Race Week detail on the Demo surface', () => {
    expect(seriesWeekPath(42, 3, true)).toBe('/series/42/weeks/3');
  });

  it('keeps Race Week Index 0 as a real week', () => {
    expect(seriesWeekPath(42, 0, true)).toBe('/series/42/weeks/0');
  });

  // #590: Race Week detail is a legacy Driver surface; live data alone links to the schedule.
  it('opens the schedule when the legacy Driver surface is unavailable', () => {
    expect(seriesWeekPath(42, 3, false)).toBe('/series/42/schedule');
  });
});
