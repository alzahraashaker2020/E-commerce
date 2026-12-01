# Inventory movement ledger — 2026-11-17

## Before implementation

User authorized stock movement recording. Add an append-only, per-store ledger
from activation onward; do not fabricate past movements or reset current stock.
Existing confirmation timing, cancellation restoration, return inspection,
product/variant identifiers, API contracts and tenant boundaries remain intact.

Files: DAL InventoryMovement model + ShopContext mapping + additive schema
(SQLite14/SQL Server6/PostgreSQL migration/snapshot); Application Inventory actor
interface; Infrastructure InventoryMovementWriter; existing catalog persistence,
fulfillment store and returns store; API actor adapter, registration, read-only
merchant movements endpoint; Angular ledger screen, routes/navigation/Arabic;
transaction/concurrency and isolation regression checks.

Responsibilities: infrastructure records stock mutations inside their existing
transaction; application transition policies remain unchanged. Catalog saves gain
an explicit transaction when needed so stock + ledger commit together. New EF
stock concurrency tokens prevent a tracked catalog save from overwriting stock
changed by a concurrent order after load. ExecuteUpdate paths read the resulting
balance under their held transaction lock; before = after minus signed change.
No FK that deletes history with products/variants; IDs and labels are snapshots.

Movements: opening quantity for newly created stocked rows, catalog adjustments,
removal of stocked catalog rows, confirmation deduction, cancellation restoration,
and inspected-return restoration. Zero quantity changes do not create movements.
Repeated no-op status/return actions must not create duplicate ledger entries.
Only catalog.view may read the ledger; no edit/delete movement API. Actor comes
from authenticated server context, never a client-supplied username. Existing
catalog stock edits retain their behavior and get an explicit generated reason.

Acceptance: before + delta = after, no negative recorded stock, correct product/
variant/order/return references and actor snapshots, history survives catalog
deletion, no ledger rows on failed/rolled-back changes, sufficient/insufficient
stock and repeated/concurrent order/return checks, separate tenant histories,
EN/AR and mobile pagination/search/filter states. Read API is uncached and paged.
No cost/valuation or inventory reconstruction from a fictitious zero baseline.

Rollback: retain new history table; revert ledger recording/UI only in a reviewed
release, never delete history or downgrade schema destructively. No live database
reset, commit/push or deployment. Test all changes on isolated data first.

## Implementation completed

Ledger kinds are Opening, CatalogAdjustment, CatalogRemoval, OrderDeducted,
OrderCancelled and ReturnRestocked. OrderDeducted intentionally covers the existing
first stock-consuming transition (Confirmed, Processing, ReadyToShip, Shipped or
Delivered); reason snapshots also include the target configured status name.
Existing transition policy was not changed to require visiting Confirmed first.
Cancellation restoration now also checks integer overflow instead of risking an
out-of-range balance. Inactive flags/price/name/image changes alone do not create
quantity movements. Removing a stocked catalog row records its quantity leaving
that bucket and preserves the audit after deletion. Variant changes are separate
from the product-level bucket, including correct handling of HasVariants switches.

`InventoryMovementWriter` captures tracked catalog changes, lets EF allocate new
IDs, then saves audit rows under the same explicit transaction. Existing create
transactions are reused; update/delete/bulk create an owned transaction only when
none exists. Raw stock update paths record after-update balances while holding
their transaction lock. Ledger failure rolls back stock; later order/return/email
failure rolls back both stock and ledger. No new ledger entries are generated for
seed/import/direct SQL history, and zero quantity changes are skipped.

The editor accepts an optional500-character StockChangeReason. New frontend sends
optional ExpectedStockQuantity snapshots for product and existing variants. A
stale snapshot returns409 before any save; stock concurrency tokens also guard
changes occurring after the server load. Older API clients may omit the optional
snapshot and retain their previous absolute-adjustment semantics, while still
being audited. Image-verification retry updates expected stock to the confirmed
server response, so a saved product with an image mismatch can retry safely.

## Read API and UI

GET `/api/merchant/inventory/movements` is read-only, uncached, tenant-scoped and
paged; search covers product/variant/SKU/order/actor/reason, plus kind, productId,
variantId and UTC dates. Filtered count precedes paging; timestamps/ID give a
stable order. Invalid filters, reversed dates and overflow page offsets reject.
No update/delete ledger endpoint. Snapshots have no catalog/order FK so deletion
cannot silently delete history. DB constraint enforces nonnegative before/after,
nonzero delta, and before + delta = after.

Navigation: Products & inventory → Inventory movements. Each product row links
to its own filtered history. History page restores URL/filter/page state, handles
empty/no-match/error separately, includes per-variant labels and signed change,
and works in EN/AR and mobile with a scrollable table. catalog.view controls access;
order links render only with orders.view. Ledger contains no customer address,
email, phone, payment details or password. Actor is a server identity snapshot.

## Verification

- Production Angular build passed; existing platform/carrier CSS warnings remain.
-22 frontend checks passed, including ledger paging/filter/error and original
  product/variant stock snapshot payloads. Browser QA at1440/390 EN/AR passed
  paging/back/type/search/no-match/failure, absence of unauthorized order links,
  no document overflow; Arabic screenshots inspected.
-309 application checks passed;32 backend regression checks passed, including
  filtered ledger query/immutable read permissions and offline PostgreSQL SQL.
-34 infrastructure checks passed on SQLite, including8 dedicated ledger cases:
  opening/adjustment/deletion snapshots, generated variant IDs and SKU/labels,
  catalog/confirmation ledger-write failure rollback, replay-safe confirmation/
  cancellation, server-load concurrency conflict, stale editor conflict, and
  inspected return replay protection. Existing order/return rollback assertions
  were extended to require no leftover ledger rows; none were removed.
-11 SQL Server transactional checks passed in generated isolated databases,
  covering the initial7 ledger cases and existing order/return rollback scenarios.
  The later editor snapshot check was also exercised by the shared SQL HTTP suite.
-463 real HTTP checks passed on SQLite and463 on shared SQL Server MAXSYSTEM,
  including additive startup upgrade to schema6, direct owner and employee stock
  edits, read-only denial, before/delta/after and reasons, confirmation/cancel/
  return replays, stale variant editor409, deleted-product history, tenant isolation,
  and ledger-enabled backup/isolated restore. Quota fixture was expanded through
  normal plan assignment after earlier tests intentionally limited products to1.
-655 HTTP checks passed for existing product galleries/order details/shipping/COD/
  carriers/privacy/idempotency/suspension.24 SQLite schema assertions passed for
  repeat/concurrent startup, backups/restoration, preservation and failed upgrades.
- PostgreSQL migration SQL generated and checked offline; live PostgreSQL was
  not exercised. Existing .NET7/package advisories remain release blockers.

All tests used temporary files/generated databases. The user's original Matjark
DB and separate public demo were not changed. Restart the local API/frontend to
use the feature and apply configured additive startup upgrades. Do not mix old
and new backend processes against the same store during upgrade. No commit,
push or deployment. Ignored UI QA: Shop.Api/obj/matgarak-audit-20261116/
inventory-movements-qa.cjs. Automated HTTP checks: tests/inventory-movement-checks.ps1.

Not included: valuation/cost accounting, CSV export, historical reconstruction,
warehouse transfers, or a separate adjustment API. Existing product stock edits
are the adjustment entry point, with an optional reason. Direct database edits
outside the application do not pass through these audit writers.
