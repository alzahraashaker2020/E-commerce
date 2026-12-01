# Merchant order details — 2026-11-15

Launch backlog item3 only. Merchant `/merchant/orders/:id`, API `GET /api/merchant/orders/{id}`. Existing list/status routes/envelopes unchanged. No shipping integration, payment collection or tax invoicing added.

## Responsibilities

MerchantOrdersController retains authorization/HTTP envelopes. MerchantOrderDetailsReader is a read-only tenant projection exposing explicit DTOs, never Customer entities, password hashes or tracking proofs. Purchase snapshots supply names, dimensions and money. Current variant gallery/image then product gallery supplies images; missing images have a fallback. Historical image snapshots were not previously stored. Registered customer contact comes from the current profile when guest fields are absent.

English/Arabic responsive screen includes contacts/address, lines, totals, payment method/state, configured status selector, chronological history and print packing summary. Print hides navigation, status controls/history. This is not a tax invoice.

OrderStatusEvents captures previous/new status names and UTC time inside the existing fulfillment transaction. Stock/email failures roll back events; repeated identical updates produce no extra event or stock deduction. No actor attribution is claimed. Existing orders keep creation/current status, without fabricated historical transitions.

## Persistence and rollback

Additive entity/table with OrderId FK, status-name snapshots, UTC timestamp and order/time index. SQLite version10 uses existing backup-before-upgrade; PostgreSQL migration20261115000000; SQLServer version2. Version1 SQLServer upgrades transactionally using explicit validated schema identifiers through an admin connection. Tenant connections never gain CREATE TABLE. Existing rows, totals, status and stock are not rewritten. Live MAXSYSTEM schemas verified version2.

Rollback must retain history and a compatible version2 startup: former SQLServer version1 binaries intentionally reject version2. Do not drop history or reset versions in normal operations. Restore must reconcile subsequent writes as documented in35.

## Verification

- Angular production build passed; regression18 passed including immutable purchase data after product edits, variant-image precedence, no tracked entities/writes, missing orders.
- Infrastructure12 passed on SQLite and12 on isolated SQLServer: successful/replayed transitions and stock, rollback on stock/email failures.
- HTTP491 passed on SQLite and491 shared-schema SQLServer: totals, roles, no-store, missing orders and history.
- Shared-schema tenant chain324 passed, including foreign-host tokens, overlapping numeric IDs and backup restore rehearsal.
- Browser EN/AR at1440px/390px: no horizontal overflow or page errors; print navigation hidden/details visible. Existing live kids order5005 read only; no live test orders/status changes.
- PostgreSQL migration supplied; PostgreSQL execution not rerun. Existing .NET7/package warnings unchanged.

Evidence: ignored src/Shop.Api/obj/order-details-*; isolated runs shop-security-90ea1216875c42d59c52f3317a40d1c1 (SQLite), shop-security-8c2c3aa0e3d9464b8e3bf37fe6c22ec2 (SQL details), shop-security-f03c1f08b79641c5b2244f617f7e1141 (SQL isolation). No commit/push authorized for this feature.
