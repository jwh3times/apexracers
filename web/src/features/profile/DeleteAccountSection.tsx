import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router';
import { api } from '../../services/api';
import { DELETION_GRACE_DAYS, deletionDateLabel } from '../../utils/accountDeletion';

type Props = {
  /** The signed-in account's email address, which the User types to confirm. */
  accountEmail: string;
  /** Ends this browser's session once the request is recorded. */
  onSignOut: () => Promise<void>;
};

const inputClass =
  'w-full bg-surface-container-high border border-line-2 rounded text-on-surface font-body-sm text-body-sm px-3 py-2 focus:outline-none focus:border-primary-fixed-dim focus:ring-1 focus:ring-primary-fixed-dim transition-colors';
const labelClass = 'block font-label-caps text-label-caps text-on-surface-variant mb-2';

/**
 * Settings → Delete account. The dialog says what is deleted, what is kept and when, then asks for
 * the current password and the account's email address typed out. A recorded request signs out
 * every session and puts the account into Pending Deletion for seven days.
 */
export default function DeleteAccountSection({ accountEmail, onSignOut }: Props) {
  const [open, setOpen] = useState(false);
  const opener = useRef<HTMLButtonElement>(null);

  function close() {
    setOpen(false);
    opener.current?.focus();
  }

  return (
    <div className="bg-surface rounded-xl border border-error/40 p-6 space-y-4 md:col-span-2">
      <div className="flex items-center gap-3 border-b border-line pb-4">
        <span className="material-symbols-outlined text-error" aria-hidden="true">
          delete_forever
        </span>
        <div>
          <h3 className="font-headline-sm text-headline-sm text-on-surface">Delete Account</h3>
          <p className="font-body-sm text-[12px] text-on-surface-variant mt-0.5">
            Remove your account and the data it holds. You have {DELETION_GRACE_DAYS} days to change
            your mind.
          </p>
        </div>
      </div>
      <button
        ref={opener}
        type="button"
        onClick={() => setOpen(true)}
        className="bg-surface-container-highest border border-error/60 text-error px-4 py-2 rounded font-body-sm text-body-sm hover:bg-error-container hover:text-on-error-container transition-colors"
      >
        Delete account…
      </button>
      {open && (
        <DeleteAccountDialog accountEmail={accountEmail} onClose={close} onSignOut={onSignOut} />
      )}
    </div>
  );
}

function DeleteAccountDialog({
  accountEmail,
  onClose,
  onSignOut,
}: Props & { onClose: () => void }) {
  const [password, setPassword] = useState('');
  const [typedEmail, setTypedEmail] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [dueAt, setDueAt] = useState<string | null>(null);
  const dialog = useRef<HTMLDialogElement>(null);
  const first = useRef<HTMLInputElement>(null);
  const done = useRef<HTMLButtonElement>(null);
  const dismissible = !busy && !dueAt;

  useEffect(() => {
    // A modal dialog: the page behind it is inert until it closes. jsdom has no showModal, so
    // tests get a plain open dialog instead.
    const element = dialog.current;
    if (!element) return;
    if (typeof element.showModal === 'function') element.showModal();
    else element.setAttribute('open', '');
    return () => element.close?.();
  }, []);

  useEffect(() => {
    (dueAt ? done : first).current?.focus();
  }, [dueAt]);

  useEffect(() => {
    // Escape closes the dialog unless a request is in flight or already recorded: once it is,
    // the only way on is signing out. The browser's own Escape handling is cancelled below, so
    // this is the one place that decides.
    function onKey(e: KeyboardEvent) {
      if (e.key === 'Escape' && dismissible) onClose();
    }
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [dismissible, onClose]);

  async function submit(e: React.SubmitEvent<HTMLFormElement>) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const result = await api.requestAccountDeletion(password, typedEmail);
      setPassword('');
      setDueAt(result.deletionDueAt);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not request deletion.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <dialog
      ref={dialog}
      aria-labelledby="delete-account-title"
      aria-describedby="delete-account-summary"
      onCancel={e => e.preventDefault()}
      className="m-auto w-[calc(100%-2rem)] max-w-lg max-h-[90vh] overflow-y-auto bg-surface text-on-surface border border-line-2 rounded-xl p-6 shadow-2xl backdrop:bg-background/80"
    >
      <div className="space-y-4">
        <h2 id="delete-account-title" className="font-headline-sm text-headline-sm text-on-surface">
          Delete your account
        </h2>
        {dueAt ? (
          <>
            <p id="delete-account-summary" className="font-body-sm text-body-sm text-on-surface">
              Your account is scheduled for deletion on {deletionDateLabel(dueAt)}. Every session
              has been signed out. We&apos;ve emailed you a link that cancels the deletion, and
              until then signing in offers only to cancel it.
            </p>
            <button
              ref={done}
              type="button"
              onClick={() => void onSignOut()}
              className="bg-primary-fixed-dim text-on-primary-fixed px-4 py-2 rounded font-body-sm text-body-sm hover:bg-primary-fixed transition-colors"
            >
              Sign out
            </button>
          </>
        ) : (
          <form onSubmit={submit} className="space-y-4">
            <div id="delete-account-summary" className="space-y-3 font-body-sm text-body-sm">
              <p className="text-on-surface">
                You&apos;ll be signed out everywhere straight away. For {DELETION_GRACE_DAYS} days
                your account can still be recovered: signing in offers only{' '}
                <strong>Cancel deletion</strong>, and nothing else is done with your data. After
                that, the account is deleted for good and your email address is free to register
                again.
              </p>
              <div>
                <p className="font-semibold text-on-surface">What is deleted</p>
                <ul className="list-disc pl-5 text-on-surface-variant">
                  <li>your profile, settings and linked customer ID</li>
                  <li>your uploaded laps and the rivals you follow</li>
                  <li>your percentile and recommendation results</li>
                  <li>your sign-in sessions, recognised browsers and sign-in security records</li>
                </ul>
              </div>
              <div>
                <p className="font-semibold text-on-surface">What is kept</p>
                <ul className="list-disc pl-5 text-on-surface-variant">
                  <li>
                    the minimal pseudonymous records in write-once storage that keep a deletion in
                    force
                  </li>
                  <li>
                    information not attached to your account, such as request logs and backups,
                    until it ages out
                  </li>
                </ul>
                <p className="mt-2 text-on-surface-variant">
                  The{' '}
                  <Link to="/privacy" className="underline text-on-surface">
                    Privacy Policy
                  </Link>{' '}
                  describes both in full.
                </p>
              </div>
            </div>
            <div>
              <label htmlFor="delete-account-password" className={labelClass}>
                Current Password
              </label>
              <input
                ref={first}
                id="delete-account-password"
                type="password"
                autoComplete="current-password"
                required
                value={password}
                onChange={e => setPassword(e.target.value)}
                className={inputClass}
              />
            </div>
            <div>
              <label htmlFor="delete-account-email" className={labelClass}>
                Type {accountEmail} to confirm
              </label>
              <input
                id="delete-account-email"
                type="email"
                autoComplete="off"
                required
                value={typedEmail}
                onChange={e => setTypedEmail(e.target.value)}
                className={inputClass}
              />
            </div>
            {error && (
              <p role="alert" className="font-body-sm text-body-sm text-error">
                {error}
              </p>
            )}
            <div className="flex flex-wrap gap-3 pt-2">
              <button
                type="submit"
                disabled={busy || !password || !typedEmail}
                className="bg-error text-on-error px-4 py-2 rounded font-body-sm text-body-sm hover:opacity-90 transition-opacity disabled:opacity-50 disabled:cursor-not-allowed"
              >
                {busy ? 'Requesting…' : 'Delete account'}
              </button>
              <button
                type="button"
                onClick={onClose}
                disabled={busy}
                className="bg-surface-container-highest border border-line-2 text-on-surface px-4 py-2 rounded font-body-sm text-body-sm hover:border-primary-fixed-dim/50 transition-colors disabled:opacity-50"
              >
                Keep my account
              </button>
            </div>
          </form>
        )}
      </div>
    </dialog>
  );
}
