import { render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { describe, it, expect } from 'vitest';
import HomePage from '../HomePage';

describe('HomePage', () => {
  it('renders the hero heading', () => {
    render(
      <MemoryRouter>
        <HomePage />
      </MemoryRouter>
    );
    expect(screen.getByRole('heading', { name: /win races/i })).toBeInTheDocument();
  });

  it('renders sign in and browse series CTAs', () => {
    render(
      <MemoryRouter>
        <HomePage />
      </MemoryRouter>
    );
    expect(screen.getAllByRole('link', { name: /start free/i }).length).toBeGreaterThan(0);
    expect(screen.getByRole('link', { name: /browse series/i })).toBeInTheDocument();
  });

  it('renders the features section', () => {
    render(
      <MemoryRouter>
        <HomePage />
      </MemoryRouter>
    );
    expect(screen.getByText('Performance Percentiles')).toBeInTheDocument();
    expect(screen.getByText('Edge Recommendations')).toBeInTheDocument();
    expect(screen.getByText('Telemetry, Decoded')).toBeInTheDocument();
  });

  it('does not suggest that typing a customer ID unlocks anything', () => {
    const { container } = render(
      <MemoryRouter>
        <HomePage />
      </MemoryRouter>
    );
    const text = container.textContent ?? '';
    expect(text).not.toMatch(/link your customer\s+ID and go/i);
    expect(text).toMatch(/Create an account to get started/);
  });

  it('shows only nav entries that lead somewhere', () => {
    render(
      <MemoryRouter>
        <HomePage />
      </MemoryRouter>
    );
    const nav = screen.getByRole('navigation');
    expect(within(nav).getByRole('link', { name: 'Series' })).toHaveAttribute('href', '/series');
    expect(nav).not.toHaveTextContent(/how it works/i);
    expect(nav).not.toHaveTextContent(/pricing/i);
    expect(screen.queryByText(/pricing/i)).not.toBeInTheDocument();
  });

  it('presents the timing board as an illustration with sample data, not live results', () => {
    const { container } = render(
      <MemoryRouter>
        <HomePage />
      </MemoryRouter>
    );
    const board = screen.getByRole('figure', { name: /illustration/i });
    expect(board).toHaveTextContent(/sample data/i);
    expect(container).not.toHaveTextContent(/\bLIVE\b/);
    expect(container).not.toHaveTextContent(/4,820 drivers/);
    expect(container).not.toHaveTextContent(/your standing this week/i);
  });

  it('makes no claim of ingested or real-time iRacing data', () => {
    const { container } = render(
      <MemoryRouter>
        <HomePage />
      </MemoryRouter>
    );
    expect(container).not.toHaveTextContent(/ingested/i);
    expect(container).not.toHaveTextContent(/1,240 active series/i);
    expect(container).not.toHaveTextContent(/real-time/i);
    expect(container).toHaveTextContent(/synthetic/i);
  });

  it('labels each feature as a synthetic-data preview or a plan', () => {
    const { container } = render(
      <MemoryRouter>
        <HomePage />
      </MemoryRouter>
    );
    const card = (title: string) => screen.getByRole('heading', { name: title }).parentElement!;
    expect(card('Performance Percentiles')).toHaveTextContent(/preview · synthetic data/i);
    expect(card('Edge Recommendations')).toHaveTextContent(/preview · synthetic data/i);
    expect(card('Telemetry, Decoded')).toHaveTextContent(/planned/i);
    expect(card('Telemetry, Decoded')).toHaveTextContent(/uploads are switched off/i);
    expect(container).not.toHaveTextContent(/sync straight from iRacing/i);
  });

  it('renders percentile mention in hero body copy', () => {
    render(
      <MemoryRouter>
        <HomePage />
      </MemoryRouter>
    );
    expect(screen.getAllByText(/percentile/i).length).toBeGreaterThan(0);
  });
});
