# Merchant staff and permissions — implementation phase, 2026-11-17

## Pre-implementation scope

User explicitly requested staff and permissions per store. Add direct owner-created
staff accounts and custom named roles. Email invitations are not part of this slice.
Keep existing Admin/Merchant accounts as owners with previous full access; introduce
a distinct internal MerchantStaff role plus mandatory membership. No ownership
transfer or owner mutation API: staff management cannot disable the final owner.

## Planned files and responsibilities

- DAL `Models/MerchantStaff.cs`, AdminUser navigation, ShopContext mapping: separate
  store-scoped roles and staff membership, optimistic versions and session stamp.
- DAL `MerchantStaffSchema`, SQLite version13, SQL Server version5, additive
  PostgreSQL migration and snapshot: new tables only, preserve all existing rows.
- AdminUserRepo loads staff membership at login; TokenService adds staff stamp.
- AuthenticationRegistration validates active membership/stamp on every request;
  MerchantAuthController accepts legitimate staff and adds access/password routes.
- API Security `MerchantAccess`, `MerchantPermissionFilter`: live permissions,
  centrally mapped controller/action requirements, deny unknown staff actions.
- MerchantStaffController: owner-only role/account CRUD, no plaintext stored or
  returned passwords, validation, atomic writes, disable/reassign/password revocation.
- Program/MVC registration: scoped access/filter without replacing existing auth.
- Angular access service, guards, shell/login/routes: fail-closed session access,
  appropriate first allowed page, filtered navigation, direct URL protection.
- Staff screen + Arabic labels and main product/order/shipping controls: show only
  allowed management actions; server remains the authorization boundary.
- Regression tests + focused browser tests: permission denials and escalation,
  stale sessions, schema preservation, role concurrency, owner preservation.

## Rules/impact/acceptance

Preserve existing routes/envelopes, owner sessions, tenant host/store binding,
standalone/SaaS behavior, subscriptions, stock/checkout/returns atomicity, carrier and
platform separation. Owner role names are reserved; membership cannot be omitted
to elevate a staff account. No generic repository or auth rewrite. Permission
changes invalidate staff sessions. Current data has no staff rows to backfill.

Existing store selection/default SQL schema remains the isolation boundary; new
tables are created per store/schema. Startup upgrades are additive and versioned,
transactional where supported. No destructive migration or production data reset.
Rollback: keep new tables/data, revert UI and disable staff logins explicitly; never
run an old version that would treat staff as owners. Existing owners remain valid.

Acceptance: catalog-only staff cannot read reports/customers/finance or call denied
APIs manually; read-only staff cannot write/upload; unknown endpoints deny; foreign
store tokens remain rejected; disabled/reassigned/changed-role sessions fail; no
owner editing/deletion/promotion endpoint; passwords never appear in list responses;
unauthorized navigation does not render protected data. Test with isolated databases
before any live upgrade. Status and implementation details appended after checks.

## Implemented behavior and usage

Status: implemented and verified on isolated fixtures; no production deployment,
no live Matjark database modifications by these checks, no Git commit/push.
After restarting the API/frontend, the existing owner opens Merchant navigation →
Account & operations → Employees & permissions (`/merchant/staff`). Create a named
role (four editable presets provided), select permissions, then add a username,
email and password of at least12 characters. Staff use the store's existing
`/merchant/login`; no separate store selector or cross-store staff account.
An owner can reassign/disable/reactivate staff or set a new password. There is no
employee delete or ownership-transfer operation. Assigned roles cannot be deleted.

There are18 assignable permission keys. Manage implies related view permission;
shipping/finance/returns view implies order viewing (including customer address,
order amounts and private tracking access). Shipping view explicitly includes the
combined shipping/collection journal; returns.manage explicitly includes refund
recording. These scopes are explained in the role editor. Team, subscription and
backups stay owner-only and are not assignable permissions. Staff can change their
own password at `/merchant/my-access`, which revokes all their sessions. Owner
password behavior is unchanged. Sessions are checked against active account,
store security version and membership stamp on each request. Role edits rotate
all affected member stamps atomically; account edits also rotate stamps. Already
running actions are not retroactively cancelled; the next request is checked.

Permission enforcement uses a global action filter, resolving the tenant context
only for authenticated merchant requests, and controller/action requirements.
Unknown merchant controllers and unclassified shipping actions deny staff. Shipping
commands are normalized consistently with the existing shipping service so finance
permissions cannot bypass shipping.manage using whitespace. Existing customer,
platform and carrier authentication/authorization remain separate. Permission
filter failures return the existing ApiResponse envelope and403. Main read-only
catalog/order/shipping/returns controls are hidden/disabled; guards redirect direct
unauthorized URLs to the first permitted workspace. A role with no navigable task
lands safely on My access. Configuration CRUD screens require manage permission
in navigation; read dependencies remain available to authorized related screens.

Data: MerchantStaffRoles and MerchantStaffMembers only; existing accounts retain
Role.Name Admin/Merchant, new employees use MerchantStaff plus mandatory membership.
No existing owner row is rewritten/backfilled. SQL Server marker5 and SQLite13
upgrades are additive; PostgreSQL has a new additive migration/snapshot. Normal
application startup applies configured SQLite/SQL Server upgrades. Startup was
exercised against temporary databases, including the shared SQL Server tenant
schema fixture. The user's original Matjark database was not upgraded in this turn.

## Final verification

- Backend regression suite30 passed, including7 staff tests: actual SQLite queries,
  owner preservation, no password leakage, direct permission-filter denials,
  unknown action rejection, role/account session invalidation, optimistic conflicts,
  additive schema preservation, and offline PostgreSQL migration SQL generation.
- Frontend17 headless checks passed, including fail-closed access loading,
  owner preservation and staff landing/navigation. Angular production build passed.
-400 real HTTP checks passed on SQLite, including existing tenant/subscription/
  checkout/return/email/recovery checks and staff login/roles/revocation/cross-store.
-402 real HTTP checks passed on shared SQL Server in a generated test database on
  MAXSYSTEM, including staff-enabled backup/isolated restore verification. No live
  database used. Test upgrade from fixture marker4 to5 succeeded.
-653 HTTP checks passed for existing product/gallery/order/shipping/COD/carrier
  accounts, offers, bids, privacy, idempotency and suspension.
-24 SQLite schema assertions passed: repeated/concurrent upgrade, preservation,
  backups, restoration, future-version rejection and rollback on failure. Replaced
  stale hardcoded version expectations with the current version, retaining checks.
- Mocked production-build Chrome UI: owner creates role/account, password input
  clears after save; read-only employee is redirected from staff/finance URLs,
  cannot see catalog mutation controls or protected navigation, and has My access.
  English/Arabic at1440px and390px; no document overflow; screenshots inspected.
  Ignored QA script: `obj/matgarak-audit-20261116/merchant-staff-qa.cjs` under Shop.Api.
- PostgreSQL live migration not exercised; only offline generated SQL checked.
  Existing .NET7/package advisories and platform/carrier CSS warnings remain.

## Deliberate remaining scope

Email invitations, expiry/acceptance links and multi-store staff identities remain
future additions. This release uses direct owner-created store-local credentials.
No seed staff/passwords, automatic emails, ownership changes, commits or deployment.
Audit uses the existing actor/action/status journal; it does not add a before/after
permission-difference ledger or store request bodies/passwords. Fine-grained
field-level hiding of order customer/address/amount data is not claimed: orders.view
intentionally grants the full order details needed for fulfillment and support.
