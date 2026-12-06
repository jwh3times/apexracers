import { describe, it, expect, vi, beforeEach, type MockInstance } from 'vitest';
import { api, ApiError } from '../../services/api';
import { followCancelLink, forgetFollowedLinks } from './followCancelLink';

vi.mock('../../services/api', async importOriginal => {
  const { mockApiModule } = await import('../../test/apiMock');
  return mockApiModule(importOriginal);
});

let cancelByLink: MockInstance<typeof api.cancelAccountDeletionByLink>;

describe('followCancelLink', () => {
  beforeEach(() => {
    vi.resetAllMocks();
    forgetFollowedLinks();
    cancelByLink = vi.spyOn(api, 'cancelAccountDeletionByLink');
  });

  it('joins the request already following the same link', async () => {
    cancelByLink.mockResolvedValue({ outcome: 'cancelled' });

    const first = followCancelLink('r1', 'tok');
    const second = followCancelLink('r1', 'tok');

    expect(second).toBe(first);
    await expect(second).resolves.toEqual({ outcome: 'cancelled' });
    expect(cancelByLink).toHaveBeenCalledTimes(1);
  });

  it('follows a different link, or the same request with another token, separately', async () => {
    cancelByLink.mockResolvedValue({ outcome: 'invalid' });

    await followCancelLink('r1', 'tok');
    await followCancelLink('r2', 'tok');
    await followCancelLink('r1', 'other');

    expect(cancelByLink).toHaveBeenCalledTimes(3);
  });

  it('forgets a failed request, so following the link again asks again', async () => {
    cancelByLink
      .mockRejectedValueOnce(new ApiError(503, 'Service unavailable.'))
      .mockResolvedValue({ outcome: 'cancelled' });

    await expect(followCancelLink('r1', 'tok')).rejects.toThrow('Service unavailable.');
    await expect(followCancelLink('r1', 'tok')).resolves.toEqual({ outcome: 'cancelled' });
    expect(cancelByLink).toHaveBeenCalledTimes(2);
  });

  it('forgets every followed link when told to', async () => {
    cancelByLink.mockResolvedValue({ outcome: 'cancelled' });

    await followCancelLink('r1', 'tok');
    forgetFollowedLinks();
    await followCancelLink('r1', 'tok');

    expect(cancelByLink).toHaveBeenCalledTimes(2);
  });
});
