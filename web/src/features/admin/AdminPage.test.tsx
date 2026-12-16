import { render, screen, waitFor, act } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi, describe, it, expect, beforeEach, type MockInstance } from 'vitest';
import AdminPage from './AdminPage';
import { api, ApiError } from '../../services/api';
import type {
  AdminAccountDeletionStarted,
  AdminFieldExclusion,
  AdminPendingDeletion,
  AdminUser,
  FeatureFlag,
} from '../../services/api';
import { deletionDateLabel } from '../../utils/accountDeletion';

vi.mock('../../services/api', async importOriginal => {
  const { mockApiModule } = await import('../../test/apiMock');
  return mockApiModule(importOriginal);
});

const mockUsers: AdminUser[] = [
  { userId: 'u1', email: 'alice@example.com', displayName: 'Alice', role: 'Standard' },
  { userId: 'u2', email: 'bob@example.com', displayName: 'Bob', role: 'Beta' },
];

const mockFlag: FeatureFlag = {
  id: 1,
  key: 'new.ui',
  name: 'New UI',
  description: 'A redesigned UI',
  isEnabled: true,
  minimumRole: 'Beta',
  createdAt: '2024-01-01T00:00:00Z',
  updatedAt: '2024-01-01T00:00:00Z',
};

function renderPage() {
  return render(<AdminPage />);
}

describe('AdminPage', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(api.getAdminUsers).mockResolvedValue(mockUsers);
    vi.mocked(api.getAdminFeatureFlags).mockResolvedValue([mockFlag]);
  });

  // ── Layout ──────────────────────────────────────────────────────────────────

  it('renders the Admin Panel heading', async () => {
    await act(async () => {
      renderPage();
    });
    expect(screen.getByRole('heading', { name: /admin panel/i })).toBeInTheDocument();
  });

  it('renders Users and Feature Flags tabs', async () => {
    await act(async () => {
      renderPage();
    });
    expect(screen.getByRole('button', { name: /^users$/i })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /feature flags/i })).toBeInTheDocument();
  });

  // ── Users tab ───────────────────────────────────────────────────────────────

  it('loads and displays users in the users tab', async () => {
    renderPage();
    await waitFor(() => {
      expect(screen.getByText('alice@example.com')).toBeInTheDocument();
      expect(screen.getByText('bob@example.com')).toBeInTheDocument();
    });
  });

  it('shows a Save button when the role dropdown is changed', async () => {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => screen.getByText('alice@example.com'));

    const selects = screen.getAllByRole('combobox');
    await user.selectOptions(selects[0], 'Alpha');
    expect(screen.getByRole('button', { name: /^save$/i })).toBeInTheDocument();
  });

  it('calls setAdminUserRole and removes Save button after successful save', async () => {
    const user = userEvent.setup();
    vi.mocked(api.setAdminUserRole).mockResolvedValue({
      userId: 'u1',
      email: 'alice@example.com',
      displayName: 'Alice',
      role: 'Alpha',
    });
    renderPage();
    await waitFor(() => screen.getByText('alice@example.com'));

    const selects = screen.getAllByRole('combobox');
    await user.selectOptions(selects[0], 'Alpha');
    await user.click(screen.getByRole('button', { name: /^save$/i }));

    await waitFor(() =>
      expect(vi.mocked(api.setAdminUserRole)).toHaveBeenCalledWith('u1', 'Alpha')
    );
    await waitFor(() =>
      expect(screen.queryByRole('button', { name: /^save$/i })).not.toBeInTheDocument()
    );
  });

  it('shows an error message when setAdminUserRole fails', async () => {
    const user = userEvent.setup();
    vi.mocked(api.setAdminUserRole).mockRejectedValue(new Error('Forbidden'));
    renderPage();
    await waitFor(() => screen.getByText('alice@example.com'));

    const selects = screen.getAllByRole('combobox');
    await user.selectOptions(selects[0], 'Alpha');
    await user.click(screen.getByRole('button', { name: /^save$/i }));

    await waitFor(() => expect(screen.getByText(/failed to update role/i)).toBeInTheDocument());
  });

  it('shows an error message when user load fails', async () => {
    vi.mocked(api.getAdminUsers).mockRejectedValue(new Error('Network error'));
    renderPage();
    await waitFor(() => expect(screen.getByText(/failed to load users/i)).toBeInTheDocument());
  });

  it('gives the per-user role dropdown an accessible name', async () => {
    renderPage();
    await waitFor(() => screen.getByText('alice@example.com'));

    const roleSelects = screen.getAllByRole('combobox', { name: /user role/i });
    expect(roleSelects).toHaveLength(mockUsers.length);
  });

  // ── Feature Flags tab ───────────────────────────────────────────────────────

  async function switchToFlagsTab() {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => screen.getByText('alice@example.com'));
    await user.click(screen.getByRole('button', { name: /feature flags/i }));
    return user;
  }

  it('switches to Feature Flags tab and shows existing flag', async () => {
    await switchToFlagsTab();
    await waitFor(() => expect(screen.getByText('new.ui')).toBeInTheDocument());
    expect(screen.getByText('New UI')).toBeInTheDocument();
  });

  it('shows error when flag load fails', async () => {
    vi.mocked(api.getAdminFeatureFlags).mockRejectedValue(new Error('fail'));
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => screen.getByText('alice@example.com'));
    await user.click(screen.getByRole('button', { name: /feature flags/i }));
    await waitFor(() =>
      expect(screen.getByText(/failed to load feature flags/i)).toBeInTheDocument()
    );
  });

  it('creates a new flag when the create form is submitted', async () => {
    const newFlag: FeatureFlag = {
      id: 2,
      key: 'dark.mode',
      name: 'Dark Mode',
      description: null,
      isEnabled: false,
      minimumRole: 'Standard',
      createdAt: '',
      updatedAt: '',
    };
    vi.mocked(api.createFeatureFlag).mockResolvedValue(newFlag);
    const user = await switchToFlagsTab();
    await waitFor(() => screen.getByText('new.ui'));

    const inputs = screen.getAllByRole('textbox');
    await user.type(inputs[0], 'dark.mode');
    await user.type(inputs[1], 'Dark Mode');

    await user.click(screen.getByRole('button', { name: /create flag/i }));

    await waitFor(() =>
      expect(vi.mocked(api.createFeatureFlag)).toHaveBeenCalledWith(
        expect.objectContaining({ key: 'dark.mode', name: 'Dark Mode' })
      )
    );
    await waitFor(() => expect(screen.getByText('dark.mode')).toBeInTheDocument());
  });

  it('gives the create-flag minimum role dropdown an accessible name', async () => {
    await switchToFlagsTab();
    await waitFor(() => screen.getByText('new.ui'));

    expect(screen.getByRole('combobox', { name: /minimum role/i })).toBeInTheDocument();
  });

  it('shows create form error when createFeatureFlag fails', async () => {
    vi.mocked(api.createFeatureFlag).mockRejectedValue(new Error('Key exists'));
    const user = await switchToFlagsTab();
    await waitFor(() => screen.getByText('new.ui'));

    const inputs = screen.getAllByRole('textbox');
    await user.type(inputs[0], 'new.ui');
    await user.type(inputs[1], 'New UI');
    await user.click(screen.getByRole('button', { name: /create flag/i }));

    await waitFor(() => expect(screen.getByText('Key exists')).toBeInTheDocument());
  });

  it('enters inline edit mode when Edit is clicked', async () => {
    const user = await switchToFlagsTab();
    await waitFor(() => screen.getByText('new.ui'));

    await user.click(screen.getByRole('button', { name: /^edit$/i }));
    expect(screen.getByRole('button', { name: /^save$/i })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /cancel/i })).toBeInTheDocument();
  });

  it('gives the edit-flag minimum role dropdown an accessible name', async () => {
    const user = await switchToFlagsTab();
    await waitFor(() => screen.getByText('new.ui'));

    await user.click(screen.getByRole('button', { name: /^edit$/i }));
    // The always-visible create form's minimum-role select shares the same
    // accessible name, so two "Minimum role" comboboxes are expected while editing.
    expect(screen.getAllByRole('combobox', { name: /minimum role/i })).toHaveLength(2);
  });

  it('cancels edit and restores normal row', async () => {
    const user = await switchToFlagsTab();
    await waitFor(() => screen.getByText('new.ui'));

    await user.click(screen.getByRole('button', { name: /^edit$/i }));
    await user.click(screen.getByRole('button', { name: /cancel/i }));

    expect(screen.queryByRole('button', { name: /cancel/i })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: /^edit$/i })).toBeInTheDocument();
  });

  it('saves updated flag via updateFeatureFlag', async () => {
    const updated = { ...mockFlag, name: 'Updated Name' };
    vi.mocked(api.updateFeatureFlag).mockResolvedValue(updated);
    const user = await switchToFlagsTab();
    await waitFor(() => screen.getByText('new.ui'));

    await user.click(screen.getByRole('button', { name: /^edit$/i }));
    const nameInput = screen
      .getAllByRole('textbox')
      .find(el => (el as HTMLInputElement).value === 'New UI')!;
    await user.clear(nameInput);
    await user.type(nameInput, 'Updated Name');

    await user.click(screen.getByRole('button', { name: /^save$/i }));
    await waitFor(() =>
      expect(vi.mocked(api.updateFeatureFlag)).toHaveBeenCalledWith(
        1,
        expect.objectContaining({ name: 'Updated Name' })
      )
    );
    await waitFor(() => expect(screen.getByText('Updated Name')).toBeInTheDocument());
  });

  it('deletes a flag when Delete is clicked and confirmed', async () => {
    vi.mocked(api.deleteFeatureFlag).mockResolvedValue();
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const user = await switchToFlagsTab();
    await waitFor(() => screen.getByText('new.ui'));

    await user.click(screen.getByRole('button', { name: /^delete$/i }));
    await waitFor(() => expect(vi.mocked(api.deleteFeatureFlag)).toHaveBeenCalledWith(1));
    await waitFor(() => expect(screen.queryByText('new.ui')).not.toBeInTheDocument());
  });

  it('does not delete when confirm returns false', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(false);
    const user = await switchToFlagsTab();
    await waitFor(() => screen.getByText('new.ui'));

    await user.click(screen.getByRole('button', { name: /^delete$/i }));
    expect(vi.mocked(api.deleteFeatureFlag)).not.toHaveBeenCalled();
    expect(screen.getByText('new.ui')).toBeInTheDocument();
  });
});

// ── Account deletion (#635) ─────────────────────────────────────────────────

describe('AdminPage account deletion', () => {
  const selfService: AdminPendingDeletion = {
    requestId: 'r1',
    userId: 'u3',
    email: 'carol@example.com',
    displayName: 'Carol',
    requestedAt: '2026-12-01T12:00:00Z',
    dueAt: '2026-12-08T12:00:00Z',
    source: 'selfService',
    requestedByAdminEmail: null,
    reason: null,
    startedAt: '2026-12-08T12:30:00Z',
    stuckAt: '2026-12-08T12:30:00Z',
    stuckCause: 'AccountDeletionCleanup.JournalUnavailable',
  };
  const byAdmin: AdminPendingDeletion = {
    requestId: 'r2',
    userId: 'u4',
    email: 'dave@example.com',
    displayName: 'Dave',
    requestedAt: '2026-12-02T12:00:00Z',
    dueAt: '2026-12-09T12:00:00Z',
    source: 'admin',
    requestedByAdminEmail: 'operator@example.com',
    reason: 'Emailed from the account address.',
    startedAt: null,
    stuckAt: null,
    stuckCause: null,
  };

  let requestDeletion: MockInstance<typeof api.requestAdminUserDeletion>;
  let getPending: MockInstance<typeof api.getAdminPendingDeletions>;

  beforeEach(() => {
    vi.resetAllMocks();
    vi.spyOn(api, 'getAdminUsers').mockResolvedValue(mockUsers);
    requestDeletion = vi.spyOn(api, 'requestAdminUserDeletion');
    getPending = vi
      .spyOn(api, 'getAdminPendingDeletions')
      .mockResolvedValue([selfService, byAdmin]);
  });

  const started = (alreadyPending: boolean): AdminAccountDeletionStarted => ({
    deletionDueAt: '2026-12-14T12:00:00Z',
    alreadyPending,
  });

  async function openDeletionFor(email: string) {
    const user = userEvent.setup();
    render(<AdminPage />);
    await waitFor(() => screen.getByText(email));
    await user.click(screen.getByRole('button', { name: `Delete account for ${email}` }));
    return user;
  }

  it('starts a deletion for the named User with the typed reason and says when it is due', async () => {
    requestDeletion.mockResolvedValue(started(false));
    const user = await openDeletionFor('alice@example.com');

    await user.type(
      screen.getByRole('textbox', { name: /reason/i }),
      '  Asked by email on 7 December.  '
    );
    await user.click(screen.getByRole('button', { name: /start deletion/i }));

    // Sent trimmed, as the server records it.
    expect(requestDeletion).toHaveBeenCalledWith('u1', 'Asked by email on 7 December.');
    expect(await screen.findByRole('status')).toHaveTextContent(
      `alice@example.com is scheduled for deletion on ${deletionDateLabel('2026-12-14T12:00:00Z')}`
    );
    expect(screen.getByRole('status')).toHaveTextContent(/emailed a link that cancels it/);
    expect(screen.queryByRole('textbox', { name: /reason/i })).not.toBeInTheDocument();
  });

  it('says so, and claims no email, when the account was already pending', async () => {
    requestDeletion.mockResolvedValue(started(true));
    const user = await openDeletionFor('alice@example.com');

    await user.type(screen.getByRole('textbox', { name: /reason/i }), 'Asked again.');
    await user.click(screen.getByRole('button', { name: /start deletion/i }));

    const status = await screen.findByRole('status');
    expect(status).toHaveTextContent(
      `alice@example.com was already scheduled for deletion on ${deletionDateLabel('2026-12-14T12:00:00Z')}`
    );
    expect(status).toHaveTextContent(/no new email was sent/);
    expect(status).not.toHaveTextContent(/have been emailed/);
  });

  it('will not start a deletion until a reason is typed', async () => {
    const user = await openDeletionFor('alice@example.com');

    expect(screen.getByRole('button', { name: /start deletion/i })).toBeDisabled();
    await user.type(screen.getByRole('textbox', { name: /reason/i }), '   ');
    expect(screen.getByRole('button', { name: /start deletion/i })).toBeDisabled();
    expect(requestDeletion).not.toHaveBeenCalled();
  });

  it("shows the server's refusal and keeps the form open", async () => {
    requestDeletion.mockRejectedValue(
      new ApiError(400, "This is the only Admin account, so it can't be deleted.")
    );
    const user = await openDeletionFor('bob@example.com');

    await user.type(screen.getByRole('textbox', { name: /reason/i }), 'Asked to leave.');
    await user.click(screen.getByRole('button', { name: /start deletion/i }));

    expect(await screen.findByRole('alert')).toHaveTextContent(/only Admin account/);
    expect(screen.getByRole('textbox', { name: /reason/i })).toHaveValue('Asked to leave.');
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('closes the form without asking anything when cancelled', async () => {
    const user = await openDeletionFor('alice@example.com');

    await user.click(screen.getByRole('button', { name: /^cancel$/i }));

    expect(screen.queryByRole('textbox', { name: /reason/i })).not.toBeInTheDocument();
    expect(requestDeletion).not.toHaveBeenCalled();
  });

  async function openPendingTab() {
    const user = userEvent.setup();
    render(<AdminPage />);
    await waitFor(() => screen.getByText('alice@example.com'));
    await user.click(screen.getByRole('button', { name: /pending deletions/i }));
  }

  it('lists each pending deletion with its due date, source and state', async () => {
    await openPendingTab();

    const carol = (await screen.findByText('carol@example.com')).closest('tr')!;
    expect(carol).toHaveTextContent(deletionDateLabel('2026-12-08T12:00:00Z'));
    expect(carol).toHaveTextContent('Self-service');
    expect(carol).toHaveTextContent(/under way since/i);
    expect(carol).toHaveTextContent(/stuck since/i);
    expect(carol).toHaveTextContent('AccountDeletionCleanup.JournalUnavailable');

    const dave = screen.getByText('dave@example.com').closest('tr')!;
    expect(dave).toHaveTextContent(deletionDateLabel('2026-12-09T12:00:00Z'));
    expect(dave).toHaveTextContent('Admin (operator@example.com)');
    expect(dave).toHaveTextContent('Emailed from the account address.');
    expect(dave).toHaveTextContent(/cancellable/i);
    expect(dave).not.toHaveTextContent(/stuck/i);
  });

  it('names the Admin as gone when their account has since been removed', async () => {
    getPending.mockResolvedValue([{ ...byAdmin, requestedByAdminEmail: null }]);
    await openPendingTab();

    expect((await screen.findByText('dave@example.com')).closest('tr')!).toHaveTextContent(
      'Admin (account removed)'
    );
  });

  it('says when no account is pending deletion', async () => {
    getPending.mockResolvedValue([]);
    await openPendingTab();

    expect(await screen.findByText(/no accounts are pending deletion/i)).toBeInTheDocument();
  });

  it("shows the server's message when the pending deletions could not be loaded", async () => {
    getPending.mockRejectedValue(new ApiError(503, 'The list is unavailable right now.'));
    await openPendingTab();

    expect(await screen.findByText('The list is unavailable right now.')).toBeInTheDocument();
  });

  it('passes an abort signal so leaving the tab cancels the read', async () => {
    await openPendingTab();

    expect(getPending).toHaveBeenCalledWith(expect.any(AbortSignal));
  });
});

describe('AdminPage Field Exclusions', () => {
  const entry: AdminFieldExclusion = {
    id: 'e1',
    customerId: 123456,
    requestedAt: '2026-12-10T05:00:00Z',
    appliedAt: '2026-12-11T09:30:00Z',
    appliedByAdminEmail: 'operator@example.com',
    note: 'Asked by email on 10 December.',
  };

  let apply: MockInstance<typeof api.applyFieldExclusion>;
  let getExclusions: MockInstance<typeof api.getFieldExclusions>;

  beforeEach(() => {
    vi.resetAllMocks();
    vi.spyOn(api, 'getAdminUsers').mockResolvedValue(mockUsers);
    apply = vi.spyOn(api, 'applyFieldExclusion');
    getExclusions = vi.spyOn(api, 'getFieldExclusions').mockResolvedValue([entry]);
  });

  async function openExclusionsTab() {
    const user = userEvent.setup();
    render(<AdminPage />);
    await waitFor(() => screen.getByText('alice@example.com'));
    await user.click(screen.getByRole('button', { name: /field exclusions/i }));
    return user;
  }

  async function fillForm(
    user: ReturnType<typeof userEvent.setup>,
    customerId: string,
    date: string,
    note: string
  ) {
    await user.type(await screen.findByRole('spinbutton', { name: /customer id/i }), customerId);
    const dateInput = screen.getByLabelText(/request date/i);
    await user.clear(dateInput);
    await user.type(dateInput, date);
    await user.type(screen.getByRole('textbox', { name: /note/i }), note);
  }

  it('applies an exclusion with the Customer ID, request date and trimmed note, then lists it again', async () => {
    apply.mockResolvedValue({ id: 'e2', appliedAt: '2026-12-15T10:00:00Z', alreadyApplied: false });
    const user = await openExclusionsTab();
    await screen.findByText('123456');

    await fillForm(user, '654321', '2026-12-12', '  Asked by email.  ');
    await user.click(screen.getByRole('button', { name: /apply exclusion/i }));

    // The request date is the start of that day where the Admin is, and the note goes trimmed.
    expect(apply).toHaveBeenCalledWith({
      customerId: 654321,
      requestedAt: new Date(2026, 11, 12).toISOString(),
      note: 'Asked by email.',
    });
    expect(await screen.findByRole('status')).toHaveTextContent(
      'Customer ID 654321 is now left out of every Field.'
    );
    await waitFor(() => expect(getExclusions).toHaveBeenCalledTimes(2));
    expect(screen.getByRole('spinbutton', { name: /customer id/i })).toHaveValue(null);
  });

  it('says nothing changed when the Driver was already excluded', async () => {
    apply.mockResolvedValue({ id: 'e1', appliedAt: entry.appliedAt, alreadyApplied: true });
    const user = await openExclusionsTab();

    await fillForm(user, '123456', '2026-12-12', 'Asked again.');
    await user.click(screen.getByRole('button', { name: /apply exclusion/i }));

    const status = await screen.findByRole('status');
    expect(status).toHaveTextContent(
      `Customer ID 123456 was already excluded on ${deletionDateLabel(entry.appliedAt)}. Nothing was changed.`
    );
    expect(status).not.toHaveTextContent(/is now left out/);
  });

  it('will not apply until a Customer ID and a note are given', async () => {
    const user = await openExclusionsTab();
    const submit = await screen.findByRole('button', { name: /apply exclusion/i });

    expect(submit).toBeDisabled();
    await user.type(screen.getByRole('spinbutton', { name: /customer id/i }), '654321');
    expect(submit).toBeDisabled();
    await user.type(screen.getByRole('textbox', { name: /note/i }), '   ');
    expect(submit).toBeDisabled();
    await user.type(screen.getByRole('textbox', { name: /note/i }), 'Asked.');
    expect(submit).toBeEnabled();

    // A Customer ID past the largest iRacing issues (2³¹ − 1) is refused before it reaches the server.
    const customerId = screen.getByRole('spinbutton', { name: /customer id/i });
    await user.clear(customerId);
    await user.type(customerId, '2147483648');
    expect(submit).toBeDisabled();
    expect(apply).not.toHaveBeenCalled();
  });

  it("shows the server's refusal and keeps what was typed", async () => {
    apply.mockRejectedValue(new ApiError(400, "The request date can't be in the future."));
    const user = await openExclusionsTab();

    await fillForm(user, '654321', '2026-12-12', 'Asked.');
    await user.click(screen.getByRole('button', { name: /apply exclusion/i }));

    expect(await screen.findByRole('alert')).toHaveTextContent(/can't be in the future/);
    expect(screen.getByRole('spinbutton', { name: /customer id/i })).toHaveValue(654321);
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('lists each exclusion with its Customer ID, dates, Admin and note', async () => {
    getExclusions.mockResolvedValue([
      entry,
      { ...entry, id: 'e3', customerId: 777, appliedByAdminEmail: null },
    ]);
    await openExclusionsTab();

    const row = (await screen.findByText('123456')).closest('tr')!;
    expect(row).toHaveTextContent(deletionDateLabel(entry.requestedAt));
    expect(row).toHaveTextContent(deletionDateLabel(entry.appliedAt));
    expect(row).toHaveTextContent('operator@example.com');
    expect(row).toHaveTextContent('Asked by email on 10 December.');
    expect(screen.getByText('777').closest('tr')!).toHaveTextContent('Admin account removed');
  });

  it('says when no Driver is excluded', async () => {
    getExclusions.mockResolvedValue([]);
    await openExclusionsTab();

    expect(await screen.findByText(/no drivers are excluded/i)).toBeInTheDocument();
  });

  it("shows the server's message when the exclusions could not be loaded", async () => {
    getExclusions.mockRejectedValue(new ApiError(503, 'The list is unavailable right now.'));
    await openExclusionsTab();

    expect(await screen.findByText('The list is unavailable right now.')).toBeInTheDocument();
  });
});
