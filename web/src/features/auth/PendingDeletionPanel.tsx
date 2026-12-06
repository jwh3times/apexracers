import { useState } from 'react';

type Props = {
  /** The server's explanation, carrying the date the account is due to be deleted. */
  message: string;
  /** Cancels the deletion and signs in; rejects with a displayable error. */
  onCancelDeletion: () => Promise<void>;
  /** Leaves this state for the ordinary sign-in form. */
  onBack: () => void;
};

/**
 * What a correct sign-in shows for an account in Pending Deletion. No session exists yet, so the
 * one thing on offer is cancelling the deletion, which signs in once it succeeds.
 */
export default function PendingDeletionPanel({ message, onCancelDeletion, onBack }: Props) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function cancel() {
    setBusy(true);
    setError(null);
    try {
      await onCancelDeletion();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not cancel the deletion.');
      setBusy(false);
    }
  }

  return (
    <section
      aria-labelledby="pending-deletion-heading"
      className="max-w-md w-full mx-auto space-y-5"
    >
      <div className="flex items-center gap-3">
        <span className="material-symbols-outlined text-error" aria-hidden="true">
          schedule
        </span>
        <h2
          id="pending-deletion-heading"
          className="font-headline-sm text-headline-sm text-on-surface"
        >
          Account scheduled for deletion
        </h2>
      </div>
      <p className="font-body-sm text-body-sm text-on-surface">{message}</p>
      <p className="font-body-sm text-body-sm text-on-surface-variant">
        Cancelling keeps your account exactly as it was and signs you in.
      </p>
      {error && (
        <p
          role="alert"
          className="p-3 bg-error-container rounded-lg font-body-sm text-body-sm text-on-error-container"
        >
          {error}
        </p>
      )}
      <button
        type="button"
        onClick={() => void cancel()}
        disabled={busy}
        className="w-full bg-primary-fixed-dim text-on-primary-fixed font-headline-sm text-headline-sm py-4 rounded-lg hover:bg-primary-fixed transition-all disabled:opacity-60 disabled:cursor-not-allowed"
      >
        {busy ? 'Please wait…' : 'Cancel deletion'}
      </button>
      <button
        type="button"
        onClick={onBack}
        disabled={busy}
        className="w-full font-body-sm text-body-sm text-secondary-fixed-dim hover:text-secondary-fixed underline transition-colors disabled:opacity-60"
      >
        Back to sign in
      </button>
    </section>
  );
}
