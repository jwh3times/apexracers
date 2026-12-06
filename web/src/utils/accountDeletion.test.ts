import { describe, it, expect } from 'vitest';
import { DELETION_GRACE_DAYS, deletionDateLabel } from './accountDeletion';

describe('accountDeletion', () => {
  it('matches the seven-day grace period the API applies', () => {
    expect(DELETION_GRACE_DAYS).toBe(7);
  });

  it('formats the due date as a long date in the given locale', () => {
    expect(deletionDateLabel('2026-12-13T12:00:00Z', 'en-GB')).toBe('13 December 2026');
    expect(deletionDateLabel('2026-12-13T12:00:00Z', 'en-US')).toBe('December 13, 2026');
  });
});
