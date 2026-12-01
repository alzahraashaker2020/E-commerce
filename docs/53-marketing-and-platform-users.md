# Marketing then platform user directory — 2026-11-17

User requested marketing followed by all platform user types. Two incremental phases.

Marketing files: application marketing contracts/validation, infrastructure workspace/
audience reader, raw supplemental MarketingWorkspace schema SQLite18/SQLServer10/PG
migration (versioned JSON, no existing account edits), merchant marketing API/DI/
permission marketing.manage, Angular marketing hub/route/nav/translations/tests.
Draft/archived campaigns only initially; subject/body/audience/coupon references and
optimistic document version. Audience computed live from explicit customer consent
and newsletter signup, valid normalized/deduplicated emails; customer opt-out or a
manual suppression wins over newsletter rows. Segment by customer purchase history
without assuming cash receipts. No fabricated opens/sales attribution or consent.
Newsletter signup feature controls newsletter-source inclusion. Suppression removal
does not create opt-in. No outbound email is sent by tests or current task; actual
sending needs separate decision/configuration and unsubscribe implementation.

Acceptance: consent/opt-out precedence, dedupe, segment counts, live revalidation,
CAS/draft/coupon validation, role/plan/tenant isolation, EN/AR/mobile and backup.
Existing discounts/checkout rules and public routes stay unchanged; hub links to
existing discount editor. Rollback disables new marketing UI/API, retains workspace.

After marketing verification, platform users files: explicit readonly infrastructure
reader, PlatformAdmin-only controller/DI, Angular directory/navigation/route/i18n.
Central operators/carriers/applications, and merchant/staff/customer accounts within
an explicitly selected registered store using configured tenant-scoped context.
No implicit email-based identity merge, credential/hash/stamp/connection exposure,
bulk cross-tenant writes, automatic owner promotion, account deletion or invented
customer "disabled" flag. Existing store suspension, carrier management, staff and
customer-profile actions remain authoritative. Directory links to these portals,
without passing credentials/tokens through URLs. Accounts with the same email remain
separate tenant identities. Explicit store selection prevents silent global fanout.

Acceptance: anonymous/non-platform denial, correct type/store/paging/search, projection
privacy, unavailable store DB fails explicitly, actual SQLServer shared schema isolation
and SQLite checks, no automatic migration or data writes on directory reads.
No commit/push/deployment or original live data mutation. Each phase tested before next.

## Delivered usage and verification — 2026-11-18

Merchant: open `/merchant/marketing` from Marketing. Owner access is automatic;
otherwise grant `marketing.manage` independently of customer/discount management.
The store must have Newsletter in its plan. Create/edit a campaign, preview its
segment, optionally reference an existing allowed discount, and save the workspace.
Draft and Archived are the only states. There is no send/schedule action. Campaign
text is plain text. Preview counts are live eligibility, not campaign attribution.
Add exclusions then save before previewing their effect. Customer opt-out overrides
newsletter signup; removing an exclusion does not grant consent. CSV exports only
the visible page, with spreadsheet formula neutralization. Saving is version checked;
a conflict retains local edits rather than overwriting another editor's changes.

Platform: open `/platform/users`. Types: platform operators, merchant applications,
shipping companies, store owners, employees, and customers/profiles. Select a store
for the latter three; search and paginate independently. No global tenant fanout or
same-email merging. Links open existing application/carrier/store management or the
store's merchant login without forwarding platform credentials. This is a read-only
directory, not new global account CRUD, customer disabling, impersonation or password
reset functionality. Existing authoritative management screens retain their rules.

Verification completed:
- Application: 333 tests; infrastructure SQLite: 60 tests; focused real SQL Server
  marketing persistence: 3 tests; regression contracts: 42 tests.
- SQLite schema: 33 assertions, including retention of the marketing document.
- Full HTTP workflow: 729 checks on SQLite and 729 on shared SQL Server test schemas,
  including existing business flows, consent, permissions, plans, isolation and backup.
- Angular: 58 headless tests; production frontend and API builds succeeded.
- Headless browser EN/AR: real built UI with mocked API verified draft save, conflict
  retention, explicit-store requirement and URL restoration, desktop/mobile overflow.
  Screenshots visually reviewed. Actual persistence/auth are covered by HTTP tests.
- PostgreSQL migration is checked offline; no live PostgreSQL validation was run.

Operational limits: audience currently loads narrow consent/history aggregates into
memory before segmenting; benchmark and add server-side aggregation for large stores.
Exclusions are preparation tools, not a public unsubscribe endpoint. Actual sending
still needs sender setup, unsubscribe flow, delivery/retry monitoring and consent
revalidation at send time. Current packages/.NET warnings remain outside this change.
The supplemental table is created by the existing startup upgrade path (SQLite18,
SQLServer10); restart the backend through its normal startup process. The original
live database was not migrated or edited during verification. No email, deployment,
commit or push was performed. Rollback hides new routes and retains saved workspace.
