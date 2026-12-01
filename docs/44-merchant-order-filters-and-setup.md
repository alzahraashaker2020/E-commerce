# Merchant order filters and store setup — 2026-11-17

Second organization slice, authorized by the user's request to continue.

## Files and responsibilities

- `MerchantOrdersController`: optional search/status/payment/date query arguments,
  validation, stable date/id sort. Existing paged response and status writes stay
  intact. Count and pagination apply after the filters.
- `Adapters/MerchantOrderListFilter`: small read-only query composition over the
  existing request/store-scoped IQueryable. Searches guest and registered customer
  names/email, phone and order number; literal substring matching, not user SQL.
- `MerchantSetupController`: authenticated, uncached read-only basic checks via
  existing scoped context. Category, active product, active stocked product/variant,
  active configured currency, active area + governorate in that currency. Zero
  shipping fee remains valid. Queries are sequential on one EF context; no writes.
- `MerchantService` and `merchant-orders`: server-wide filters with URL restoration,
  apply/reset (reset page to one), UTC day bounds, distinct no-match/empty/error.
  Paging preserves applied filters; editing an unapplied filter does not change
  the request implicitly. Date upper bound includes the entire selected day.
- `merchant-setup` + dashboard: live checks, explanatory criteria and links, retry,
  hides stock/currency/shipping checks for Catalog mode. No false progress on error
  or loading; no claims about published theme, email, payment or launch readiness.
- Arabic dictionary and focused frontend/backend regression tests.

## Preservation, risks and rollback

No schema/data migrations or changes to auth roles, stock deduction, checkout,
order transitions, subscriptions or tenant resolution. Existing API arguments,
routes and response envelope remain supported; new arguments are optional.
Store-scoped database selection remains the data boundary. Date fields explicitly
use UTC, not an assumed merchant timezone. PaymentStatus reflects existing stored
order status, not a new carrier remittance or accounting calculation.

Acceptance: filters act on all pages, match guest/registered buyers, filtered total
is correct, page and filters survive navigation, invalid ranges return400, setup
respects active variants and shipping currency, requests never write data, mobile
and RTL work without page overflow. Rollback removes these optional query arguments
and setup endpoint/component and restores UI/service calls. No DB rollback needed.

## Validation

Production frontend build passed with existing platform/carrier CSS warnings.
Nine Chrome Headless checks passed. Final backend regression suite passed21 checks,
including two new SQLite integration checks and invalid-filter validation coverage.
Browser check on isolated static production
build with mocked APIs passed EN/AR at1440/390, applying/resetting search in URL,
paging/back, checklist3/5 response, mobile menu and no document horizontal overflow.
Arabic mobile screenshots inspected. SQLite checks execute real EF filters and
setup queries; no real merchant data was used or changed. No live SQL Server
execution or external account operation was performed in this slice.

Other M1-wide table/form consistency work and later staff/inventory/marketing
phases remain separate. No commit/push/deployment.
