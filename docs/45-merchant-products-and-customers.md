# Merchant product and customer organization — 2026-11-17

User requested continuing the organization work. This slice completes browsing
improvements for the two main lists, not staff permissions or customer CRM.

## Changes and boundaries

- Product editor is initially collapsed; Add/Edit opens and focuses it. Close
  preserves the draft while collapsed; successful save returns to the list.
  Existing galleries, variant editor, upload verification and save payload stay
  intact. No new product write route or changed image storage behavior.
- Products: search name/brand/slug/variant SKU, exact category, activity and stock
  filters, newest/name/stock sorting, result range and20/50/100 local pagination.
  Current API already returns all products; these filters cover that full response,
  not just the displayed page. They do not reduce backend loading cost. Future
  server-side catalog paging should be separately contracted for large catalogs.
- Available stock filter/variant stock label excludes inactive variants and ignores
  parent stock for HasVariants products. No stock value is written or reallocated.
- Bulk price updates only use visible selected IDs, clear selection on page/filter
  change, show selection count and block duplicate pending requests. Existing
  bulk endpoint and body preserved; images/stock/variants are not rebuilt.
- Customers: fixed response mismatch (UI treated paged payload as array). Added
  typed PagedResult/row model, full server-side search/marketing-consent filter,
  page size/range, URL/back restoration, stale-read cancellation, retry and distinct
  no-match/empty/error states. False consent remains a real filter, not omitted.
- Backend optional query arguments in existing MerchantCustomersController, plus
  small read-only MerchantCustomerListFilter over the existing scoped query.
  Existing defaults, response, ordering, role and customer set are retained. This
  does not change consent, register accounts, send marketing, or expose passwords.
- Arabic labels and responsive table/form toolbar presentation in both screens.

## Validation and acceptance

Production Angular build passed with existing platform-home/carrier CSS warnings.
All14 merchant browser unit tests and23 backend regression tests passed. New
checks cover category/activity/SKU/active-stock filters, safe bulk IDs and duplicate
requests, paged customer envelope, false consent, filter reset, stale/error state,
SQLite search/count/paging and excessive input rejection.

Isolated production-build browser with mocked45 products/65 customers passed
EN/AR at1440/390: paging, filtering, cleared hidden selection, edit form retained
two gallery images, closing editor, customer page3/search/no-match/reset and no
document horizontal overflow. Arabic mobile screenshots inspected. QA script:
ignored `src/Shop.Api/obj/matgarak-audit-20261116/merchant-products-customers-qa.cjs`.
No production database or real customer/product writes used in these checks.

## Rollback and remaining work

Revert only this slice's products/customers UI, customer service type/query,
controller optional filters/adapter and translations to roll back. No schema or
data rollback. Preserve unrelated local work. No commit, push or deployment.
Detailed customer profiles, employee permissions, catalog import/export and broader
remaining management screens are later work; this slice does not claim them done.
