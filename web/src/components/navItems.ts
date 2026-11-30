export type NavItem = {
  readonly to: string;
  readonly label: string;
  readonly icon: string;
  readonly exact?: boolean;
};

export const GUEST_NAV: readonly NavItem[] = [
  { to: '/', label: 'Home', icon: 'home', exact: true },
  { to: '/series', label: 'Browse Series', icon: 'sports_motorsports' },
];

export const AUTH_NAV: readonly NavItem[] = [
  { to: '/dashboard', label: 'Dashboard', icon: 'dashboard', exact: true },
  { to: '/series', label: 'Browse Series', icon: 'sports_motorsports' },
  { to: '/analytics', label: 'Analytics', icon: 'analytics' },
  { to: '/progression', label: 'Progression', icon: 'trending_up' },
  { to: '/recommendations', label: 'Recommendations', icon: 'recommend' },
  { to: '/live', label: 'Race Now', icon: 'live_tv' },
  { to: '/races', label: 'Race History', icon: 'history' },
  { to: '/leaderboards', label: 'Leaderboards', icon: 'leaderboard' },
  { to: '/compare', label: 'Compare', icon: 'group' },
  { to: '/cars', label: 'Cars', icon: 'directions_car' },
  { to: '/tracks', label: 'Tracks', icon: 'route' },
  { to: '/my-laps', label: 'My Laps', icon: 'timer' },
  { to: '/telemetry', label: 'Telemetry', icon: 'sensors' },
  { to: '/settings', label: 'Settings', icon: 'settings' },
  { to: '/profile', label: 'Profile', icon: 'account_circle' },
  { to: '/support', label: 'Support', icon: 'help' },
];

// The catalog, shown under live or demo data.
export const CATALOG_NAV_PATHS: ReadonlySet<string> = new Set(['/series', '/cars', '/tracks']);

// Legacy Driver surfaces, shown only on the Demo surface (#590).
export const DRIVER_DATA_NAV_PATHS: ReadonlySet<string> = new Set([
  '/analytics',
  '/progression',
  '/recommendations',
  '/live',
  '/races',
  '/leaderboards',
  '/compare',
]);

// Hides each gated entry whose surface is unavailable; callers pass useIracingSurface().
export function visibleNav(
  items: readonly NavItem[],
  surface: { catalog: boolean; driverData: boolean }
): readonly NavItem[] {
  return items.filter(
    i =>
      (surface.catalog || !CATALOG_NAV_PATHS.has(i.to)) &&
      (surface.driverData || !DRIVER_DATA_NAV_PATHS.has(i.to))
  );
}
