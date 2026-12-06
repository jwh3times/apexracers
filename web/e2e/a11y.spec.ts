import { test, expect } from '@playwright/test';
import { formatViolations, auditA11y, gotoAndSettle, type Violation } from './helpers/a11y';
import { registerNewUser, TEST_PASSWORD } from './helpers/users';

// Minimal fixture shaped like an axe violation — only the fields formatViolations reads.
const sampleViolation = {
  id: 'color-contrast',
  impact: 'serious',
  help: 'Elements must meet minimum color contrast ratio thresholds',
  helpUrl: 'https://dequeuniversity.com/rules/axe/4.10/color-contrast',
  nodes: [{ target: ['.kpi-value'] }],
};

test.describe('a11y helper: formatViolations', () => {
  test('summarizes rule id, impact, help URL, and node targets', () => {
    const message = formatViolations([sampleViolation] as unknown as Violation[]);
    expect(message).toContain('color-contrast');
    expect(message).toContain('serious');
    expect(message).toContain('dequeuniversity.com');
    expect(message).toContain('.kpi-value');
  });

  test('reports a clean message when there are no violations', () => {
    expect(formatViolations([])).toBe('No accessibility violations.');
  });
});

/** Pages that render real content with no auth in CI. */
const PUBLIC_PAGES = [
  '/',
  '/login',
  '/forgot-password',
  '/reset-password',
  '/verify-email',
  '/terms',
  '/privacy',
];

/**
 * Authenticated pages that render real content without iRacing creds.
 * `/series` renders real (demo-seeded) content in CI since the gated-audit work;
 * ComingSoonPage is audited by `gating.spec.ts`'s flag-off test.
 * The full iRacing-gated surface (18 routes) is covered separately in a11y-gated.spec.ts.
 */
const AUTHED_PAGES = [
  '/dashboard',
  '/my-laps',
  '/telemetry',
  '/profile',
  '/support',
  '/settings',
  '/series',
];

test.describe('accessibility: public pages (WCAG 2.1 A/AA)', () => {
  for (const path of PUBLIC_PAGES) {
    test(`${path} has no violations`, async ({ page }) => {
      await gotoAndSettle(page, path);
      await auditA11y(page);
    });
  }
});

test.describe('accessibility: authenticated pages (WCAG 2.1 A/AA)', () => {
  test('authed pages have no violations', async ({ page }) => {
    await registerNewUser(page);
    for (const path of AUTHED_PAGES) {
      await gotoAndSettle(page, path);
      await auditA11y(page);
    }
  });

  test('the account deletion dialog and the Pending Deletion sign-in have no violations', async ({
    page,
  }) => {
    // A throwaway account: this really requests its deletion, then cancels it again.
    const email = await registerNewUser(page);
    await gotoAndSettle(page, '/settings');

    await page.getByRole('button', { name: 'Delete account…' }).click();
    const dialog = page.getByRole('dialog', { name: 'Delete your account' });
    await expect(dialog).toBeVisible();
    await auditA11y(page);

    await dialog.getByLabel('Current Password').fill(TEST_PASSWORD);
    await dialog.getByLabel(`Type ${email} to confirm`).fill(email);
    await dialog.getByRole('button', { name: 'Delete account', exact: true }).click();
    await expect(dialog.getByRole('button', { name: 'Sign out' })).toBeFocused();
    await auditA11y(page);
    await dialog.getByRole('button', { name: 'Sign out' }).click();

    await page.goto('/login');
    await page.getByLabel('Email Address').fill(email);
    await page.getByLabel('Password', { exact: true }).fill(TEST_PASSWORD);
    await page.getByRole('button', { name: 'Access Telemetry' }).click();
    await expect(
      page.getByRole('heading', { name: 'Account scheduled for deletion' })
    ).toBeVisible();
    await auditA11y(page);

    await page.getByRole('button', { name: 'Cancel deletion' }).click();
    await expect(page).toHaveURL(/\/dashboard$/);
  });
});
