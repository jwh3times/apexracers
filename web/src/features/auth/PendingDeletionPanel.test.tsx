import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, it, expect, vi } from 'vitest';
import PendingDeletionPanel from './PendingDeletionPanel';

describe('PendingDeletionPanel', () => {
  it('names the state as a heading and shows the server message', () => {
    render(
      <PendingDeletionPanel
        message="Scheduled for 13 December 2026."
        onCancelDeletion={vi.fn<() => Promise<void>>()}
        onBack={vi.fn<() => void>()}
      />
    );
    expect(
      screen.getByRole('region', { name: /account scheduled for deletion/i })
    ).toBeInTheDocument();
    expect(screen.getByText('Scheduled for 13 December 2026.')).toBeInTheDocument();
  });

  it('disables both actions while cancelling', async () => {
    const user = userEvent.setup();
    render(
      <PendingDeletionPanel
        message="Pending."
        onCancelDeletion={() => new Promise<void>(() => {})}
        onBack={vi.fn<() => void>()}
      />
    );

    await user.click(screen.getByRole('button', { name: /cancel deletion/i }));

    expect(screen.getByRole('button', { name: /please wait/i })).toBeDisabled();
    expect(screen.getByRole('button', { name: /back to sign in/i })).toBeDisabled();
  });

  it('falls back to a generic message when the failure is not an Error', async () => {
    const user = userEvent.setup();
    render(
      <PendingDeletionPanel
        message="Pending."
        onCancelDeletion={vi.fn<() => Promise<void>>().mockRejectedValue('boom')}
        onBack={vi.fn<() => void>()}
      />
    );

    await user.click(screen.getByRole('button', { name: /cancel deletion/i }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Could not cancel the deletion.');
  });

  it('goes back on request', async () => {
    const user = userEvent.setup();
    const onBack = vi.fn<() => void>();
    render(
      <PendingDeletionPanel
        message="Pending."
        onCancelDeletion={vi.fn<() => Promise<void>>()}
        onBack={onBack}
      />
    );

    await user.click(screen.getByRole('button', { name: /back to sign in/i }));

    expect(onBack).toHaveBeenCalledOnce();
  });
});
