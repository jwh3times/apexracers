import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import PercentileCarPage from './PercentileCarPage';
import { api, ApiError } from '../../services/api';
import type { PercentileResult } from '../../services/api';
import { PaceSourceProvider } from '../../context/PaceSourceProvider';

// Keeps the real error classes — the page branches on `instanceof ApiError`, so a hand-rolled
// stand-in would make the test pass against itself rather than against the module's contract.
vi.mock('../../services/api', async importOriginal => {
  const { mockApiModule } = await import('../../test/apiMock');
  return mockApiModule(importOriginal);
});

// The page never reads the User's Claimed Identity: the server computes for the Subject Driver
// (#590). The mock lets a test prove a stored claim changes nothing.
let mockIRacingCustomerId: number | null = null;

vi.mock('../../context/AuthContext', () => ({
  useAuth: () => ({
    user: { userId: 'user-1', iRacingCustomerId: mockIRacingCustomerId },
  }),
}));

const mockGetPercentile = vi.mocked(api.getPercentile);

function makeBin(i: number, containsUser = false) {
  return { minSeconds: 120 + i, maxSeconds: 121 + i, count: 5, containsUser };
}

const MOCK_RESULT: PercentileResult = {
  seriesId: 9001,
  raceWeekIndex: 1,
  carId: 9001,
  customerId: 100001,
  percentileRank: 73.4,
  fieldPosition: 134,
  topSharePercent: 27,
  sampleSize: 500,
  isPercentilePresentable: true,
  computedAt: '2026-05-11T12:00:00Z',
  seriesName: 'VRS GT3 Sprint',
  trackName: 'Spa-Francorchamps',
  trackConfigName: 'Full',
  yourBestLapSeconds: 132.5,
  yourBestLapEvidence: 'RaceLap',
  uploadedBestOutsideWeek: null,
  fieldBestLapSeconds: 130.0,
  fieldMedianLapSeconds: 136.0,
  distribution: Array.from({ length: 20 }, (_, i) => makeBin(i, i === 10)),
  worldRecordLapSeconds: null,
  worldRecordGapSeconds: null,
};

function renderPage(
  options: {
    carId?: string;
    state?: { carName?: string };
  } = {}
) {
  const carId = options.carId ?? '9001';
  return render(
    <PaceSourceProvider>
      <MemoryRouter
        initialEntries={[
          {
            pathname: `/series/9001/weeks/1/cars/${carId}/percentile`,
            state: options.state,
          },
        ]}
      >
        <Routes>
          <Route
            path="/series/:seriesId/weeks/:raceWeekIndex/cars/:carId/percentile"
            element={<PercentileCarPage />}
          />
        </Routes>
      </MemoryRouter>
    </PaceSourceProvider>
  );
}

describe('PercentileCarPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    mockIRacingCustomerId = null;
  });

  // ── Header / name ─────────────────────────────────────────────────────────

  it('shows car name from route state', () => {
    mockGetPercentile.mockReturnValue(new Promise(() => {}));
    renderPage({ state: { carName: 'Porsche 911 GT3 R (992)' } });
    expect(screen.getByText('Porsche 911 GT3 R (992)')).toBeInTheDocument();
  });

  it('falls back to "Car <id>" when no route state', () => {
    mockGetPercentile.mockReturnValue(new Promise(() => {}));
    renderPage({ carId: '9001' });
    expect(screen.getByText('Car 9001')).toBeInTheDocument();
  });

  // ── The Subject Driver only (#590) ────────────────────────────────────────

  it("fetches the Subject Driver's percentile on mount with no Customer ID", async () => {
    mockGetPercentile.mockResolvedValue(MOCK_RESULT);

    renderPage();

    await waitFor(() =>
      expect(mockGetPercentile).toHaveBeenCalledWith(
        9001,
        1,
        9001,
        expect.any(Object),
        expect.any(AbortSignal)
      )
    );
    await waitFor(() => expect(screen.getByText(/you're faster than/i)).toBeInTheDocument());
  });

  it('never offers a Customer ID lookup, with or without a stored claim', async () => {
    for (const claim of [null, 100042]) {
      mockIRacingCustomerId = claim;
      mockGetPercentile.mockResolvedValue(MOCK_RESULT);
      const { unmount } = renderPage();
      await waitFor(() => expect(screen.getByText(/you're faster than/i)).toBeInTheDocument());
      expect(screen.queryByLabelText(/iRacing Customer ID/i)).not.toBeInTheDocument();
      expect(screen.queryByRole('button', { name: /look up/i })).not.toBeInTheDocument();
      unmount();
    }
    for (const call of mockGetPercentile.mock.calls) expect(call).not.toContain(100042);
  });

  it('shows the percentile headline and field size', async () => {
    mockGetPercentile.mockResolvedValue(MOCK_RESULT);
    renderPage();

    await waitFor(() => expect(screen.getByText(/you're faster than/i)).toBeInTheDocument());
    // The Percentile Rank, to one decimal, in the headline and again in the stat grid.
    expect(within(screen.getByText(/you're faster than/i)).getByText('73.4%')).toBeInTheDocument();
    expect(
      within(screen.getByText('Percentile rank').parentElement!).getByText('73.4%')
    ).toBeInTheDocument();
    expect(screen.getAllByText(/500/).length).toBeGreaterThan(0);
  });

  it('reports the field size instead of a percentile badge below the minimum', async () => {
    mockGetPercentile.mockResolvedValue({
      ...MOCK_RESULT,
      sampleSize: 1,
      isPercentilePresentable: false,
    });
    renderPage();

    await waitFor(() => expect(screen.getByText('Not enough times yet')).toBeInTheDocument());
    expect(screen.getByText('Only 1 driver has set a time this week.')).toBeInTheDocument();
    expect(screen.queryByText(/you're faster than/i)).not.toBeInTheDocument();
  });

  it('shows not-found message on 404', async () => {
    // What the API actually throws: ASP.NET fills a bare NotFound() in as ProblemDetails, so
    // humanMessageFor stops at its title — the message is "Not Found", never a status line.
    mockGetPercentile.mockRejectedValue(new ApiError(404, 'Not Found'));

    renderPage({ state: { carName: 'Porsche GT3' } });

    await waitFor(() => expect(screen.getByText(/no race lap found/i)).toBeInTheDocument());
  });

  it('shows error message on non-404 failure', async () => {
    mockGetPercentile.mockRejectedValue(new Error('Service unavailable'));
    renderPage();

    await waitFor(() => expect(screen.getByText(/service unavailable/i)).toBeInTheDocument());
  });

  it('shows stat grid with your best and field best lap times', async () => {
    mockGetPercentile.mockResolvedValue(MOCK_RESULT);
    renderPage();

    await waitFor(() => {
      expect(screen.getByText('Your best')).toBeInTheDocument();
      expect(screen.getByText('Field best')).toBeInTheDocument();
      expect(screen.getByText('Field median')).toBeInTheDocument();
      expect(screen.getByText('Gap to P1')).toBeInTheDocument();
    });
  });

  it('names the evidence behind your best lap', async () => {
    mockGetPercentile.mockResolvedValue(MOCK_RESULT); // yourBestLapEvidence: 'RaceLap'
    renderPage();

    await waitFor(() => expect(screen.getByText('Race lap')).toBeInTheDocument());
  });

  it('says so when the ranked lap was uploaded rather than raced', async () => {
    // The field is composed entirely of race laps, so a driver ranked on an uploaded lap is being
    // compared with laps of a kind theirs is not. The number alone cannot tell them that.
    mockGetPercentile.mockResolvedValue({ ...MOCK_RESULT, yourBestLapEvidence: 'UploadedLap' });
    renderPage();

    await waitFor(() => expect(screen.getByText('Uploaded lap')).toBeInTheDocument());
    expect(screen.queryByText('Race lap')).not.toBeInTheDocument();
  });

  it('says when a faster uploaded lap was left out by the race week bound', async () => {
    mockGetPercentile.mockResolvedValue({
      ...MOCK_RESULT,
      uploadedBestOutsideWeek: { lapSeconds: 92.418, recordedAt: '2026-03-12T18:00:00Z' },
    });
    renderPage();

    await waitFor(() =>
      expect(screen.getByText(/set outside this race week/i)).toBeInTheDocument()
    );
    // The lap and the day it was driven both have to be there, or the note cannot be acted on.
    expect(screen.getByText('1:32.418')).toBeInTheDocument();
    expect(screen.getByText(/Mar 12, 2026/)).toBeInTheDocument();
  });

  it('says nothing about exclusions when the bound left nothing out', async () => {
    mockGetPercentile.mockResolvedValue(MOCK_RESULT); // uploadedBestOutsideWeek: null
    renderPage();

    await waitFor(() => expect(screen.getByText('Field best')).toBeInTheDocument());
    expect(screen.queryByText(/set outside this race week/i)).not.toBeInTheDocument();
  });

  it('shows distribution chart label', async () => {
    mockGetPercentile.mockResolvedValue(MOCK_RESULT);
    renderPage();

    await waitFor(() => expect(screen.getByText(/lap time distribution/i)).toBeInTheDocument());
  });

  it('shows world-record stats when a WR is available', async () => {
    mockGetPercentile.mockResolvedValue({
      ...MOCK_RESULT,
      worldRecordLapSeconds: 129.0,
      worldRecordGapSeconds: 3.5,
    });
    renderPage();

    await waitFor(() => expect(screen.getByText('World record')).toBeInTheDocument());
    expect(screen.getByText('Gap to WR')).toBeInTheDocument();
    expect(screen.getByText('+3.500')).toBeInTheDocument();
  });

  it('omits world-record stats when no WR is available', async () => {
    mockGetPercentile.mockResolvedValue(MOCK_RESULT); // WR fields null
    renderPage();

    await waitFor(() => expect(screen.getByText('Field best')).toBeInTheDocument());
    expect(screen.queryByText('World record')).not.toBeInTheDocument();
  });

  // ── CalculationSource ─────────────────────────────────────────────────────

  it('shows CalculationSource pace controls once loaded', async () => {
    mockGetPercentile.mockResolvedValue(MOCK_RESULT);
    renderPage();
    await waitFor(() => expect(screen.getByRole('radiogroup')).toBeInTheDocument());
  });

  it('switching to blend mode re-fetches with includeUploadedLaps true', async () => {
    mockGetPercentile.mockResolvedValue(MOCK_RESULT);
    renderPage();
    await waitFor(() => expect(mockGetPercentile).toHaveBeenCalledTimes(1));

    fireEvent.click(screen.getByRole('radio', { name: /official \+ my uploaded laps/i }));

    await waitFor(() =>
      expect(mockGetPercentile).toHaveBeenCalledWith(
        9001,
        1,
        9001,
        expect.objectContaining({ includeUploadedLaps: true }),
        expect.any(AbortSignal)
      )
    );
  });
});
