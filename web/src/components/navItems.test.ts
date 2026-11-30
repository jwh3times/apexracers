import { describe, it, expect } from 'vitest';
import { GUEST_NAV, AUTH_NAV, visibleNav } from './navItems';

const demo = { catalog: true, driverData: true };
const real = { catalog: true, driverData: false };
const none = { catalog: false, driverData: false };

describe('visibleNav', () => {
  it('returns all items unchanged on the Demo surface', () => {
    expect(visibleNav(AUTH_NAV, demo)).toEqual(AUTH_NAV);
    expect(visibleNav(GUEST_NAV, demo)).toEqual(GUEST_NAV);
  });

  // #590: live data alone opens only the catalog; the legacy Driver surfaces stay hidden.
  it('keeps only the catalog and the always-on tools in the auth nav under live data', () => {
    expect(visibleNav(AUTH_NAV, real).map(i => i.to)).toEqual([
      '/dashboard',
      '/series',
      '/cars',
      '/tracks',
      '/my-laps',
      '/telemetry',
      '/settings',
      '/profile',
      '/support',
    ]);
  });

  it('keeps Browse Series in the guest nav under live data', () => {
    expect(visibleNav(GUEST_NAV, real).map(i => i.to)).toEqual(['/', '/series']);
  });

  it('drops every gated item from the auth nav when neither flag is on', () => {
    expect(visibleNav(AUTH_NAV, none).map(i => i.to)).toEqual([
      '/dashboard',
      '/my-laps',
      '/telemetry',
      '/settings',
      '/profile',
      '/support',
    ]);
  });

  it('drops /series from the guest nav when neither flag is on, leaving only Home', () => {
    expect(visibleNav(GUEST_NAV, none).map(i => i.to)).toEqual(['/']);
  });
});
