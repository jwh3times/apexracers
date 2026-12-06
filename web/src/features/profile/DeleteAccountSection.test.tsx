import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { describe, it, expect, vi, beforeEach, type MockInstance } from 'vitest';
import DeleteAccountSection from './DeleteAccountSection';
import { api, ApiError } from '../../services/api';
import { deletionDateLabel } from '../../utils/accountDeletion';

vi.mock('../../services/api', async importOriginal => {
  const { mockApiModule } = await import('../../test/apiMock');
  return mockApiModule(importOriginal);
});

const EMAIL = 'leaving@example.com';
const DUE = '2026-12-13T12:00:00Z';

let requestDeletion: MockInstance<typeof api.requestAccountDeletion>;

function renderSection(onSignOut = vi.fn<() => Promise<void>>().mockResolvedValue(undefined)) {
  render(
    <MemoryRouter>
      <DeleteAccountSection accountEmail={EMAIL} onSignOut={onSignOut} />
    </MemoryRouter>
  );
  return onSignOut;
}

async function openDialog(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByRole('button', { name: /delete account…/i }));
  return screen.getByRole('dialog', { name: /delete your account/i });
}

describe('DeleteAccountSection', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    requestDeletion = vi.spyOn(api, 'requestAccountDeletion');
  });

  it('opens a modal dialog that explains what is deleted, what is kept and the 7-day window', async () => {
    const user = userEvent.setup();
    renderSection();

    const dialog = await openDialog(user);

    expect(dialog).toHaveAttribute('open');
    expect(dialog).toHaveAccessibleDescription(/for 7 days your account can still be recovered/i);
    expect(screen.getByText('What is deleted')).toBeInTheDocument();
    expect(screen.getByText(/your uploaded laps and the rivals you follow/i)).toBeInTheDocument();
    expect(screen.getByText('What is kept')).toBeInTheDocument();
    expect(screen.getByText(/records in write-once storage/i)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /privacy policy/i })).toHaveAttribute(
      'href',
      '/privacy'
    );
    expect(screen.getByLabelText(/current password/i)).toHaveFocus();
  });

  it('asks for the password and the account email typed out before it can be submitted', async () => {
    const user = userEvent.setup();
    renderSection();
    await openDialog(user);
    const submit = screen.getByRole('button', { name: /^delete account$/i });

    expect(screen.getByLabelText(`Type ${EMAIL} to confirm`)).toBeInTheDocument();
    expect(submit).toBeDisabled();
    await user.type(screen.getByLabelText(/current password/i), 'Pass1234');
    expect(submit).toBeDisabled();
    await user.type(screen.getByLabelText(`Type ${EMAIL} to confirm`), EMAIL);
    expect(submit).toBeEnabled();
  });

  it('records the request, shows the due date and signs out on request', async () => {
    const user = userEvent.setup();
    requestDeletion.mockResolvedValue({ deletionDueAt: DUE });
    const onSignOut = renderSection();
    await openDialog(user);

    await user.type(screen.getByLabelText(/current password/i), 'Pass1234');
    await user.type(screen.getByLabelText(`Type ${EMAIL} to confirm`), EMAIL);
    await user.click(screen.getByRole('button', { name: /^delete account$/i }));

    expect(requestDeletion).toHaveBeenCalledWith('Pass1234', EMAIL);
    expect(
      await screen.findByText(new RegExp(`scheduled for deletion on ${deletionDateLabel(DUE)}`))
    ).toBeInTheDocument();
    expect(screen.getByText(/emailed you a link that cancels the deletion/)).toBeInTheDocument();
    const signOut = screen.getByRole('button', { name: /sign out/i });
    expect(signOut).toHaveFocus();
    expect(screen.queryByLabelText(/current password/i)).not.toBeInTheDocument();

    // Once recorded there is no going back to the form: Escape does nothing.
    await user.keyboard('{Escape}');
    expect(screen.getByRole('dialog')).toBeInTheDocument();

    await user.click(signOut);
    expect(onSignOut).toHaveBeenCalledOnce();
  });

  it('shows the refusal the API gives and keeps the dialog open', async () => {
    const user = userEvent.setup();
    requestDeletion.mockRejectedValue(
      new ApiError(400, 'This is the only Admin account, so it can’t be deleted.')
    );
    renderSection();
    await openDialog(user);

    await user.type(screen.getByLabelText(/current password/i), 'Pass1234');
    await user.type(screen.getByLabelText(`Type ${EMAIL} to confirm`), EMAIL);
    await user.click(screen.getByRole('button', { name: /^delete account$/i }));

    expect(await screen.findByRole('alert')).toHaveTextContent(/only Admin account/i);
    expect(screen.getByRole('button', { name: /^delete account$/i })).toBeEnabled();
  });

  it('falls back to a generic message when the failure is not an Error', async () => {
    const user = userEvent.setup();
    requestDeletion.mockRejectedValue('boom');
    renderSection();
    await openDialog(user);

    await user.type(screen.getByLabelText(/current password/i), 'Pass1234');
    await user.type(screen.getByLabelText(`Type ${EMAIL} to confirm`), EMAIL);
    await user.click(screen.getByRole('button', { name: /^delete account$/i }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Could not request deletion.');
  });

  it('shows progress and cannot be dismissed while the request is in flight', async () => {
    const user = userEvent.setup();
    requestDeletion.mockReturnValue(new Promise(() => {}));
    renderSection();
    await openDialog(user);

    await user.type(screen.getByLabelText(/current password/i), 'Pass1234');
    await user.type(screen.getByLabelText(`Type ${EMAIL} to confirm`), EMAIL);
    await user.click(screen.getByRole('button', { name: /^delete account$/i }));

    expect(screen.getByRole('button', { name: /requesting/i })).toBeDisabled();
    expect(screen.getByRole('button', { name: /keep my account/i })).toBeDisabled();
    await user.keyboard('{Escape}');
    expect(screen.getByRole('dialog')).toBeInTheDocument();
  });

  it.each([
    [
      'Keep my account',
      async (user: ReturnType<typeof userEvent.setup>) =>
        user.click(screen.getByRole('button', { name: /keep my account/i })),
    ],
    ['Escape', async (user: ReturnType<typeof userEvent.setup>) => user.keyboard('{Escape}')],
  ])('%s closes the dialog without a request and returns focus', async (_, dismiss) => {
    const user = userEvent.setup();
    renderSection();
    await openDialog(user);

    await dismiss(user);

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(screen.getByRole('button', { name: /delete account…/i })).toHaveFocus();
    expect(requestDeletion).not.toHaveBeenCalled();
  });

  it('ignores keys other than Escape', async () => {
    const user = userEvent.setup();
    renderSection();
    await openDialog(user);

    await user.keyboard('{Enter}');

    expect(screen.getByRole('dialog')).toBeInTheDocument();
  });
});
