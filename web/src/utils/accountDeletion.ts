/** How long an account stays in Pending Deletion, and cancellable, after a deletion request. */
export const DELETION_GRACE_DAYS = 7;

/**
 * Formats the ISO-8601 time an account is due to be deleted as a long date, such as
 * "13 December 2026". The locale defaults to the reader's own.
 */
export function deletionDateLabel(iso: string, locale?: string): string {
  return new Date(iso).toLocaleDateString(locale, {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  });
}
