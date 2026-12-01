# Merchant workspace organization — 2026-11-17

Implemented the requested first organization pass from the screenshot comparison.

## Scope and responsibilities

- `merchant-shell`: six named navigation groups, current-route indication, mobile
  toggle, bounded desktop sidebar, merchant management palette and introduction.
  Existing feature, SaaS and operations visibility remains intact. All 21 existing
  destinations and URL contracts are retained; no new permission semantics.
- `merchant-dashboard`: real links for orders, products and conditional storefront
  customization. No fabricated completion percentage or setup status.
- `merchant-orders`: paged API reads, total/result range, 20/50/100 page size and
  previous/next controls. Query parameters retain page state across details/back.
  Cancels obsolete reads and recovers if a requested page exceeds current totals.
  Separates status-list errors, preserves mutation failures, disables duplicate
  pending status updates, and distinguishes failed reads from an empty store.
- `ar.ts`: Arabic labels for new navigation and controls.

Only frontend behavior changed. The current service explicitly requested 50
orders by default, despite the backend default of 12. The actual defect was lack
of navigation past that first response, not a guaranteed 12-item UI limit.
New UI explicitly requests its selected page size. No database, authentication,
stock/fulfillment rules, API routes, or backend response changes.

## Validation

- Production Angular build passed. Existing platform-home and carrier CSS warning
  budgets remain; no budget increases or new merchant budget warnings.
- Six Chrome Headless unit checks passed: URL restoration, invalid input/back,
  stale request cancellation, duplicate mutation/error handling, failed list
  state, and recovery after totals shrink.
- Isolated production-build browser check with mocked APIs: 65 orders, page 3 to
  4 and browser back, all six groups, desktop 1440px and mobile 390px, Arabic/RTL
  and English/LTR, mobile open/close, no document horizontal overflow or page
  exceptions. Inspected desktop and Arabic mobile screenshots. Real DB orders
  and live carrier/payment actions were not changed/tested in this UI check.
- QA script and screenshots are under ignored
  `src/Shop.Api/obj/matgarak-audit-20261116/merchant-workspace-qa.cjs`.

## Remaining work

This is the first organization slice, not completion of every M1 deliverable:
data-backed store setup checklist, server-wide order search/filters and broader
table/form consistency remain. Staff permissions, stock ledger, cost accounting,
CMS and marketing remain separate phases. UI grouping is not an authorization
boundary. Revert this slice's shell/dashboard/orders and dictionary additions to
roll back; no schema rollback is needed. No commit, push or deployment performed.
