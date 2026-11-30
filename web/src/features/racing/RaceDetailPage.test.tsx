import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import RaceDetailPage from './RaceDetailPage';
import { api, type DriverLaps, type SubsessionDetail } from '../../services/api';
import type { User } from '../../context/AuthContext';

let mockUser: User | null = null;

vi.mock('../../context/AuthContext', () => ({
  useAuth: () => ({ user: mockUser }),
}));

vi.mock('../../services/api', async importOriginal => {
  const { mockApiModule } = await import('../../test/apiMock');
  return mockApiModule(importOriginal);
});

const mockGetSubsession = vi.mocked(api.getSubsession);
const mockGetDriverLaps = vi.mocked(api.getDriverLaps);

const EMPTY_LAPS: DriverLaps = {
  subsessionId: 100,
  customerId: 0,
  meanSeconds: 0,
  stdDevSeconds: 0,
  fastestLapSeconds: 0,
  degSlopeSecondsPerLap: 0,
  laps: [],
};

const DETAIL: SubsessionDetail = {
  subsessionId: 100,
  startTime: '2026-05-29T17:15:00Z',
  seriesName: 'GT3 Cup',
  trackName: 'Thruxton',
  trackConfigName: 'Club',
  strengthOfField: 2509,
  splitIndex: 0,
  splitCount: 3,
  teamEntryCount: 0,
  aiEntryCount: 0,
  numCautions: 1,
  numLeadChanges: 2,
  cornersPerLap: 12,
  eventBestLapSeconds: 66.295,
  eventAverageLapSeconds: 66.89,
  eventLapsComplete: 18,
  weather: { tempCelsius: 19, relHumidity: 45, windKph: 18, skies: 1, precipChance: 0 },
  results: [
    {
      customerId: 111,
      driverName: 'Winner',
      finishPosition: 1,
      startPosition: 1,
      bestLapSeconds: 66.295,
      averageLapSeconds: 66.8,
      interval: 0,
      lapsLead: 18,
      incidents: 0,
      division: 1,
      iRatingDelta: 50,
      srDelta: 0.15,
    },
    {
      customerId: 222,
      driverName: 'Me Driver',
      finishPosition: 3,
      startPosition: 5,
      bestLapSeconds: 67.1,
      averageLapSeconds: 67.5,
      interval: 1.2,
      lapsLead: 0,
      incidents: 4,
      division: 2,
      iRatingDelta: -53,
      srDelta: 0.01,
    },
  ],
};

function renderPage() {
  return render(
    <MemoryRouter initialEntries={['/races/100']}>
      <Routes>
        <Route path="/races/:subsessionId" element={<RaceDetailPage />} />
      </Routes>
    </MemoryRouter>
  );
}

describe('RaceDetailPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    mockUser = null;
    mockGetDriverLaps.mockResolvedValue(EMPTY_LAPS);
  });

  it('shows a loading state while fetching', () => {
    mockGetSubsession.mockReturnValue(new Promise(() => {}));
    renderPage();
    expect(screen.getByText(/loading/i)).toBeInTheDocument();
  });

  it('fetches the subsession from the route param', async () => {
    mockGetSubsession.mockResolvedValue(DETAIL);
    renderPage();
    await waitFor(() =>
      expect(mockGetSubsession).toHaveBeenCalledWith(100, expect.any(AbortSignal))
    );
  });

  it('renders the header KPIs', async () => {
    mockGetSubsession.mockResolvedValue(DETAIL);
    renderPage();
    await waitFor(() =>
      expect(screen.getByRole('heading', { level: 1, name: /Thruxton/ })).toBeInTheDocument()
    );
    expect(screen.getByText('GT3 Cup')).toBeInTheDocument();
    expect(screen.getByText('2,509')).toBeInTheDocument(); // SOF
    // Fastest lap (1:06.295) shows in both the KPI and the winner's best-lap cell.
    expect(screen.getAllByText('1:06.295').length).toBeGreaterThanOrEqual(1);
  });

  it('renders the Split KPI as a one-based position within its Race Session', async () => {
    mockGetSubsession.mockResolvedValue(DETAIL);
    renderPage();
    await waitFor(() => expect(screen.getByText('Split')).toBeInTheDocument());
    expect(screen.getByText('1 of 3')).toBeInTheDocument(); // Split Index 0 of 3
  });

  it('omits the Split KPI when the Split Index is unknown, rather than calling it the first', async () => {
    mockGetSubsession.mockResolvedValue({ ...DETAIL, splitIndex: null, splitCount: null });
    renderPage();
    await waitFor(() => expect(screen.getByText('2,509')).toBeInTheDocument());
    expect(screen.queryByText('Split')).not.toBeInTheDocument();
  });

  it('says why results are missing when the field had team entries', async () => {
    mockGetSubsession.mockResolvedValue({ ...DETAIL, teamEntryCount: 2, aiEntryCount: 0 });
    renderPage();
    await waitFor(() =>
      expect(screen.getByText(/2 team entries are not listed/)).toBeInTheDocument()
    );
  });

  it('adds no caveat to a complete field', async () => {
    mockGetSubsession.mockResolvedValue(DETAIL);
    renderPage();
    await waitFor(() => expect(screen.getByText('Winner')).toBeInTheDocument());
    expect(screen.queryByText(/not listed/)).not.toBeInTheDocument();
  });

  it('adds no caveat when the entries were never counted', async () => {
    mockGetSubsession.mockResolvedValue({
      ...DETAIL,
      teamEntryCount: null,
      aiEntryCount: null,
    });
    renderPage();
    await waitFor(() => expect(screen.getByText('Winner')).toBeInTheDocument());
    expect(screen.queryByText(/not listed/)).not.toBeInTheDocument();
  });

  it('renders weather KPIs when weather is present', async () => {
    mockGetSubsession.mockResolvedValue(DETAIL);
    renderPage();
    await waitFor(() => expect(screen.getByText('19°C')).toBeInTheDocument());
    expect(screen.getByText('Partly Cloudy')).toBeInTheDocument(); // skies index 1
  });

  it('renders classified rows and colors iRating deltas', async () => {
    mockGetSubsession.mockResolvedValue(DETAIL);
    renderPage();
    await waitFor(() => expect(screen.getByText('Winner')).toBeInTheDocument());
    expect(screen.getByText('+50')).toHaveClass('text-primary-container');
    expect(screen.getByText('-53')).toHaveClass('text-error');
  });

  // #590: "you" is the Subject Driver the laps route resolves, never the stored Claimed Identity.
  it("highlights the Subject Driver's row without any Claimed Identity", async () => {
    mockUser = {
      token: 't',
      userId: 'u1',
      displayName: 'Me',
      email: 'm@m.com',
      iRacingCustomerId: null,
      role: 'Standard',
    };
    mockGetSubsession.mockResolvedValue(DETAIL);
    mockGetDriverLaps.mockResolvedValue({ ...EMPTY_LAPS, customerId: 222 });
    renderPage();
    await waitFor(() => expect(screen.getByText('(you)')).toBeInTheDocument());
  });

  it('ignores a stored claim that is not the Subject Driver', async () => {
    mockUser = {
      token: 't',
      userId: 'u1',
      displayName: 'Me',
      email: 'm@m.com',
      iRacingCustomerId: 222,
      role: 'Standard',
    };
    mockGetSubsession.mockResolvedValue(DETAIL);
    mockGetDriverLaps.mockRejectedValue(new Error('no laps'));
    renderPage();
    await waitFor(() => expect(screen.getByText('Winner')).toBeInTheDocument());
    expect(screen.queryByText('(you)')).not.toBeInTheDocument();
  });

  it('shows an error message when the API fails', async () => {
    mockGetSubsession.mockRejectedValue(new Error('Boom'));
    renderPage();
    await waitFor(() => expect(screen.getByText(/boom/i)).toBeInTheDocument());
  });

  it('shows an empty-results message when the field is empty', async () => {
    mockGetSubsession.mockResolvedValue({ ...DETAIL, results: [], weather: null });
    renderPage();
    await waitFor(() => expect(screen.getByText(/no classified results/i)).toBeInTheDocument());
  });

  // ── Your Race Pace card (1.4) ─────────────────────────────────────────────

  it('renders the Your Race Pace card with a lap trace for the Subject Driver', async () => {
    mockUser = {
      token: 't',
      userId: 'u1',
      displayName: 'Winner',
      email: 'w@w.com',
      iRacingCustomerId: null, // no Claimed Identity: the Demo surface supplies the Subject Driver
      role: 'Standard',
    };
    mockGetSubsession.mockResolvedValue(DETAIL);
    mockGetDriverLaps.mockResolvedValue({
      subsessionId: 100,
      customerId: 111,
      meanSeconds: 66.5,
      stdDevSeconds: 0.3,
      fastestLapSeconds: 66.295,
      degSlopeSecondsPerLap: 0.05,
      laps: [
        { lapNumber: 1, lapTimeSeconds: 66.3, incident: false, timed: true },
        { lapNumber: 2, lapTimeSeconds: 66.7, incident: false, timed: true },
      ],
    });
    renderPage();

    await waitFor(() => expect(screen.getByText(/your race pace/i)).toBeInTheDocument());
    // #590: the server returns the Subject Driver's laps; no Customer ID is sent.
    expect(mockGetDriverLaps).toHaveBeenCalledWith(100, expect.any(AbortSignal));
    expect(screen.getByRole('img', { name: /lap time trace/i })).toBeInTheDocument();
  });

  it('shows no pace card when the Subject Driver did not race', async () => {
    mockUser = {
      token: 't',
      userId: 'u1',
      displayName: 'Bystander',
      email: 'b@b.com',
      iRacingCustomerId: null,
      role: 'Standard',
    };
    mockGetSubsession.mockResolvedValue(DETAIL);
    mockGetDriverLaps.mockResolvedValue({
      ...EMPTY_LAPS,
      customerId: 999, // not among DETAIL.results
      laps: [
        { lapNumber: 1, lapTimeSeconds: 66.3, incident: false, timed: true },
        { lapNumber: 2, lapTimeSeconds: 66.7, incident: false, timed: true },
      ],
    });
    renderPage();

    await waitFor(() => expect(mockGetDriverLaps).toHaveBeenCalled());
    await waitFor(() => expect(screen.getByText('Winner')).toBeInTheDocument());
    expect(screen.queryByText(/your race pace/i)).not.toBeInTheDocument();
    expect(screen.queryByText('(you)')).not.toBeInTheDocument();
  });

  it('does not request laps for a signed-out visitor', async () => {
    mockGetSubsession.mockResolvedValue(DETAIL);
    renderPage();

    await waitFor(() => expect(screen.getByText('Winner')).toBeInTheDocument());
    expect(mockGetDriverLaps).not.toHaveBeenCalled();
  });
});
