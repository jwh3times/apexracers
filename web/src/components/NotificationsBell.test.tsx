import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import NotificationsBell from './NotificationsBell';
import { api, type RaceGuideEntry } from '../services/api';
import { usePaceSource } from '../context/PaceSourceContext';
import { PaceSourceProvider } from '../context/PaceSourceProvider';
import { FeatureFlagContext } from '../context/FeatureFlagContext';

let mockAlertsEnabled = true;
vi.mock('../context/AuthContext', () => ({
  useAuth: () => ({ alertsEnabled: mockAlertsEnabled, user: { userId: 'user-1' } }),
}));

// The real useIracingSurface runs under a provider holding these flags.
let mockLiveFlag = false;
let mockDemoFlag = true;
const flagsValue = () => ({
  isEnabled: (key: string) =>
    (key === 'iracing-live' && mockLiveFlag) || (key === 'iracing-demo' && mockDemoFlag),
  ready: true,
});

vi.mock('../services/api', async importOriginal => {
  const { mockApiModule } = await import('../test/apiMock');
  return mockApiModule(importOriginal);
});

const mockGetRaceGuide = vi.mocked(api.getRaceGuide);
const mockGetMyAnalytics = vi.mocked(api.getMyAnalytics);

function soonRace(): RaceGuideEntry {
  return {
    seriesId: 1,
    seriesName: 'GT3 Challenge',
    startTime: new Date(Date.now() + 10 * 60000).toISOString(), // 10 min out
    endTime: new Date(Date.now() + 45 * 60000).toISOString(),
    entryCount: 20,
    raceWeekIndex: 3,
  };
}

function renderBell() {
  return render(
    <FeatureFlagContext.Provider value={flagsValue()}>
      <PaceSourceProvider>
        <MemoryRouter>
          <EvidenceControl />
          <NotificationsBell />
        </MemoryRouter>
      </PaceSourceProvider>
    </FeatureFlagContext.Provider>
  );
}

function EvidenceControl() {
  const { setValue } = usePaceSource();
  return (
    <button onClick={() => setValue({ mode: 'blend', sessions: [] })}>Use Uploaded Laps</button>
  );
}

describe('NotificationsBell', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    mockAlertsEnabled = true;
    mockLiveFlag = false;
    mockDemoFlag = true;
    mockGetRaceGuide.mockResolvedValue([]);
    mockGetMyAnalytics.mockResolvedValue([]);
  });

  it('shows a count badge and lists alerts when alerts are enabled', async () => {
    mockGetRaceGuide.mockResolvedValue([soonRace()]);
    renderBell();
    await waitFor(() => expect(screen.getByText('1')).toBeInTheDocument()); // badge count
    fireEvent.click(screen.getByRole('button', { name: /notifications/i }));
    expect(screen.getByText(/GT3 Challenge starts in/i)).toBeInTheDocument();
  });

  // WCAG 2.5.3 (axe label-content-name-mismatch): the visible badge count is part of the name.
  it('names the bell with its alert count while the badge shows one', async () => {
    mockGetRaceGuide.mockResolvedValue([
      soonRace(),
      { ...soonRace(), seriesId: 2, seriesName: 'Formula Sprint' },
    ]);
    renderBell();

    await waitFor(() => expect(screen.getByText('2')).toBeInTheDocument());
    expect(screen.getByRole('button', { name: 'Notifications, 2 alerts' })).toBeInTheDocument();
  });

  it('names the bell for a single alert, and plainly with none', async () => {
    mockGetRaceGuide.mockResolvedValue([soonRace()]);
    const { unmount } = renderBell();
    await waitFor(() => expect(screen.getByText('1')).toBeInTheDocument());
    expect(screen.getByRole('button', { name: 'Notifications, 1 alert' })).toBeInTheDocument();
    unmount();

    mockGetRaceGuide.mockResolvedValue([]);
    renderBell();
    await waitFor(() => expect(mockGetRaceGuide).toHaveBeenCalledTimes(2));
    expect(screen.getByRole('button', { name: 'Notifications' })).toBeInTheDocument();
  });

  it('refreshes percentile alerts with the app-wide Personal Best evidence choice', async () => {
    renderBell();
    await waitFor(() => expect(mockGetMyAnalytics).toHaveBeenCalled());

    fireEvent.click(screen.getByRole('button', { name: /use uploaded laps/i }));

    await waitFor(() =>
      expect(mockGetMyAnalytics).toHaveBeenCalledWith(undefined, {
        includeUploadedLaps: true,
        uploadedLapTypes: undefined,
      })
    );
  });

  it('shows an empty state in the dropdown when there are no alerts', async () => {
    renderBell();
    await waitFor(() => expect(mockGetRaceGuide).toHaveBeenCalled());
    expect(screen.queryByText('1')).not.toBeInTheDocument(); // no badge
    fireEvent.click(screen.getByRole('button', { name: /notifications/i }));
    expect(screen.getByText(/no new notifications/i)).toBeInTheDocument();
  });

  it('is dormant and links to Settings when alerts are disabled', async () => {
    mockAlertsEnabled = false;
    renderBell();
    fireEvent.click(screen.getByRole('button', { name: /notifications/i }));
    expect(screen.getByText(/notifications are off/i)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /enable in settings/i })).toHaveAttribute(
      'href',
      '/settings'
    );
    expect(mockGetRaceGuide).not.toHaveBeenCalled();
  });

  it('toggles the dropdown open and closed', async () => {
    renderBell();
    await waitFor(() => expect(mockGetRaceGuide).toHaveBeenCalled());
    const bell = screen.getByRole('button', { name: /notifications/i });
    fireEvent.click(bell);
    expect(screen.getByText('Notifications')).toBeInTheDocument();
    fireEvent.click(bell);
    expect(screen.queryByText('Notifications')).not.toBeInTheDocument();
  });

  it('skips iRacing fetches and shows no badge when both iRacing flags are off', async () => {
    mockLiveFlag = false;
    mockDemoFlag = false;
    renderBell();
    // Yield so any erroneously-triggered effect would have time to run
    await new Promise(r => setTimeout(r, 0));
    expect(mockGetRaceGuide).not.toHaveBeenCalled();
    expect(mockGetMyAnalytics).not.toHaveBeenCalled();
    expect(screen.queryByText('1')).not.toBeInTheDocument(); // no badge
  });

  // #590: race guide and analytics are legacy Driver surfaces that live data alone refuses.
  it('skips iRacing fetches under live data alone', async () => {
    mockLiveFlag = true;
    mockDemoFlag = false;
    renderBell();
    await new Promise(r => setTimeout(r, 0));
    expect(mockGetRaceGuide).not.toHaveBeenCalled();
    expect(mockGetMyAnalytics).not.toHaveBeenCalled();
  });

  it('fetches and shows a badge when iracing-demo is on and iracing-live is off', async () => {
    mockLiveFlag = false;
    mockDemoFlag = true;
    mockGetRaceGuide.mockResolvedValue([soonRace()]);
    renderBell();
    await waitFor(() => expect(mockGetRaceGuide).toHaveBeenCalled());
    expect(mockGetMyAnalytics).toHaveBeenCalled();
    // Badge should appear (1 race-starting-soon alert)
    await waitFor(() => expect(screen.getByText('1')).toBeInTheDocument());
  });
});
