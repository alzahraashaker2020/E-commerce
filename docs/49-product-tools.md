# Product tools — phase 1, 2026-11-17

Scope: merchant catalog CSV export, duplicate into an unsaved inactive draft,
and existing bulk activation/deactivation/base-price tools. Import with validation
preview is a subsequent phase, not a blind write operation.

Files: merchant-products component/template/styles/tests; catalog-export utility
and tests; Arabic dictionary. Backend bulk policy validation and its tests only
if required. Existing API routes/DTOs/database schema and quota enforcement stay.
Export uses the already authorized catalog response and an explicit column allowlist;
no cost/customer data. Export filtered results or visible selection with clear scope.
One row per variant, including inactive variants; parent stock is ignored for variants.
UTF-8 BOM, quoted cells, doubled quotes and formula-injection neutralization.

Duplicate reuses existing editor/create flow and subscription quota: new inactive
draft, empty slug/SKUs, zero product/variant stock, no IDs/original stock snapshots,
copied image arrays without mutations, no private costs or historical references.
Nothing is persisted until normal Save. No new ownership/auth semantics.

Bulk operations remain scoped to selected products on the visible page and require
catalog.manage. Activation controls product visibility, not individual variant flags.
Base price changes do not change variant prices. Quantity/cost are not bulk edited.

Acceptance: export scope/escaping/Unicode/formula protection/variant stock, duplicate
isolation and zero stock, no writes by readers, existing bulk pricing behavior retained,
Arabic/mobile controls. Build and targeted tests. Rollback: remove UI tools; no DB
rollback needed. No commit/push/deployment or original live data changes.

## Completed and verified

Implemented filtered/all-variant and selected-page CSV export, formula protection,
unsaved inactive duplication with zero stock/empty SKUs/no cost, and existing
bulk base-price/activation/deactivation API controls. Added application bulk
validation for negative prices and missing changes; valid existing contracts unchanged.
No schema changes. Categories/bulk variant prices are not introduced in this phase.

API/Angular production builds passed;9 targeted Angular checks passed. A real
SQLite and a real isolated SQLServer test each verified bulk visibility/base price
preserve variant IDs/prices/flags/quantities, images, private cost and inventory
ledger (no false stock movement). Mocked Chrome EN/AR1440/390 checked actual CSV
download/privacy, unsaved copy/zero stock, bulk visibility payload, read-only
controls and no document overflow; Arabic screenshot inspected. Existing dependency
and unrelated stylesheet warnings remain. No live data writes/commit/push/deploy.

Next phase: CSV import with schema/template, explicit create/update scope, row-level
validation and preview, stable variant matching, quota/permission/tenant enforcement,
replay protection and transaction tests before persistence. Export is currently a
readable catalog report, not a promise of a round-trip import format.
