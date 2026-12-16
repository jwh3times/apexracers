import { Fragment, useEffect, useState } from 'react';
import { api } from '../../services/api';
import type {
  AdminAccountDeletionStarted,
  AdminPendingDeletion,
  AdminUser,
  FeatureFlag,
} from '../../services/api';
import ResourceView from '../../components/ResourceView';
import LoadingIndicator from '../../components/LoadingIndicator';
import { useResource } from '../../hooks/useResource';
import { DELETION_GRACE_DAYS, deletionDateLabel } from '../../utils/accountDeletion';

const ROLES = ['Standard', 'Beta', 'Alpha', 'Admin'] as const;
type Role = (typeof ROLES)[number];

// ── Users tab ─────────────────────────────────────────────────────────────────

function UsersTab() {
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [loading, setLoading] = useState(true);
  const [pendingRoles, setPendingRoles] = useState<Record<string, Role>>({});
  const [saving, setSaving] = useState<Set<string>>(new Set());
  const [error, setError] = useState<string | null>(null);
  const [deletingFor, setDeletingFor] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    api
      .getAdminUsers()
      .then(rows => {
        if (active) setUsers(rows);
      })
      .catch(() => {
        if (active) setError('Failed to load users.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  function handleRoleChange(userId: string, role: Role) {
    setPendingRoles(prev => ({ ...prev, [userId]: role }));
  }

  async function saveRole(user: AdminUser) {
    const newRole = pendingRoles[user.userId];
    if (!newRole || newRole === user.role) return;

    setSaving(prev => new Set(prev).add(user.userId));
    try {
      const updated = await api.setAdminUserRole(user.userId, newRole);
      setUsers(prev => prev.map(u => (u.userId === user.userId ? updated : u)));
      setPendingRoles(prev => {
        const next = { ...prev };
        delete next[user.userId];
        return next;
      });
    } catch {
      setError(`Failed to update role for ${user.email}.`);
    } finally {
      setSaving(prev => {
        const next = new Set(prev);
        next.delete(user.userId);
        return next;
      });
    }
  }

  if (loading)
    return (
      <LoadingIndicator
        label="Loading users…"
        className="font-body-sm text-body-sm text-on-surface-variant"
      />
    );

  return (
    <div className="glass-panel rounded-xl overflow-hidden border border-line-2">
      {error && <p className="px-6 py-3 text-error font-body-sm text-body-sm">{error}</p>}
      {notice && (
        <output className="block px-6 py-3 text-on-surface font-body-sm text-body-sm">
          {notice}
        </output>
      )}
      <div className="overflow-x-auto">
        <table className="w-full text-left border-collapse">
          <thead>
            <tr className="bg-surface-container/50 border-b border-line-2">
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">EMAIL</th>
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                DISPLAY NAME
              </th>
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">ROLE</th>
              <th
                className="p-4 font-label-caps text-label-caps text-on-surface-variant"
                aria-label="Actions"
              />
            </tr>
          </thead>
          <tbody>
            {users.map(user => {
              const isAdmin = user.role === 'Admin';
              const pending = pendingRoles[user.userId];
              const effectiveRole = pending ?? user.role;
              const isDirty = !isAdmin && pending !== undefined && pending !== user.role;
              const isSaving = saving.has(user.userId);
              return (
                <Fragment key={user.userId}>
                  <tr className="border-b border-surface-container-high hover:bg-surface-container-highest transition-colors last:border-b-0">
                    <td className="p-4 font-body-sm text-body-sm text-on-surface">{user.email}</td>
                    <td className="p-4 font-body-sm text-body-sm text-on-surface-variant">
                      {user.displayName}
                    </td>
                    <td className="p-4">
                      {isAdmin ? (
                        <span
                          className="font-body-sm text-body-sm text-on-surface-variant px-3 py-1.5 inline-block"
                          title="Managed via Key Vault"
                        >
                          Admin
                        </span>
                      ) : (
                        <select
                          value={effectiveRole}
                          onChange={e => handleRoleChange(user.userId, e.target.value as Role)}
                          aria-label="User role"
                          className="min-w-28 bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-1.5 focus:outline-none focus:border-primary-fixed-dim transition-colors"
                        >
                          {ROLES.filter(r => r !== 'Admin').map(r => (
                            <option key={r} value={r}>
                              {r}
                            </option>
                          ))}
                        </select>
                      )}
                    </td>
                    <td className="p-4">
                      <div className="flex gap-3 items-center">
                        {isDirty && (
                          <button
                            onClick={() => saveRole(user)}
                            disabled={isSaving}
                            className="bg-primary-fixed-dim text-on-primary-fixed-variant px-3 py-1.5 rounded font-body-sm text-body-sm hover:opacity-90 transition-opacity disabled:opacity-50"
                          >
                            {isSaving ? 'Saving…' : 'Save'}
                          </button>
                        )}
                        <button
                          type="button"
                          onClick={() => {
                            setNotice(null);
                            setDeletingFor(user.userId);
                          }}
                          aria-label={`Delete account for ${user.email}`}
                          aria-expanded={deletingFor === user.userId}
                          className="font-body-sm text-body-sm text-on-surface-variant hover:text-error transition-colors whitespace-nowrap"
                        >
                          Delete account
                        </button>
                      </div>
                    </td>
                  </tr>
                  {deletingFor === user.userId && (
                    <tr className="border-b border-surface-container-high bg-surface-container/30">
                      <td className="p-4" colSpan={4}>
                        <StartDeletionForm
                          user={user}
                          onClose={() => setDeletingFor(null)}
                          onStarted={started => {
                            setDeletingFor(null);
                            const due = deletionDateLabel(started.deletionDueAt);
                            setNotice(
                              started.alreadyPending
                                ? `${user.email} was already scheduled for deletion on ${due}. Nothing was changed, and no new email was sent.`
                                : `${user.email} is scheduled for deletion on ${due}. They have been emailed a link that cancels it.`
                            );
                          }}
                        />
                      </td>
                    </tr>
                  )}
                </Fragment>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}

// ── Account deletion (#635) ───────────────────────────────────────────────────

interface StartDeletionFormProps {
  user: AdminUser;
  onClose: () => void;
  onStarted: (started: AdminAccountDeletionStarted) => void;
}

/** Starts a deletion for a User who asked by email from the account's address. */
function StartDeletionForm({ user, onClose, onStarted }: StartDeletionFormProps) {
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const reasonId = `deletion-reason-${user.userId}`;
  const helpId = `deletion-help-${user.userId}`;

  async function submit(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      onStarted(await api.requestAdminUserDeletion(user.userId, reason.trim()));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not start the deletion.');
      setBusy(false);
    }
  }

  return (
    <form onSubmit={submit} className="flex flex-col gap-3 max-w-2xl">
      <p id={helpId} className="font-body-sm text-body-sm text-on-surface-variant">
        Only for a User who asked by email from {user.email}. Their account enters Pending Deletion
        straight away and every session is signed out. They are emailed the same link a self-service
        request sends, and can cancel for {DELETION_GRACE_DAYS} days.
      </p>
      <label htmlFor={reasonId} className="font-label-caps text-label-caps text-on-surface-variant">
        REASON
      </label>
      <textarea
        id={reasonId}
        aria-describedby={helpId}
        required
        maxLength={500}
        rows={2}
        value={reason}
        onChange={e => setReason(e.target.value)}
        className="bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-2 focus:outline-none focus:border-primary-fixed-dim transition-colors"
      />
      {error && (
        <p role="alert" className="text-error font-body-sm text-body-sm">
          {error}
        </p>
      )}
      <div className="flex gap-2">
        <button
          type="submit"
          disabled={busy || reason.trim() === ''}
          className="bg-error text-on-error px-3 py-1.5 rounded font-body-sm text-body-sm hover:opacity-90 transition-opacity disabled:opacity-50"
        >
          {busy ? 'Starting…' : 'Start deletion'}
        </button>
        <button
          type="button"
          onClick={onClose}
          className="px-3 py-1.5 rounded font-body-sm text-body-sm text-on-surface-variant hover:text-on-surface transition-colors"
        >
          Cancel
        </button>
      </div>
    </form>
  );
}

function deletionSourceLabel(entry: AdminPendingDeletion): string {
  if (entry.source === 'selfService') return 'Self-service';
  return `Admin (${entry.requestedByAdminEmail ?? 'account removed'})`;
}

function PendingDeletionsTab() {
  const resource = useResource(signal => api.getAdminPendingDeletions(signal), [], {
    fallbackMessage: 'Failed to load pending deletions.',
  });

  if (resource.status !== 'ok') return <ResourceView resource={resource} />;
  const entries = resource.data;
  if (entries.length === 0)
    return (
      <p className="font-body-sm text-body-sm text-on-surface-variant">
        No accounts are pending deletion.
      </p>
    );

  return (
    <div className="glass-panel rounded-xl overflow-hidden border border-line-2">
      <div className="overflow-x-auto">
        <table className="w-full text-left border-collapse">
          <thead>
            <tr className="bg-surface-container/50 border-b border-line-2">
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                ACCOUNT
              </th>
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">DUE</th>
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                SOURCE
              </th>
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">STATE</th>
            </tr>
          </thead>
          <tbody>
            {entries.map(entry => (
              <tr
                key={entry.requestId}
                className="border-b border-surface-container-high last:border-b-0 align-top"
              >
                <td className="p-4">
                  <p className="font-body-sm text-body-sm text-on-surface">{entry.email}</p>
                  <p className="font-body-sm text-[12px] text-on-surface-variant mt-0.5">
                    {entry.displayName}
                  </p>
                </td>
                <td className="p-4 font-body-sm text-body-sm text-on-surface">
                  {deletionDateLabel(entry.dueAt)}
                </td>
                <td className="p-4">
                  <p className="font-body-sm text-body-sm text-on-surface">
                    {deletionSourceLabel(entry)}
                  </p>
                  {entry.reason && (
                    <p className="font-body-sm text-[12px] text-on-surface-variant mt-0.5">
                      {entry.reason}
                    </p>
                  )}
                </td>
                <td className="p-4 font-body-sm text-body-sm">
                  <p className="text-on-surface">
                    {entry.startedAt
                      ? `Under way since ${deletionDateLabel(entry.startedAt)}; can no longer be cancelled`
                      : 'Waiting; cancellable by the User'}
                  </p>
                  {entry.stuckAt && (
                    <p className="text-error mt-0.5">
                      Stuck since {deletionDateLabel(entry.stuckAt)}: {entry.stuckCause}
                    </p>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

// ── Field Exclusion (#636) ────────────────────────────────────────────────────

/** Today's date where the Admin is, as a date input's `YYYY-MM-DD` value. */
function todayInputValue(): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}

/** The start of a date input's day where the Admin is, as an ISO-8601 time. */
function startOfDayIso(value: string): string {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(year, month - 1, day).toISOString();
}

const INPUT_CLASS =
  'bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-2 focus:outline-none focus:border-primary-fixed-dim transition-colors';
const LABEL_CLASS = 'font-label-caps text-label-caps text-on-surface-variant';

/** The largest Customer ID iRacing issues, which the server also enforces. */
const MAX_CUSTOMER_ID = 2_147_483_647;

/** Applies a Field Exclusion for a Driver who asked by email. */
function ApplyExclusionForm({ onApplied }: { onApplied: (message: string) => void }) {
  const [customerId, setCustomerId] = useState('');
  const [requestedOn, setRequestedOn] = useState(todayInputValue);
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const id = Number(customerId);
  const valid =
    Number.isInteger(id) &&
    id > 0 &&
    id <= MAX_CUSTOMER_ID &&
    requestedOn !== '' &&
    note.trim() !== '';

  async function submit(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const applied = await api.applyFieldExclusion({
        customerId: id,
        requestedAt: startOfDayIso(requestedOn),
        note: note.trim(),
      });
      setCustomerId('');
      setNote('');
      onApplied(
        applied.alreadyApplied
          ? `Customer ID ${id} was already excluded on ${deletionDateLabel(applied.appliedAt)}. Nothing was changed.`
          : `Customer ID ${id} is now left out of every Field.`
      );
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not apply the exclusion.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="glass-panel rounded-xl border border-line-2 p-6">
      <h3 className="font-headline-sm text-headline-sm text-on-surface mb-2">Apply an exclusion</h3>
      <p
        id="field-exclusion-help"
        className="font-body-sm text-body-sm text-on-surface-variant mb-4 max-w-3xl"
      >
        Only for a Driver who asked by email to be left out. From the next read, their Race Laps
        leave every Field, past races included. Their stored results and the values iRacing awards
        are kept. An exclusion can&apos;t be lifted here.
      </p>
      <form
        onSubmit={submit}
        aria-describedby="field-exclusion-help"
        className="grid grid-cols-1 md:grid-cols-3 gap-4"
      >
        <div className="flex flex-col gap-1">
          <label htmlFor="field-exclusion-customer" className={LABEL_CLASS}>
            CUSTOMER ID
          </label>
          <input
            id="field-exclusion-customer"
            type="number"
            min={1}
            max={MAX_CUSTOMER_ID}
            step={1}
            inputMode="numeric"
            required
            value={customerId}
            onChange={e => setCustomerId(e.target.value)}
            className={INPUT_CLASS}
          />
        </div>
        <div className="flex flex-col gap-1">
          <label htmlFor="field-exclusion-date" className={LABEL_CLASS}>
            REQUEST DATE
          </label>
          <input
            id="field-exclusion-date"
            type="date"
            required
            max={todayInputValue()}
            value={requestedOn}
            onChange={e => setRequestedOn(e.target.value)}
            className={INPUT_CLASS}
          />
        </div>
        <div className="flex flex-col gap-1 md:col-span-3">
          <label htmlFor="field-exclusion-note" className={LABEL_CLASS}>
            NOTE
          </label>
          <textarea
            id="field-exclusion-note"
            required
            maxLength={500}
            rows={2}
            value={note}
            onChange={e => setNote(e.target.value)}
            className={INPUT_CLASS}
          />
        </div>
        {error && (
          <p role="alert" className="md:col-span-3 text-error font-body-sm text-body-sm">
            {error}
          </p>
        )}
        <div className="md:col-span-3">
          <button
            type="submit"
            disabled={busy || !valid}
            className="bg-primary-fixed-dim text-on-primary-fixed-variant px-4 py-2 rounded font-body-sm text-body-sm hover:opacity-90 transition-opacity disabled:opacity-50"
          >
            {busy ? 'Applying…' : 'Apply exclusion'}
          </button>
        </div>
      </form>
    </div>
  );
}

function FieldExclusionsList({ reloadKey }: { reloadKey: number }) {
  const resource = useResource(signal => api.getFieldExclusions(signal), [reloadKey], {
    fallbackMessage: 'Failed to load Field Exclusions.',
  });

  if (resource.status !== 'ok') return <ResourceView resource={resource} />;
  const entries = resource.data;
  if (entries.length === 0)
    return (
      <p className="font-body-sm text-body-sm text-on-surface-variant">No Drivers are excluded.</p>
    );

  return (
    <div className="glass-panel rounded-xl overflow-hidden border border-line-2">
      <div className="overflow-x-auto">
        <table className="w-full text-left border-collapse">
          <thead>
            <tr className="bg-surface-container/50 border-b border-line-2">
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                CUSTOMER ID
              </th>
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                REQUESTED
              </th>
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                APPLIED
              </th>
              <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">NOTE</th>
            </tr>
          </thead>
          <tbody>
            {entries.map(entry => (
              <tr
                key={entry.id}
                className="border-b border-surface-container-high last:border-b-0 align-top"
              >
                <td className="p-4 font-body-sm text-body-sm text-on-surface font-mono">
                  {entry.customerId}
                </td>
                <td className="p-4 font-body-sm text-body-sm text-on-surface">
                  {deletionDateLabel(entry.requestedAt)}
                </td>
                <td className="p-4">
                  <p className="font-body-sm text-body-sm text-on-surface">
                    {deletionDateLabel(entry.appliedAt)}
                  </p>
                  <p className="font-body-sm text-[12px] text-on-surface-variant mt-0.5">
                    {entry.appliedByAdminEmail ?? 'Admin account removed'}
                  </p>
                </td>
                <td className="p-4 font-body-sm text-body-sm text-on-surface-variant">
                  {entry.note}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

function FieldExclusionsTab() {
  const [reloadKey, setReloadKey] = useState(0);
  const [notice, setNotice] = useState<string | null>(null);

  return (
    <div className="flex flex-col gap-6">
      <ApplyExclusionForm
        onApplied={message => {
          setNotice(message);
          setReloadKey(k => k + 1);
        }}
      />
      {notice && (
        <output className="block text-on-surface font-body-sm text-body-sm">{notice}</output>
      )}
      <FieldExclusionsList reloadKey={reloadKey} />
    </div>
  );
}

// ── Feature flags tab ─────────────────────────────────────────────────────────

const BLANK_FLAG = {
  key: '',
  name: '',
  description: '',
  isEnabled: true,
  minimumRole: 'Standard' as Role,
};

function FlagsTab() {
  const [flags, setFlags] = useState<FeatureFlag[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [createForm, setCreateForm] = useState({ ...BLANK_FLAG });
  const [creating, setCreating] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [editForm, setEditForm] = useState({
    name: '',
    description: '',
    isEnabled: true,
    minimumRole: 'Standard' as Role,
  });
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    let active = true;
    api
      .getAdminFeatureFlags()
      .then(rows => {
        if (active) setFlags(rows);
      })
      .catch(() => {
        if (active) setError('Failed to load feature flags.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault();
    setCreating(true);
    setError(null);
    try {
      const created = await api.createFeatureFlag({
        ...createForm,
        description: createForm.description || null,
      });
      setFlags(prev => [...prev, created]);
      setCreateForm({ ...BLANK_FLAG });
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create flag.');
    } finally {
      setCreating(false);
    }
  }

  function startEdit(flag: FeatureFlag) {
    setEditingId(flag.id);
    setEditForm({
      name: flag.name,
      description: flag.description ?? '',
      isEnabled: flag.isEnabled,
      minimumRole: flag.minimumRole as Role,
    });
  }

  async function handleUpdate(e: React.FormEvent) {
    e.preventDefault();
    if (editingId === null) return;
    setSaving(true);
    setError(null);
    try {
      const updated = await api.updateFeatureFlag(editingId, {
        ...editForm,
        description: editForm.description || null,
      });
      setFlags(prev => prev.map(f => (f.id === editingId ? updated : f)));
      setEditingId(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update flag.');
    } finally {
      setSaving(false);
    }
  }

  async function handleDelete(id: number) {
    if (!confirm('Delete this feature flag?')) return;
    try {
      await api.deleteFeatureFlag(id);
      setFlags(prev => prev.filter(f => f.id !== id));
    } catch {
      setError('Failed to delete flag.');
    }
  }

  if (loading)
    return (
      <LoadingIndicator
        label="Loading flags…"
        className="font-body-sm text-body-sm text-on-surface-variant"
      />
    );

  return (
    <div className="flex flex-col gap-6">
      {error && <p className="text-error font-body-sm text-body-sm">{error}</p>}

      {/* Create form */}
      <div className="glass-panel rounded-xl border border-line-2 p-6">
        <h3 className="font-headline-sm text-headline-sm text-on-surface mb-4">Create Flag</h3>
        <form onSubmit={handleCreate} className="grid grid-cols-1 md:grid-cols-3 gap-4">
          <input
            required
            placeholder="flag.key"
            value={createForm.key}
            onChange={e => setCreateForm(p => ({ ...p, key: e.target.value }))}
            className="bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-2 focus:outline-none focus:border-primary-fixed-dim transition-colors"
          />
          <input
            required
            placeholder="Display name"
            value={createForm.name}
            onChange={e => setCreateForm(p => ({ ...p, name: e.target.value }))}
            className="bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-2 focus:outline-none focus:border-primary-fixed-dim transition-colors"
          />
          <input
            placeholder="Description (optional)"
            value={createForm.description}
            onChange={e => setCreateForm(p => ({ ...p, description: e.target.value }))}
            className="bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-2 focus:outline-none focus:border-primary-fixed-dim transition-colors"
          />
          <div className="flex items-center gap-3">
            <select
              value={createForm.minimumRole}
              onChange={e => setCreateForm(p => ({ ...p, minimumRole: e.target.value as Role }))}
              aria-label="Minimum role"
              className="w-36 bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-2 focus:outline-none focus:border-primary-fixed-dim transition-colors"
            >
              {ROLES.map(r => (
                <option key={r} value={r}>
                  {r}+
                </option>
              ))}
            </select>
            <label className="flex items-center gap-2 font-body-sm text-body-sm text-on-surface-variant cursor-pointer">
              <input
                type="checkbox"
                checked={createForm.isEnabled}
                onChange={e => setCreateForm(p => ({ ...p, isEnabled: e.target.checked }))}
                className="w-4 h-4"
              />
              Enabled
            </label>
          </div>
          <div className="md:col-span-2">
            <button
              type="submit"
              disabled={creating}
              className="bg-primary-fixed-dim text-on-primary-fixed-variant px-4 py-2 rounded font-body-sm text-body-sm hover:opacity-90 transition-opacity disabled:opacity-50"
            >
              {creating ? 'Creating…' : 'Create Flag'}
            </button>
          </div>
        </form>
      </div>

      {/* Flags list */}
      {flags.length === 0 ? (
        <p className="font-body-sm text-body-sm text-on-surface-variant">No feature flags yet.</p>
      ) : (
        <div className="glass-panel rounded-xl overflow-hidden border border-line-2">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="bg-surface-container/50 border-b border-line-2">
                  <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                    KEY
                  </th>
                  <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                    NAME / DESCRIPTION
                  </th>
                  <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                    MIN ROLE
                  </th>
                  <th className="p-4 font-label-caps text-label-caps text-on-surface-variant">
                    ENABLED
                  </th>
                  <th
                    className="p-4 font-label-caps text-label-caps text-on-surface-variant"
                    aria-label="Actions"
                  />
                </tr>
              </thead>
              <tbody>
                {flags.map(flag =>
                  editingId === flag.id ? (
                    <tr
                      key={flag.id}
                      className="border-b border-surface-container-high bg-surface-container/30"
                    >
                      <td className="p-4 font-body-sm text-body-sm text-on-surface-variant">
                        {flag.key}
                      </td>
                      <td className="p-4" colSpan={2}>
                        <form
                          onSubmit={handleUpdate}
                          id={`edit-${flag.id}`}
                          className="flex flex-wrap gap-2"
                        >
                          <input
                            required
                            value={editForm.name}
                            onChange={e => setEditForm(p => ({ ...p, name: e.target.value }))}
                            className="bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-1.5 focus:outline-none focus:border-primary-fixed-dim transition-colors w-40"
                          />
                          <input
                            value={editForm.description}
                            onChange={e =>
                              setEditForm(p => ({ ...p, description: e.target.value }))
                            }
                            placeholder="Description"
                            className="bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-1.5 focus:outline-none focus:border-primary-fixed-dim transition-colors flex-1"
                          />
                          <select
                            value={editForm.minimumRole}
                            onChange={e =>
                              setEditForm(p => ({ ...p, minimumRole: e.target.value as Role }))
                            }
                            aria-label="Minimum role"
                            className="w-36 bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-1.5 focus:outline-none focus:border-primary-fixed-dim transition-colors"
                          >
                            {ROLES.map(r => (
                              <option key={r} value={r}>
                                {r}+
                              </option>
                            ))}
                          </select>
                        </form>
                      </td>
                      <td className="p-4">
                        <label className="flex items-center gap-2 font-body-sm text-body-sm text-on-surface-variant cursor-pointer">
                          <input
                            type="checkbox"
                            form={`edit-${flag.id}`}
                            checked={editForm.isEnabled}
                            onChange={e =>
                              setEditForm(p => ({ ...p, isEnabled: e.target.checked }))
                            }
                            className="w-4 h-4"
                          />
                          Enabled
                        </label>
                      </td>
                      <td className="p-4 flex gap-2">
                        <button
                          type="submit"
                          form={`edit-${flag.id}`}
                          disabled={saving}
                          className="bg-primary-fixed-dim text-on-primary-fixed-variant px-3 py-1.5 rounded font-body-sm text-body-sm hover:opacity-90 transition-opacity disabled:opacity-50"
                        >
                          {saving ? 'Saving…' : 'Save'}
                        </button>
                        <button
                          type="button"
                          onClick={() => setEditingId(null)}
                          className="px-3 py-1.5 rounded font-body-sm text-body-sm text-on-surface-variant hover:text-on-surface transition-colors"
                        >
                          Cancel
                        </button>
                      </td>
                    </tr>
                  ) : (
                    <tr
                      key={flag.id}
                      className="border-b border-surface-container-high hover:bg-surface-container-highest transition-colors last:border-b-0"
                    >
                      <td className="p-4 font-body-sm text-body-sm text-primary-fixed-dim font-mono">
                        {flag.key}
                      </td>
                      <td className="p-4">
                        <p className="font-body-sm text-body-sm text-on-surface">{flag.name}</p>
                        {flag.description && (
                          <p className="font-body-sm text-[12px] text-on-surface-variant mt-0.5">
                            {flag.description}
                          </p>
                        )}
                      </td>
                      <td className="p-4">
                        <span className="bg-surface-container-high text-on-surface-variant font-label-caps text-label-caps px-2 py-1 rounded">
                          {flag.minimumRole}+
                        </span>
                      </td>
                      <td className="p-4">
                        <span
                          className={`font-label-caps text-label-caps ${flag.isEnabled ? 'text-primary-fixed-dim' : 'text-on-surface-variant'}`}
                        >
                          {flag.isEnabled ? 'Yes' : 'No'}
                        </span>
                      </td>
                      <td className="p-4 flex gap-2">
                        <button
                          onClick={() => startEdit(flag)}
                          className="font-body-sm text-body-sm text-on-surface-variant hover:text-on-surface transition-colors"
                        >
                          Edit
                        </button>
                        <button
                          onClick={() => handleDelete(flag.id)}
                          className="font-body-sm text-body-sm text-on-surface-variant hover:text-error transition-colors"
                        >
                          Delete
                        </button>
                      </td>
                    </tr>
                  )
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}

// ── Page ──────────────────────────────────────────────────────────────────────

type Tab = 'users' | 'deletions' | 'exclusions' | 'flags';

const TAB_LABELS: Record<Tab, string> = {
  users: 'Users',
  deletions: 'Pending Deletions',
  exclusions: 'Field Exclusions',
  flags: 'Feature Flags',
};

export default function AdminPage() {
  const [tab, setTab] = useState<Tab>('users');

  return (
    <main className="px-6 pt-8 pb-20 max-w-[1440px] mx-auto w-full flex flex-col gap-8">
      <div>
        <h1 className="font-headline-md text-[48px] leading-none font-extrabold tracking-tighter text-on-surface mb-2">
          Admin Panel
        </h1>
        <p className="font-body-sm text-body-sm text-on-surface-variant">
          Manage users, roles, account deletions, Field Exclusions and feature flags.
        </p>
      </div>

      <div className="flex gap-1 border-b border-line-2 pb-0">
        {(Object.keys(TAB_LABELS) as Tab[]).map(t => (
          <button
            key={t}
            onClick={() => setTab(t)}
            className={`px-4 py-2.5 font-body-sm text-body-sm rounded-t transition-colors capitalize ${
              tab === t
                ? 'bg-surface-container text-primary-fixed-dim border-b-2 border-primary-fixed-dim'
                : 'text-on-surface-variant hover:text-on-surface'
            }`}
          >
            {TAB_LABELS[t]}
          </button>
        ))}
      </div>

      {tab === 'users' && <UsersTab />}
      {tab === 'deletions' && <PendingDeletionsTab />}
      {tab === 'exclusions' && <FieldExclusionsTab />}
      {tab === 'flags' && <FlagsTab />}
    </main>
  );
}
