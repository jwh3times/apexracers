import { api, type AccountDeletionLinkResult } from '../../services/api';

/**
 * Each emailed cancel link is followed once per page load, however often its page mounts. The app
 * remounts its routes when the signed-in User changes, and opening the link in a browser that still
 * holds the session the deletion revoked does exactly that, mid-request. A second request would
 * find the deletion the first had just cancelled and report it "already cancelled".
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
    // A failed request can be retried by opening the link again.
    result.catch(() => followed.delete(key));
  }
  return result;
}

/** Forgets the links followed so far. For tests, which load the page many times in one module. */
export function forgetFollowedLinks(): void {
  followed.clear();
}
