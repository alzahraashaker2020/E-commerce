# Catalog CSV import — 2026-11-17

Pre-phase contract: create-only, max1MiB/200 data records/100 products, explicit
template and existing store-local category/size/color IDs. Product key becomes
unique slug and groups variant records. Never update/overwrite existing products,
auto-create reference data, import cost or publish products. Existing CSV export
is a report; this importer has a separate documented template.

Files/responsibilities: Application/Catalog CSV parser and pure validation; shared
new-product construction from ProductManagementService; Infrastructure/Catalog
preview/reference validation and atomic serializable commit with inventory writer;
DAL supplemental CatalogImportReceipts schema SQLite16/SQLServer8/Postgres additive
migration (no existing data edits); merchant import API/controller/permission rule
and DI; Angular import page/route/link/translations/tests. No existing API contract
or auth semantics change. catalog.manage required for metadata/preview/commit.

Preview performs no writes. Commit repeats all checks against current DB, currency
and current product quota under transaction. A durable store-local UUID receipt
binds request hash and result; same key/file replays, different contents conflict.
All products, variant IDs, stock opening movements and receipt commit together.
Image references are HTTPS or this store's own uploads, never downloaded by server.
No mixed-currency guessing. Existing slugs and SKUs, duplicate dimensions, unknown/
inactive references, inconsistent grouped rows and invalid numeric values reject
the entire file. Product/variant cost remains unknown. Rollback retains new receipt
table; disable import UI/API to roll back functionality without dropping data.

Acceptance: robust quoted CSV/Unicode/line breaks/size limits, exact variant grouping,
reference and quota revalidation, all-or-nothing rollback, replay/conflicting reuse,
tenant/permission isolation, preserved existing stock/cost/data, EN/AR/mobile UI.
Verify on isolated SQLite/SQLServer stores and mock browser; no original data reset,
commit/push/deploy. Import updates and XLSX parsing are outside this phase.

## Delivered usage

Products → Import products (`/merchant/products/import`):
1. Download the dedicated import template and expand store-local reference IDs.
2. Edit sample records; keep UTF-8/comma format, headers and decimal-point prices.
   Limits:1MiB,200 data records,100 products; each image list up to20 URLs.
3. Repeat Product key (the new slug) for a product's distinct size/color rows.
   Product name/category/base price/brand/product images must match across rows.
   Simple products have one row, blank size/color/SKU/variant price/image columns.
4. Choose CSV → Preview file. Errors identify CSV record number (header counts1;
   a quoted multiline field still counts as one record). No database writes occur.
5. Save imported drafts. Products stay inactive, stock is recorded once as opening
   inventory, costs remain unknown. Review and activate using existing Products tools.

Image lists use `|`; HTTPS references or `/uploads/stores/{current-store-id}/...`
are accepted, without server downloads. The importer does not upload image files.
It does not import descriptions, costs, existing IDs/updates or XLSX workbooks.
The catalog export report has a different purpose and is not an import template.

If a save response is lost, retry on the same screen: the same UUID/hash is retained.
The durable store-local receipt returns the original product IDs, even if the quota
subsequently decreases. Reusing a key for another file conflicts. A new key cannot
overwrite existing slugs/SKUs. On reload/re-upload of a completed file, duplicate
errors are expected; verify Products instead of changing keys to force duplication.

## Verification and release notes

API/production Angular builds pass.329 application tests,46 SQLite infrastructure
tests,38 regression tests and29 SQLite schema assertions pass. Four focused real
SQLServer tests cover atomic commit/replay, current quota/currency/reference checks,
injected later-product rollback and concurrent retries. An EF-wrapped SQLServer
deadlock is mapped to a safe retry conflict after rollback, without enabling global
automatic retries or changing existing catalog workflows.

Real HTTP:576 checks on isolated SQLite and576 on isolated shared MAXSYSTEM SQLServer,
including preview/no-write, new inactive products/variants, opening stock actor and
unknown costs, replay/original IDs, key/content conflict, invalid data/currency,
permission/tenant denial, and backup/verified restore with receipts. Existing stock,
cost, orders, staff and tenant regression checks remain.37 Angular merchant checks
pass; mocked Chrome EN/AR1440/390 verifies template download/upload, invalid preview,
variant display, stable-key retry, success/read-only guards and no document overflow.
Arabic screenshot inspected. PostgreSQL migration SQL is checked offline, no live PG.

Configured startup applies SQLite16/SQLServer8; upgrade only adds a receipt table.
Old archives without it restore with an empty receipt table; imported slugs/SKUs
still protect previously restored products from duplicate creation. New archives
include receipt rows and hashes. No original live database/public demo changes or
deployment/commit/push. Existing .NET7/JWT/AutoMapper and unrelated CSS warnings remain.
