import { test, expect } from '@playwright/test';
import { auditA11y } from './helpers/a11y';
import { registerNewUser, logout, login, TEST_PASSWORD } from './helpers/users';
import { promoteToAdmin } from './helpers/admin';

test.describe('admin panel (WCAG 2.1 A/AA)', () => {
  test('promoted admin reaches /admin and it has no violations', async ({ page }) => {
    const email = await registerNewUser(page);
    promoteToAdmin(email);

    // The current JWT still says role=Standard — log out and back in for an Admin token.
    await logout(page);
    await login(page, email, TEST_PASSWORD);

    await page.goto('/admin');
    // AdminGuard bounces non-admins to /dashboard — staying on /admin proves the promotion took.
    await expect(page).toHaveURL(/\/admin$/);
    await page.locator('main, h1').first().waitFor({ state: 'visible' });
    await auditA11y(page);

    // The start-deletion form (#635), opened but not submitted, so no account is touched.
    await page.getByRole('button', { name: `Delete account for ${email}` }).click();
    await expect(page.getByRole('textbox', { name: /reason/i })).toBeVisible();
    await auditA11y(page);

    // The pending deletions list (#635): a table when any account is pending, a note otherwise.
    await page.getByRole('button', { name: /pending deletions/i }).click();
    await expect(
      page.getByRole('table').or(page.getByText(/no accounts are pending deletion/i))
    ).toBeVisible();
    await auditA11y(page);

    // The Field Exclusions tab (#636): the apply form, not submitted, and the list or its note.
    await page.getByRole('button', { name: /field exclusions/i }).click();
    await expect(page.getByRole('spinbutton', { name: /customer id/i })).toBeVisible();
    await expect(
      page.getByRole('table').or(page.getByText(/no drivers are excluded/i))
    ).toBeVisible();
    await auditA11y(page);
  });
});
