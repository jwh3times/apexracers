import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import SeriesPage from './SeriesPage';
import { api, type Series } from '../../services/api';
import { FeatureFlagContext } from '../../context/FeatureFlagContext';

vi.mock('../../services/api', async importOriginal => {
  const { mockApiModule } = await import('../../test/apiMock');
  return mockApiModule(importOriginal);
});

const mockGetSeries = vi.mocked(api.getSeries);

function mk(overrides: Partial<Series> = {}): Series {
  return {
    id: 1,
    name: 'GT3 Cup',
    seasonId: 10,
    currentRaceWeekIndex: 5,
    category: null,
    trackName: null,
    trackConfigName: null,
    carCount: 0,
    driverCount: 0,
    ...overrides,
  };
}

// The Demo surface by default; `live` alone is Real provenance (#590).
function renderPage(flags: readonly string[] = ['iracing-demo']) {
  return render(
    <FeatureFlagContext.Provider value={{ isEnabled: key => flags.includes(key), ready: true }}>
      <MemoryRouter>
        <SeriesPage />
      </MemoryRouter>
    </FeatureFlagContext.Provider>
  );
}

describe('SeriesPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('shows loading state initially', () => {
    mockGetSeries.mockReturnValue(new Promise(() => {}));
    renderPage();
    expect(screen.getByText(/loading/i)).toBeInTheDocument();
  });

  it('shows error message when API fails', async () => {
    mockGetSeries.mockRejectedValue(new Error('Network error'));
    renderPage();
    await waitFor(() => expect(screen.getByText(/network error/i)).toBeInTheDocument());
  });

  it('shows empty state when no series returned', async () => {
    mockGetSeries.mockResolvedValue([]);
    renderPage();
    await waitFor(() => expect(screen.getByText(/no active series/i)).toBeInTheDocument());
  });

  it('renders series as links when currentRaceWeekIndex is set', async () => {
    mockGetSeries.mockResolvedValue([
      {
        id: 1,
        name: 'GT3 Cup',
        seasonId: 10,
        currentRaceWeekIndex: 5,
        category: null,
        trackName: null,
        trackConfigName: null,
        carCount: 0,
        driverCount: 0,
      },
    ]);
    renderPage();
    await waitFor(() => {
      const link = screen.getByRole('link', { name: /GT3 Cup/ });
      expect(link).toHaveAttribute('href', '/series/1/weeks/5');
    });
  });

  it('links a series to its schedule, not Race Week detail, under live data alone', async () => {
    mockGetSeries.mockResolvedValue([mk()]);
    renderPage(['iracing-live']);
    await waitFor(() => {
      const link = screen.getByRole('link', { name: /GT3 Cup/ });
      expect(link).toHaveAttribute('href', '/series/1/schedule');
      expect(link).toHaveTextContent(/view schedule/i);
    });
  });

  it('labels the opening race week as WK 1 while still routing to index 0', async () => {
    // The zero-based Race Week Index 0 is the first week of a
    // season rendered as "WK 0". The label is one-based; the route it links to must not be.
    mockGetSeries.mockResolvedValue([mk({ currentRaceWeekIndex: 0 })]);
    renderPage();
    await waitFor(() => {
      expect(screen.getByText(/WK 1$/)).toBeInTheDocument();
      expect(screen.getByRole('link', { name: /GT3 Cup/ })).toHaveAttribute(
        'href',
        '/series/1/weeks/0'
      );
    });
  });

  it('labels a later race week one-based', async () => {
    mockGetSeries.mockResolvedValue([mk({ currentRaceWeekIndex: 5 })]);
    renderPage();
    await waitFor(() => expect(screen.getByText(/WK 6$/)).toBeInTheDocument());
  });

  it('renders series as plain text when currentRaceWeekIndex is null', async () => {
    mockGetSeries.mockResolvedValue([mk({ currentRaceWeekIndex: null })]);
    renderPage();
    await waitFor(() => {
      expect(screen.getByText('GT3 Cup')).toBeInTheDocument();
      expect(screen.queryByRole('link', { name: /GT3 Cup/ })).not.toBeInTheDocument();
    });
  });

  it('renders a rich card with category badge, track config, and car/driver counts', async () => {
    mockGetSeries.mockResolvedValue([
      mk({
        category: 'Sports Car',
        trackName: 'Spa',
        trackConfigName: 'Endurance',
        carCount: 12,
        driverCount: 3456,
      }),
    ]);
    renderPage();
    await waitFor(() => expect(screen.getByText('Sports Car')).toBeInTheDocument());
    expect(screen.getByText('Spa')).toBeInTheDocument();
    expect(screen.getByText('· Endurance')).toBeInTheDocument();
    expect(screen.getByText('12')).toBeInTheDocument(); // car count
    expect(screen.getByText('3,456')).toBeInTheDocument(); // driver count, localized
    expect(screen.getByRole('link', { name: /GT3 Cup/ })).toHaveAccessibleName(
      /Sports Car\s*S10 · WK 6 GT3 Cup Spa\s*· Endurance Cars 12 Drivers 3,456 View week →/
    );
  });

  it('shows no Driver count, and never zero, when the API withholds it', async () => {
    mockGetSeries.mockResolvedValue([mk({ carCount: 12, driverCount: null })]);
    renderPage();
    await waitFor(() => expect(screen.getByText('GT3 Cup')).toBeInTheDocument());
    expect(screen.getByText('12')).toBeInTheDocument(); // car count still shown
    expect(screen.queryByText('Drivers')).not.toBeInTheDocument();
    expect(screen.queryByText('0')).not.toBeInTheDocument();
  });

  it('shows no Driver count when the count is zero', async () => {
    mockGetSeries.mockResolvedValue([mk({ carCount: 12, driverCount: 0 })]);
    renderPage();
    await waitFor(() => expect(screen.getByText('GT3 Cup')).toBeInTheDocument());
    expect(screen.queryByText('Drivers')).not.toBeInTheDocument();
    expect(screen.queryByText('0')).not.toBeInTheDocument();
  });

  it('filters by the search box and shows an empty state when nothing matches', async () => {
    mockGetSeries.mockResolvedValue([
      mk({ id: 1, name: 'GT3 Cup' }),
      mk({ id: 2, name: 'Formula Vee' }),
    ]);
    renderPage();
    await waitFor(() => expect(screen.getByText('GT3 Cup')).toBeInTheDocument());

    const search = screen.getByPlaceholderText(/search series/i);
    fireEvent.change(search, { target: { value: 'formula' } });
    expect(screen.queryByText('GT3 Cup')).not.toBeInTheDocument();
    expect(screen.getByText('Formula Vee')).toBeInTheDocument();

    fireEvent.change(search, { target: { value: 'zzz' } });
    expect(screen.getByText(/no series match your search/i)).toBeInTheDocument();
  });

  it('filters by category chips and toggles the active chip off', async () => {
    mockGetSeries.mockResolvedValue([
      mk({ id: 1, name: 'GT3 Cup', category: 'Sports Car' }),
      mk({ id: 2, name: 'Formula Vee', category: 'Formula Car' }),
    ]);
    renderPage();
    await waitFor(() => expect(screen.getByText('GT3 Cup')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: 'Formula Car' }));
    expect(screen.queryByText('GT3 Cup')).not.toBeInTheDocument();
    expect(screen.getByText('Formula Vee')).toBeInTheDocument();

    // Clicking the active chip again clears the filter → both shown.
    fireEvent.click(screen.getByRole('button', { name: 'Formula Car' }));
    expect(screen.getByText('GT3 Cup')).toBeInTheDocument();
    expect(screen.getByText('Formula Vee')).toBeInTheDocument();
  });
});
