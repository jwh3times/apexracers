import { render, screen } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router';
import type { ReactElement } from 'react';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { RequireAuth, AdminGuard, RequireFlag } from '../App';
import type { User } from '../context/AuthContext';
import { FeatureFlagContext } from '../context/FeatureFlagContext';

let mockUser: User | null = null;
let mockLoading = false;

vi.mock('../context/AuthContext', () => ({
  useAuth: () => ({ user: mockUser, loading: mockLoading }),
}));

// The real useIracingSurface runs under a provider holding these flags.
let mockFlags: Record<string, boolean> = {};
let mockFlagsReady = true;

const adminUser: User = {
  token: 't',
  userId: 'u1',
  displayName: 'Admin',
  email: 'a@a.com',
  iRacingCustomerId: null,
  role: 'Admin',
};
const standardUser: User = { ...adminUser, role: 'Standard' };

function renderGuard(guard: ReactElement, path: string) {
  const flags = { isEnabled: (key: string) => mockFlags[key] ?? false, ready: mockFlagsReady };
  return render(
    <FeatureFlagContext.Provider value={flags}>
      <MemoryRouter initialEntries={[path]}>
        <Routes>
          <Route element={guard}>
            <Route path="/secret" element={<div>secret content</div>} />
            <Route path="/admin" element={<div>admin content</div>} />
          </Route>
          <Route path="/login" element={<div>login page</div>} />
          <Route path="/dashboard" element={<div>dashboard page</div>} />
        </Routes>
      </MemoryRouter>
    </FeatureFlagContext.Provider>
  );
}

describe('RequireAuth', () => {
  beforeEach(() => {
    mockUser = null;
    mockLoading = false;
  });

  it('renders nothing while the session is still loading', () => {
    mockLoading = true;
    renderGuard(<RequireAuth />, '/secret');
    expect(screen.queryByText('secret content')).not.toBeInTheDocument();
    expect(screen.queryByText('login page')).not.toBeInTheDocument();
  });

  it('redirects to /login when there is no authenticated user', () => {
    mockUser = null;
    renderGuard(<RequireAuth />, '/secret');
    expect(screen.getByText('login page')).toBeInTheDocument();
  });

  it('renders the protected outlet for an authenticated user', () => {
    mockUser = standardUser;
    renderGuard(<RequireAuth />, '/secret');
    expect(screen.getByText('secret content')).toBeInTheDocument();
  });
});

describe('AdminGuard', () => {
  beforeEach(() => {
    mockUser = null;
    mockLoading = false;
  });

  it('renders nothing while the session is still loading', () => {
    mockLoading = true;
    renderGuard(<AdminGuard />, '/admin');
    expect(screen.queryByText('admin content')).not.toBeInTheDocument();
    expect(screen.queryByText('login page')).not.toBeInTheDocument();
  });

  it('redirects unauthenticated users to /login', () => {
    mockUser = null;
    renderGuard(<AdminGuard />, '/admin');
    expect(screen.getByText('login page')).toBeInTheDocument();
  });

  it('redirects authenticated non-admins to /dashboard', () => {
    mockUser = standardUser;
    renderGuard(<AdminGuard />, '/admin');
    expect(screen.getByText('dashboard page')).toBeInTheDocument();
  });

  it('renders the admin outlet for Admin users', () => {
    mockUser = adminUser;
    renderGuard(<AdminGuard />, '/admin');
    expect(screen.getByText('admin content')).toBeInTheDocument();
  });
});

describe('RequireFlag', () => {
  beforeEach(() => {
    mockUser = null;
    mockLoading = false;
    mockFlags = { 'iracing-live': true };
    mockFlagsReady = true;
  });

  it('renders neither the outlet nor ComingSoon while flags are loading', () => {
    mockFlagsReady = false;
    renderGuard(<RequireFlag />, '/secret');
    expect(screen.queryByText('secret content')).not.toBeInTheDocument();
    expect(screen.queryByText(/live iracing analytics arriving soon/i)).not.toBeInTheDocument();
  });

  // #590: under live data alone (Real provenance) only the catalog opens; every legacy Driver
  // surface is Demo-only and renders ComingSoon for a direct link.
  it.each([
    { live: true, demo: false, surface: 'catalog', shown: true },
    { live: true, demo: false, surface: 'driverData', shown: false },
    { live: false, demo: true, surface: 'catalog', shown: true },
    { live: false, demo: true, surface: 'driverData', shown: true },
    { live: true, demo: true, surface: 'driverData', shown: true },
    { live: false, demo: false, surface: 'catalog', shown: false },
    { live: false, demo: false, surface: 'driverData', shown: false },
  ] as const)(
    'live=$live demo=$demo: a $surface route is shown=$shown',
    ({ live, demo, surface, shown }) => {
      mockFlags = { 'iracing-live': live, 'iracing-demo': demo };
      renderGuard(<RequireFlag surface={surface} />, '/secret');
      expect(screen.queryByText('secret content') !== null).toBe(shown);
      expect(screen.queryByText(/live iracing analytics arriving soon/i) !== null).toBe(!shown);
    }
  );

  it('treats an unmarked route as a legacy Driver surface', () => {
    mockFlags = { 'iracing-live': true };
    renderGuard(<RequireFlag />, '/secret');
    expect(screen.queryByText('secret content')).not.toBeInTheDocument();
    expect(screen.getByText(/live iracing analytics arriving soon/i)).toBeInTheDocument();
  });

  it('renders ComingSoon for a guest when both flags are off', () => {
    mockUser = null;
    mockFlags = { 'iracing-live': false, 'iracing-demo': false };
    renderGuard(<RequireFlag />, '/secret');
    expect(screen.queryByText('login page')).not.toBeInTheDocument();
    expect(screen.getByText(/live iracing analytics arriving soon/i)).toBeInTheDocument();
  });
});
