# Product cost and profitability — implementation phase, 2026-11-17

## Before implementation

User authorized cost and profitability. Manual nullable unit cost per simple
product or individual variant, recorded in the store currency. Null means unknown;
zero means an explicitly free unit. No weighted-average/FIFO/FX assumptions.
Capture unit cost/currency/time exactly once at the existing first stock deduction
(confirmation or subsequent first stock-consuming status), in its transaction.
Do not backfill already-consumed orders from today's cost or freeze an unknown
cost later when edited. Existing checkout/public DTOs never expose cost.

## Planned files and responsibilities

- DAL Product/ProductVariant: UnitCost, CostCurrencyCode, CostVersion; OrderItem:
  UnitCostSnapshot, CostCurrencySnapshot, CostCapturedAtUtc. ShopContext mapping,
  SQLite15/SQL Server7 upgrades, PostgreSQL migration/snapshot: additive nullable
  cost fields, zero concurrency revision, no destructive data operations.
- Infrastructure fulfillment store captures historical cost under stock transaction.
- Infrastructure cost reader/writer plus API merchant product-costs controller:
  isolated cost permission, validated currency/decimal/revision, no stock mutation.
- Application profitability policy: explicit delivered-order gross merchandise
  margin, recorded refunds/restocked cost reversal and incomplete-data states.
- Infrastructure profitability reader: tenant/date/currency-bound read model,
  report totals + paged orders; returns/outbox raw-table adapter keeps legacy schema.
- API report controller/DTOs and global permission catalog/filter: costs.view,
  costs.manage and profitability.view independent of catalog/order read permissions.
- Angular cost editor/report + guards/nav/Arabic, optional product-row cost link.
- Focused policy, transaction, privacy, currency/concurrency, SQL/HTTP/browser tests.

## Metric contract and ambiguity handling

Report is an order-placement-date cohort, current state at read time, delivered
orders only, one currency per report. Existing sales/overview contract stays intact.
Merchandise revenue = subtotal minus discounts. Recorded product refunds reduce
that revenue. COGS = historical unit cost times (sold quantity minus actually
restocked return quantity); damaged/non-restocked returns retain consumed cost.
Gross merchandise margin excludes tax, customer shipping charge, carrier shipping
cost/withheld fees, overhead, marketing and bank/payment fees. It is not net profit
or collected cash. No automatic addition of shipping cost and remittance fees,
which the current system explicitly treats separately.

Received returns awaiting recorded refund make margin incomplete until settled;
no temporary profit increase from returned stock without a settled refund. For
tax-bearing refunded orders, do not guess refund tax allocation: margin incomplete
with reason. Unknown/mismatched historical costs also make margin incomplete.
Show coverage and known-order margin separately, never present a partial margin
as the full total. Older already-consumed orders remain unknown. Cancelled/pending
orders do not count as completed sales. No changes to fulfillment/refund behavior.

Acceptance: frozen costs survive later catalog edits, replay and cancellation;
rollback on fulfillment failure removes cost capture too; unknown stays unknown;
zero is valid; no mixed currencies, no cost leak to storefront/customer/catalog
staff, read-only cost permissions cannot write, stale revision409, correct discount/
partial return/restock/damaged-return/tax/unknown calculations and EN/AR/mobile UI.

Rollback retains new fields/history; reviewed release can disable cost/report
features without changing stock or public routes. No commit/push/deployment or
live data reset. Tests use isolated stores/databases before normal startup upgrade.

## Delivered implementation and usage

Implemented the planned boundaries above. Open `/merchant/costs` (Products &
inventory → Product costs) to record a product's acquisition cost, including each
size/color separately. Product rows offer a product-filtered link. Blank means
unknown; entering zero explicitly records a zero cost. Save checks the row's
revision and active store currency; a stale editor receives409 and must refresh.
Changing selling price/stock through the existing catalog editor preserves cost.
Cost writes do not create inventory quantity movements.

Open `/merchant/profitability` (Overview → Product profitability). Filter by order
placement dates in UTC, historical order currency and order number. Totals cover
the entire matching set, while order rows are paginated. Expand an order for its
frozen unit costs, quantities, actual restocked quantities and capture dates.
Existing order/customer/product endpoints retain their public DTOs. The report
does not include customer contact/address details, and order-detail links require
orders.view. Cost/report responses use Cache-Control: no-store.

Owners retain full access. Staff roles can separately grant costs.view,
costs.manage (includes view), and profitability.view. Catalog, orders and old
reports permissions do not grant these new financial permissions. The editor and
report are translated to Arabic and support narrow screens with scrollable tables.

SQL Server schema archives from before this feature can still restore: only the
new cost columns may be missing, defaulting to unknown and revision0. Unrecognized
or missing core columns still fail and roll back. SQLite old backups upgrade
additively. No historical profit or current cost is fabricated during restoration.

## Verification

- API and production Angular builds pass; existing .NET7/JWT/AutoMapper advisories
  and unrelated platform/carrier stylesheet budget warnings remain.
- Application policy tests:321 passing, including discount, unknown/zero/loss,
  partial/full/damaged returns, unsettled refunds, tax allocation and partial totals.
- Infrastructure:41 SQLite checks and7 focused SQL Server cost checks cover currency,
  revision/concurrent editor, exact variants, captured-unknown/legacy orders,
  frozen cost and replay, currency/date/paging and rollback. SQL Server additionally
  imports a pre-cost archive and rejects a missing core field without data loss.
- Real HTTP checks:530 shared SQL Server/MAXSYSTEM and530 SQLite; cost privacy and ignored generic product input,
  frozen confirmations/delivery replay, return/refund, permission denial, tenant
  isolation and verified backups. All use generated isolated test data.
- Angular merchant checks:28 passing; Chrome mocked-API visual QA EN/AR1440/390:
  save/exact variant/revision, pagination/back, read-only controls, guard redirect,
  unknown-profit state, loss display and no document overflow. Screenshots inspected.
- Regression suite:35 passing, including privacy/permission checks and offline
  PostgreSQL migration SQL. Live PostgreSQL is not tested.

Normal restart applies the configured store's additive upgrade. The original live
Matjark database and public demo were not changed. No deployment, commit or push
was performed. Never run
an older backend concurrently with an upgraded store. Keep a verified pre-release
backup as part of normal deployment procedures.

## Explicit limitations

This is manual acquisition cost and delivered-order merchandise gross profit,
not an accounting ledger, inventory valuation/FIFO/weighted average or net profit.
There is no FX conversion, overhead ledger, purchase receipt costing or shipping
margin allocation. Tax-bearing refunds remain incomplete because merchandise/tax
allocation is not stored. Received returns remain incomplete until refund recording
(including an explicit zero refund where appropriate). Old already-consumed orders
remain unknown. Costs and return state are read from current committed records;
the report is a current operational view, not a closed accounting period.

The report currently loads the entire date/currency cohort to calculate correct
coverage and totals before pagination; narrow the period for large stores. Moving
this to a database aggregate/export job is future scalability work, with the same
metric contract. Current manual-cost changes are operation-audited; a dedicated
purchase-cost history/valuation ledger is a separate future feature.
