import { render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, it, expect } from 'vitest';
import HomePage from '../HomePage';

function renderHome() {
  return render(
    <MemoryRouter>
      <HomePage />
    </MemoryRouter>
  );
}

describe('HomePage', () => {
  it('renders the hero heading', () => {
    renderHome();
    expect(screen.getByRole('heading', { name: /win races/i })).toBeInTheDocument();
  });

  it('renders sign in and browse series CTAs', () => {
    renderHome();
    expect(screen.getAllByRole('link', { name: /start free/i }).length).toBeGreaterThan(0);
    expect(screen.getByRole('link', { name: /browse series/i })).toBeInTheDocument();
  });

  it('renders the features section', () => {
    renderHome();
    expect(screen.getByText('Performance Percentiles')).toBeInTheDocument();
    expect(screen.getByText('Edge Recommendations')).toBeInTheDocument();
    expect(screen.getByText('Telemetry, Decoded')).toBeInTheDocument();
  });

  it('does not suggest that typing a customer ID unlocks anything', () => {
    const { container } = renderHome();
    const text = container.textContent ?? '';
    expect(text).not.toMatch(/link your customer\s+ID and go/i);
    expect(text).toMatch(/Create an account to get started/);
  });

  it('renders percentile mention in hero body copy', () => {
    renderHome();
    expect(screen.getAllByText(/percentile/i).length).toBeGreaterThan(0);
  });

  // #598: every claim on the page is true of the app today, or marked as an illustration or as
  // what live data will bring.
  describe('makes no claim the app does not meet today (#598)', () => {
    it.each([
      [/\bLIVE\b/],
      [/48K/],
      [/laps ingested/i],
      [/1,240/],
      [/active series/i],
      [/all license classes/i],
      [/real-time/i],
      [/leaderboard/i],
      [/corner/i],
      [/sync/i],
      [/how it works/i],
      [/pricing/i],
      [/standing/i],
      [/free for standard drivers/i],
    ])('the page does not say %s', forbidden => {
      const { container } = renderHome();
      expect(container).not.toHaveTextContent(forbidden);
    });

    it('shows only nav items that are links, with Series leading to the series catalog', () => {
      renderHome();
      const nav = screen.getByRole('navigation');
      const links = within(nav).getAllByRole('link');
      expect(links.map(link => link.textContent).join('')).toBe(nav.textContent);
      expect(within(nav).getByRole('link', { name: 'Series' })).toHaveAttribute('href', '/series');
    });

    it('says live data is not connected and names what works today', () => {
      renderHome();
      const hero = screen.getByText(/live iRacing data isn't connected yet/i);
      expect(hero).toHaveTextContent(/official race results/i);
      expect(hero).toHaveTextContent(/Percentile Rank/);
      expect(hero).toHaveTextContent(/series catalog/i);
      expect(hero).toHaveTextContent(/opt into the synthetic preview/i);
    });

    it('closes with a free account invitation that names no tier', () => {
      renderHome();
      expect(screen.getByText('Free. Create an account to get started.')).toBeInTheDocument();
    });
  });

  describe('timing card illustration (#598)', () => {
    function board() {
      return screen.getByRole('figure', { name: /illustration · IMSA GT3 · WATKINS GLEN/i });
    }

    it('is tagged as an illustration and never reads as live, whatever the CSS casing', () => {
      renderHome();
      expect(board()).toHaveTextContent('WK 9 · 4,820 drivers');
      expect(board()).not.toHaveTextContent(/\blive\b/i);
    });

    it('shows the Field Positions around the User, with the User at P192 and no driver names', () => {
      renderHome();
      const rows = within(board()).getAllByRole('listitem');
      expect(rows.map(row => row.textContent?.match(/^P\d+/)?.[0])).toEqual([
        'P190',
        'P191',
        'P192',
        'P193',
        'P194',
      ]);
      expect(rows.filter(row => within(row).queryByText('You'))).toEqual([rows[2]]);
      expect(board()).not.toHaveTextContent(/Tervonen|Tanaka|Reyes|Halberg/);
    });

    it('states the User’s Top Share, which 192 of 4,820 rounds up to', () => {
      renderHome();
      expect(board()).toHaveTextContent('Your Top Share this week');
      expect(board()).toHaveTextContent('TOP 4%');
    });
  });

  describe('feature cards (#598)', () => {
    const card = (title: string) => screen.getByRole('article', { name: title });

    it.each(['Performance Percentiles', 'Edge Recommendations', 'Telemetry, Decoded'])(
      '%s carries a "With live data" tag',
      title => {
        renderHome();
        expect(within(card(title)).getByText('With live data')).toBeInTheDocument();
      }
    );

    it('describes each capability in the domain terms', () => {
      renderHome();
      expect(card('Performance Percentiles')).toHaveTextContent(
        /Personal Best ranked against every Driver’s Personal Best in the Field for that Car and Race Week, shown as a Top Share/
      );
      expect(card('Edge Recommendations')).toHaveTextContent(
        /Cars ordered by your fastest Projected Lap/
      );
      expect(card('Telemetry, Decoded')).toHaveTextContent(/\.ibt files/);
    });
  });
});
