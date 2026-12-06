import { test, expect } from '@playwright/test';
import { formatViolations, auditA11y, gotoAndSettle, type Violation } from './helpers/a11y';
import { registerNewUser, TEST_PASSWORD } from './helpers/users';
import { waitForEmailedLink } from './helpers/mail';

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
  '/cancel-deletion',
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

  test('the emailed cancel-link page has no violations in any of its states', async ({ page }) => {
    // A throwaway account: this really requests its deletion, then follows the emailed link.
    const email = await registerNewUser(page);
    await gotoAndSettle(page, '/settings');
    await page.getByRole('button', { name: 'Delete account…' }).click();
    const dialog = page.getByRole('dialog', { name: 'Delete your account' });
    await dialog.getByLabel('Current Password').fill(TEST_PASSWORD);
    await dialog.getByLabel(`Type ${email} to confirm`).fill(email);
    await dialog.getByRole('button', { name: 'Delete account', exact: true }).click();
    await dialog.getByRole('button', { name: 'Sign out' }).click();

    const link = await waitForEmailedLink(email, /scheduled for deletion/);
    const linkPath = `${link.pathname}${link.search}`;
    const outcome = page.getByRole('status');
    const keep = page.getByRole('button', { name: 'Keep my account' });

    // Opening the link only shows it: nothing is cancelled until the reader presses the button.
    await gotoAndSettle(page, linkPath);
    await expect(outcome).toContainText('scheduled for deletion');
    await auditA11y(page);
    await keep.click();
    await expect(outcome).toContainText('The deletion is cancelled');
    await auditA11y(page);

    await gotoAndSettle(page, linkPath);
    await keep.click();
    await expect(outcome).toContainText('already cancelled');
    await auditA11y(page);

    const altered = new URL(link);
    altered.searchParams.set('token', `${link.searchParams.get('token')}x`);
    await gotoAndSettle(page, `${altered.pathname}${altered.search}`);
    await keep.click();
    await expect(outcome).toContainText("can't cancel a deletion");
    await auditA11y(page);

    // A fresh account cannot reach these two (they need the grace period to have run out), so the
    // API's answer is stubbed: the page under audit is the same.
    for (const [answer, text] of [
      ['alreadyStarted', 'already being deleted'],
      ['expired', 'This link has expired'],
    ] as const) {
      await page.route('**/api/auth/cancel-deletion-link', route =>
        route.fulfill({ json: { outcome: answer } })
      );
      await gotoAndSettle(page, linkPath);
      await keep.click();
      await expect(outcome).toContainText(text);
      await auditA11y(page);
      await page.unroute('**/api/auth/cancel-deletion-link');
    }
  });
});
