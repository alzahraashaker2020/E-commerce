# Promotions and invitations — 2026-11-18
Phase A: additive GrowthSchema SQLite19/SQLServer11/Postgres migration; pure promotion
policy, tenant infrastructure counters/events, checkout integration, discount rule/offer
editor, popup and conversion analytics. No rules means previous discount behavior.
Manual code takes priority; otherwise best automatic discount, no stacking. Per-customer
caps require login. Quota counts placed orders, cancellation does not release it. Quotes
never consume; counter/order/receipt reserve together, failure rolls back. Popup attribution
requires a same-browser recorded click and matching redeemed discount; not causal proof.
Phase B: owner-only invitation API, hashed random single-use tokens, trusted tenant origin,
1–7 day expiry, revoke/resend, email outbox atomically queued; employee chooses credentials.
Direct staff creation retained; invitations never grant ownership. Existing routes stay.
Tests: limits/concurrency/replay/isolation, public privacy, expiry/revoke/accept rollback,
EN/AR/mobile, Angular and backend regression. Rollback hides additions and retains data.
No destructive migrations, live data operations, commit, push or deployment.

## Delivered behavior and how to use it

Open Merchant > Discounts (`/merchant/discounts`). Existing discount creation remains;
start/end dates can be entered in local time and are submitted in UTC. Select a code
under Coupon usage limits, configure minimum product subtotal, maximum discount value,
total redemptions and optional per-customer cap; empty limits mean unlimited. Automatic
mode chooses the highest eligible monetary saving, deterministic ID tie-break, without
stacking. A manual code always takes precedence, including the existing behavior of
explaining invalid codes and continuing without a discount. Customer caps require a
verified authenticated customer identity; guest email is never treated as identity.
Dates, active state, plan entitlement and server prices continue to apply.

A redemption is a successfully placed order. Quotes do not reserve. A checkout receipt
replay consumes no extra use. Cancellation does not restore quota; this avoids reusing
limited offers through cancellation loops. Counter, per-customer check, attribution,
order, email summary and receipt commit together. A contended/changed rule returns a
review-total conflict, without partially reserving quota. A discount row lock coordinates
initial rule creation with in-flight redemption; later rule edits use version checks.
Usage tracking starts with this feature; older orders contain no reliable coupon ID
and are not backfilled with guessed redemption history. Editing limits never resets usage.

Under Store offer popups add up to ten managed offers with English/Arabic text, related
code, enabled state and optional UTC-backed schedule. Pause instead of deleting to retain
history. One popup is shown per tab/browser session on storefront shopping pages, never
management/login/checkout. The shopper can dismiss it or save the code for checkout.
The popup inherits store colors and supports keyboard focus trapping and Escape.

Analytics records real anonymous views/clicks, deduplicated per offer/session. A placed
order is attributed only after a recorded click on a matching offer discount in the same
session. Only the server records conversions; the browser cannot post an order event.
The conversion percentage is distinct converted sessions / viewed sessions, while placed
order count can include repeat orders. Delivered orders and delivered order value are
separate, grouped by currency; value includes shipping and is not net profit or refund-
adjusted revenue. Cancelled orders stay in placed counts but not delivered counts. This
is approximate attribution, not proof of causality or a substitute for external analytics.

Open Merchant > Employees & permissions (`/merchant/staff`) as owner. The new invitation
section sends an invite to an email/selected existing role, with expiry of 1–7 days
(default 3). The employee uses the tenant-specific link, chooses a username and password
of 12–128 characters, then signs in normally. No ownership escalation or customer account
merge is performed. Existing direct employee creation remains available.

Tokens are random 256-bit values, stored only as hashes in invitations. Links use a
fragment removed from the address by the acceptance page. Invite metadata never returns
tokens. Expired/revoked/accepted/wrong-store/deleted-role tokens cannot create an account.
Resending rotates previous pending tokens; a one-minute per-email cooldown and endpoint
rate limiting apply. Revoke cancels pending invitations. A failed username choice does
not consume the token; an outbox enqueue failure rolls back the invitation transaction.
Earlier queued emails may still arrive after revoke/resend; those tokens are invalid.

Invites use the existing encrypted durable email outbox and delivery history/retry screen.
Queued does not claim successful SMTP delivery. Real delivery still needs sender settings;
verification here used private development sinks only. Follow Email notifications to
inspect state. Trusted per-store `StoreLinks:{storeId}:Origin` overrides defaults. Local
Development config now uses `StoreLinks:DevelopmentPort=4300`, matching the existing full
UI launcher; other configs retain 4200 fallback. Production stays HTTPS without a dev port.
No request-supplied origin is trusted.

## Files and responsibilities

- Application/Checkout: PromotionPolicy.cs defines pure eligibility and the promotion
  port; CheckoutContracts.cs carries server-only actor/session context; CheckoutService.cs
  integrates quote selection and transactional redemption while retaining receipt flow.
- DAL/Data/GrowthSchema.cs and 20261118000000_Growth.cs: additive raw supplemental tables;
  SqliteSchemaUpgrade.cs version 19 and SqlServerSchema.cs version 11. No destructive DDL.
- Infrastructure/Marketing/GrowthStore.cs: parameterized tenant database helper;
  PromotionService.cs owns settings, atomic counters and analytics;
  StaffInvitationService.cs owns invitation lifecycle and atomic outbox preparation.
- API MerchantPromotionsController, MerchantStaffInvitationsController,
  StaffInvitationsController and OffersController provide scoped contracts. Composition,
  permission filter and CheckoutController wire them without accepting client customer IDs.
- Angular promotion-tools, staff-invitations, accept-invite and offer-popup components;
  discount/staff pages, root/routes, checkout prefill, first-party visitor header and AR
  dictionary connect the journeys. Existing staff/discount endpoints are retained.

## Verification and limits

Verified 335 application tests, 66 SQLite infrastructure tests, 6 focused real SQL Server
promotion/invitation tests, 42 regression tests and 33 schema assertions. Real HTTP suite:
798 checks on SQLite and798 on shared SQL Server schemas, including caps under concurrent
checkout, durable replay, role/tenant isolation, private outbox delivery/acceptance and
backup/restore verification. The first SQL HTTP run hit a transient backup SqlException;
standalone export succeeded and both subsequent complete SQL runs passed. No failure was
silently removed. 68 Angular headless tests and production UI/API builds passed. EN/AR
browser checks verified saves, invitation acceptance/fragment removal, popup events and
Escape, and mobile overflow; screenshots were inspected. UI fixtures used mocked APIs;
actual auth, persistence and transactions were tested through HTTP separately.

PostgreSQL has an additive migration but no live PG run was available. Analytics currently
loads narrow order projections into memory and has no date-range/retention controls;
benchmark/aggregate for large stores before high-volume use. Visitor counts can be affected
by cleared storage, new tabs and bots. A disabled SMTP sender means no real email delivery.
Existing .NET/package advisories remain outside this feature. Restart the backend normally
to apply additive schema upgrades; verification did not change the original live database.
Rollback hides the new routes/UI and retains usage/invitation tables. Campaign sending
from the earlier marketing drafts remains deferred. No commit, push or deployment.
