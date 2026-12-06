import { api, type AccountDeletionLinkResult } from '../../services/api';

/**
 * Each emailed cancel link is followed once per page load, however often its page mounts. The app
 * remounts its routes when the signed-in User changes, which a browser still holding the session
 * the deletion revoked does when that session is dropped. Should that land while the request from
 * a Keep my account press is in flight, a second press would find the deletion the first had just
 * cancelled and report it "already cancelled".
 */
const followed = new Map<string, Promise<AccountDeletionLinkResult>>();

/** Follows the link, or joins the request already following it. */
export function followCancelLink(
  requestId: string,
  token: string
): Promise<AccountDeletionLinkResult> {
  const key = `${requestId}\n${token}`;
  let result = followed.get(key);
  if (!result) {
    result = api.cancelAccountDeletionByLink(requestId, token);
    followed.set(key, result);
    // A failed request is forgotten, so pressing Keep my account again retries it.
    result.catch(() => followed.delete(key));
  }
  return result;
}

/** Forgets the links followed so far. For tests, which load the page many times in one module. */
export function forgetFollowedLinks(): void {
  followed.clear();
}
