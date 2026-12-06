import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { describe, it, expect, vi, beforeEach, type MockInstance } from 'vitest';
import CancelDeletionPage from './CancelDeletionPage';
import { forgetFollowedLinks } from './followCancelLink';
import { api, ApiError, type AccountDeletionLinkOutcome } from '../../services/api';

vi.mock('../../services/api', async importOriginal => {
  const { mockApiModule } = await import('../../test/apiMock');
  return mockApiModule(importOriginal);
});

function renderAt(search: string) {
  return render(
    <MemoryRouter initialEntries={[`/cancel-deletion${search}`]}>
      <CancelDeletionPage />
    </MemoryRouter>
  );
}

let cancelByLink: MockInstance<typeof api.cancelAccountDeletionByLink>;

function answer(outcome: AccountDeletionLinkOutcome) {
  cancelByLink.mockResolvedValue({ outcome });
}

async function keepAccount() {
  await userEvent.click(screen.getByRole('button', { name: /keep my account/i }));
}

describe('CancelDeletionPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    forgetFollowedLinks();
    cancelByLink = vi.spyOn(api, 'cancelAccountDeletionByLink');
  });

  it('only shows the link until the reader asks to keep the account', () => {
    // A mail system's link checker can open and run the page; it must not undo a deletion.
    renderAt('?request=r1&token=tok');

    expect(
      screen.getByRole('heading', { level: 1, name: /cancel account deletion/i })
    ).toBeVisible();
    expect(screen.getByRole('status')).toHaveTextContent(/scheduled for deletion/i);
    expect(screen.getByRole('button', { name: /keep my account/i })).toBeEnabled();
    expect(cancelByLink).not.toHaveBeenCalled();
  });

  it('sends the request and token from the link when asked, and says so while it waits', async () => {
    cancelByLink.mockReturnValue(new Promise(() => {}));
    renderAt('?request=r1&token=tok%2B1');

    await keepAccount();

    expect(cancelByLink).toHaveBeenCalledWith('r1', 'tok+1');
    expect(screen.getByRole('status')).toHaveTextContent(/cancelling/i);
    expect(screen.getByRole('button', { name: /keep my account/i })).toBeDisabled();
  });

  it('confirms a cancelled deletion and sends the reader on to sign in', async () => {
    answer('cancelled');
    renderAt('?request=r1&token=tok');

    await keepAccount();

    expect(await screen.findByText(/the deletion is cancelled/i)).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent(/stays exactly as it was/i);
    expect(screen.getByRole('link', { name: /continue to sign in/i })).toHaveAttribute(
      'href',
      '/login'
    );
    expect(screen.queryByRole('button', { name: /keep my account/i })).not.toBeInTheDocument();
  });

  it('says plainly that the deletion was already cancelled', async () => {
    answer('alreadyCancelled');
    renderAt('?request=r1&token=tok');

    await keepAccount();

    expect(await screen.findByText(/already cancelled/i)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /continue to sign in/i })).toHaveAttribute(
      'href',
      '/login'
    );
  });

  it('says plainly that the deletion is already being carried out', async () => {
    answer('alreadyStarted');
    renderAt('?request=r1&token=tok');

    await keepAccount();

    expect(await screen.findByText(/already being deleted/i)).toBeInTheDocument();
    expect(screen.getByText(/can no longer be cancelled/i)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /back to home/i })).toHaveAttribute('href', '/');
  });

  it('says plainly that the link has expired once the grace period is over', async () => {
    answer('expired');
    renderAt('?request=r1&token=tok');

    await keepAccount();

    expect(await screen.findByText(/this link has expired/i)).toBeInTheDocument();
    expect(screen.getByText(/7 days to cancel/i)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /back to home/i })).toHaveAttribute('href', '/');
  });

  it('explains a link that cannot cancel anything, and that signing in still can', async () => {
    answer('invalid');
    renderAt('?request=r1&token=tampered');

    await keepAccount();

    expect(await screen.findByText(/this link can.t cancel a deletion/i)).toBeInTheDocument();
    expect(screen.getByText(/signing in offers to cancel/i)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /back to sign in/i })).toHaveAttribute(
      'href',
      '/login'
    );
  });

  it.each([[''], ['?request=r1'], ['?token=tok']])(
    'treats a link missing its request or token (%s) as invalid, with nothing to press',
    search => {
      renderAt(search);

      expect(screen.getByText(/this link can.t cancel a deletion/i)).toBeInTheDocument();
      expect(screen.queryByRole('button', { name: /keep my account/i })).not.toBeInTheDocument();
      expect(cancelByLink).not.toHaveBeenCalled();
    }
  );

  it('shows the error and lets the reader try again when the request itself fails', async () => {
    cancelByLink
      .mockRejectedValueOnce(new ApiError(429, 'Too many requests.'))
      .mockResolvedValue({ outcome: 'cancelled' });
    renderAt('?request=r1&token=tok');

    await keepAccount();
    expect(await screen.findByText(/too many requests/i)).toBeInTheDocument();
    expect(screen.getByText(/try again in a moment/i)).toBeInTheDocument();

    await keepAccount();
    expect(await screen.findByText(/the deletion is cancelled/i)).toBeInTheDocument();
    expect(cancelByLink).toHaveBeenCalledTimes(2);
  });

  it('follows the link once when the page remounts mid-request, and still reports the cancellation', async () => {
    // The app remounts its routes when the signed-in User changes, which opening the link in a
    // browser holding the revoked session does. A second request would answer "already cancelled".
    let resolve!: (value: { outcome: AccountDeletionLinkOutcome }) => void;
    cancelByLink
      .mockReturnValueOnce(new Promise(r => (resolve = r)))
      .mockResolvedValue({ outcome: 'alreadyCancelled' });

    const first = renderAt('?request=r1&token=tok');
    await keepAccount();
    first.unmount();
    renderAt('?request=r1&token=tok');
    await keepAccount();
    resolve({ outcome: 'cancelled' });

    expect(await screen.findByText(/the deletion is cancelled/i)).toBeInTheDocument();
    expect(cancelByLink).toHaveBeenCalledTimes(1);
  });
});
