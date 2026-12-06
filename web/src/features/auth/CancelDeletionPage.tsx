import { useState, type ReactNode } from 'react';
import { Link, useSearchParams } from 'react-router';
import type { AccountDeletionLinkOutcome } from '../../services/api';
import { DELETION_GRACE_DAYS } from '../../utils/accountDeletion';
import { followCancelLink } from './followCancelLink';

type Status = 'ready' | 'pending' | AccountDeletionLinkOutcome | 'error';

interface Ending {
  /** Whether the account is staying, which decides the message's look. */
  kept: boolean;
  message: ReactNode;
  to: string;
  action: string;
}

const signIn = { to: '/login', action: 'Continue to Sign In' };
const home = { to: '/', action: 'Back to Home' };
const backToSignIn = { to: '/login', action: 'Back to Sign In' };

const ENDINGS: Record<AccountDeletionLinkOutcome, Ending> = {
  cancelled: {
    kept: true,
    message: (
      <>
        The deletion is cancelled. Your account stays exactly as it was, and we&apos;ve emailed you
        to confirm. You can sign in as usual.
      </>
    ),
    ...signIn,
  },
  alreadyCancelled: {
    kept: true,
    message: (
      <>
        This deletion was already cancelled, so your account is staying. You can sign in as usual.
      </>
    ),
    ...signIn,
  },
  alreadyStarted: {
    kept: false,
    message: (
      <>Your account is already being deleted, so the deletion can no longer be cancelled.</>
    ),
    ...home,
  },
  expired: {
    kept: false,
    message: (
      <>
        This link has expired. The {DELETION_GRACE_DAYS} days to cancel the deletion have passed, so
        your account is being deleted.
      </>
    ),
    ...home,
  },
  invalid: {
    kept: false,
    message: (
      <>
        This link can&apos;t cancel a deletion. It may be incomplete, or the account may already
        have been deleted. If your account still exists, signing in offers to cancel a pending
        deletion.
      </>
    ),
    ...backToSignIn,
  },
};

/**
 * The landing page for the cancel link a deletion request emails (#633). Opening the link only
 * shows it: the deletion is cancelled when the reader presses Keep my account. A link checker that
 * opens and runs the page, as some mail systems do, must not undo a deletion its owner asked for.
 */
export default function CancelDeletionPage() {
  const [params] = useSearchParams();
  const requestId = params.get('request') ?? '';
  const token = params.get('token') ?? '';
  const linkComplete = requestId !== '' && token !== '';

  const [status, setStatus] = useState<Status>(linkComplete ? 'ready' : 'invalid');
  const [error, setError] = useState<string | null>(null);

  async function keepAccount() {
    setStatus('pending');
    try {
      const { outcome } = await followCancelLink(requestId, token);
      setStatus(outcome);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Something went wrong.');
      setStatus('error');
    }
  }

  const asking = status === 'ready' || status === 'pending' || status === 'error';
  const ending: Ending | null = asking ? null : ENDINGS[status];

  return (
    <div className="bg-background text-on-background antialiased min-h-screen flex items-center justify-center p-4">
      <main className="relative z-10 w-full max-w-md bg-surface border border-line-2 rounded-xl shadow-2xl p-8 md:p-10">
        <h1 className="font-headline-md text-headline-md text-primary-fixed-dim font-extrabold tracking-tighter mb-2">
          Cancel Account Deletion
        </h1>

        <div className="space-y-6 mt-4">
          {/* An <output> is a live status region, so the outcome is announced when it arrives. */}
          <output
            className={
              status === 'error'
                ? 'block p-4 bg-error-container rounded-lg font-body-sm text-body-sm text-on-error-container'
                : ending === null
                  ? 'block font-body-sm text-body-sm text-on-surface'
                  : ending.kept
                    ? 'block p-4 bg-surface-container-high border border-line rounded-lg font-body-sm text-body-sm text-on-surface'
                    : 'block p-4 bg-error-container rounded-lg font-body-sm text-body-sm text-on-error-container'
            }
          >
            {status === 'ready' && (
              <>
                Your ApexRacers account is scheduled for deletion. To keep it, cancel the deletion
                below and your account stays exactly as it was.
              </>
            )}
            {status === 'pending' && 'Cancelling the deletion of your account…'}
            {status === 'error' && <>{error} Try again in a moment.</>}
            {ending?.message}
          </output>
          {ending === null ? (
            <button
              type="button"
              onClick={() => void keepAccount()}
              disabled={status === 'pending'}
              className="block text-center w-full bg-primary-fixed-dim text-on-primary-fixed font-headline-sm text-headline-sm py-3 rounded-lg hover:bg-primary-fixed transition-all disabled:opacity-60"
            >
              Keep my account
            </button>
          ) : (
            <Link
              to={ending.to}
              className="block text-center w-full bg-primary-fixed-dim text-on-primary-fixed font-headline-sm text-headline-sm py-3 rounded-lg hover:bg-primary-fixed transition-all"
            >
              {ending.action}
            </Link>
          )}
        </div>
      </main>
    </div>
  );
}
