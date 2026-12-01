# Merchant sign-in entry fix — 2026-11-18

Cause: merchantLoginHostGuard redirected every `/merchant/login` visit on the
platform hostname to `/merchant/register`, including all correctly configured
sign-in links on home/account-choice/footer pages.

Changes:
- Removed that registration redirect from the login route. Existing links now reach
  MerchantLoginComponent on both platform and tenant hosts.
- On the platform host, sign-in asks for the existing store website address, resolves
  that exact registered active host through GET `/api/platform/merchant-access?host=`,
  then opens the tenant's `/merchant/login`. Unknown/suspended/platform destinations
  stay on sign-in with an explicit error; they never become new applications.
- Tenant and standalone logins keep their existing username/password form and tenant
  authentication endpoint. No password/JWT is sent through navigation URLs or looked
  up across stores. The public resolver returns only a host, without user/account/
  connection details, and is rate limited. No store directory is enumerated.
- HTTP is used only for localhost destinations, retaining the local UI port; remote
  destinations use HTTPS. Only validated relative merchant return paths survive.
- A failed refresh of a signed-in merchant's store now returns to sign-in with the
  intended path rather than incorrectly suggesting a new merchant registration.
- Registration remains available as a separate explicit action. AR/EN and access UI
  identity retained. No schema, role, password or subscription behavior changes.

Files: core/guards/capability.guard.ts, merchant.guard.ts/spec.ts, app.routes.ts;
merchant-login.component.ts/html/css; merchant-store-address.ts/spec.ts; ar.ts;
API Controllers/Platform/MerchantAccessController.cs; tests/merchant-entry-checks.ps1.

Validation: API and production Angular builds pass; 75 Angular tests. Isolated
HTTP suite:410 SQLite checks before four extra lookup-state cases,414 shared SQL
Server checks with those cases. Existing tenant authentication/isolation, recovery,
backup and store-state behavior still pass. Browser tests in EN/AR cover actual home,
account-choice and footer links, unknown store errors, resolved tenant navigation,
credentials submitted only to the chosen tenant, standalone direct login and mobile
layout. Browser API fixtures were mocked; actual API/persistence verified by HTTP.
No real login credentials, applications or production accounts were used or changed.

Usage: choose Merchant sign in on the platform, enter the store's provided website
address, continue, then enter merchant credentials on that store. Visiting the tenant
login directly still needs only username/password. Restart backend through F5 to load
new API endpoint; refresh browser for new routing. No commit/push/deployment performed.
