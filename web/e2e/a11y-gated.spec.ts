import { test } from '@playwright/test';
import { auditA11y, gotoAndSettle } from './helpers/a11y';
import { AUTHED_GATED, PUBLIC_GATED } from './helpers/gatedRoutes';
import { registerNewUser } from './helpers/users';

/**
 * Axe audits for every iRacing-gated route, rendered with real (synthetic) content
 * under the iracing-demo flag. Requires a DB seeded via
 * `dotnet run --project src/ApexRacers.Seeder -- --ci --demo` with the iracing-demo
 * flag enabled for Standard (e2e.yml does both; locally, seed + flip the flag, then
 * run with E2E_DEMO=1). The routes and the catalog ids they use live in helpers/gatedRoutes.ts.
 */

test.describe('accessibility: iRacing-gated pages under iracing-demo (WCAG 2.1 A/AA)', () => {
  test.skip(
    !process.env.E2E_DEMO,
    'Needs --ci --demo seed + iracing-demo enabled (set E2E_DEMO=1)'
  );

  test('public gated pages have no violations', async ({ page }) => {
    await registerNewUser(page); // flags are fetched authenticated — see spec header
    for (const path of PUBLIC_GATED) {
      await gotoAndSettle(page, path);
      await auditA11y(page);
    }
  });

  test('authed gated pages have no violations', async ({ page }) => {
    await registerNewUser(page);
    for (const path of AUTHED_GATED) {
      await gotoAndSettle(page, path);
      await auditA11y(page);
    }
  });
});
