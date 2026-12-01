# Shipping and manual COD — 2026-11-15

Launch backlog item4. User explicitly selected two-stage customer collection/carrier remittance with direct merchant collection support. No carrier API, payment gateway, automated bank transfer, shipment label generation or accounting/profit report is included.

## Boundaries and preserved behavior

Application ShippingPolicy validates money, eligible fulfillment/payment behavior and limits. Infrastructure OrderShippingService owns the tenant-local read projection, serializable transaction, append-only ledger, version check and request fingerprint. MerchantShippingController only maps authenticated merchant HTTP requests and standard envelopes. Frontend adds order-shipping child and collections page to the existing merchant workspace.

Existing order states, stock deduction/restoration, checkout shipping/total, payment status, returns and manual refunds remain unchanged. Internal carrier cost never reprices a customer order. Failure reason is allowed only while Shipped, does not cancel/restock; permanent return-to-sender closure is not implemented by this feature. Merchant enters arbitrary carrier names/tracking, without fixed carrier lists.

## Money semantics

- Delivered Cash orders can record Collect (customer to carrier), Remit (carrier to merchant), Direct (customer directly to merchant). Partial receipts supported. Delivered alone creates no receipt.
- Expected customer amount = original order total; collected cannot exceed it. Carrier balance = collected minus gross settled. Remittance cannot exceed carrier balance; withheld fees range from0 to gross settlement. Net received = gross settled minus fees. Direct adds equally to collection and settlement, no fees.
- Actual shipping cost is separate operational data, not automatically added to withheld fees. Refunds remain a separate workflow, not netted into these gross collection balances. No historical receipts are fabricated from legacy payment/fulfillment fields.
- Corrections use linked negative reversal events; originals remain. Only original financial entries can be reversed once. Collection reversal cannot leave settled money unsupported; reverse related remittance first. References/reasons required; amounts derived from original entry on server.
- Currency always comes from the stored order. Paginated collection follow-up lists Delivered/Cash orders, filters currency/carrier, and never mixes currency totals.

## Integrity and schema

OrderShipments uses OrderId PK, carrier/tracking/cost and concurrency Version. OrderShippingEvents stores action, receipt/reference/reason, gross amount/fees, carrier snapshots, actor ID and UTC time; unique order/request key. Normalized command SHA256 rejects same-key/different-data; replay precedes version and cap checks. Client retains the same command key/version after a lost response, even after refreshing balances. Version and ledger commit atomically, without order/stock writes.

SQLServer uses update/range lock on the order's shipment before reading the ledger, then version check; serialization/unique conflicts map to409 even when nested by EF's transient-error wrapper. SQLite locking and PostgreSQL serialization conflicts also map to409. Unknown errors are not swallowed. An initial SQL concurrency test exposed an EF-wrapped deadlock; lock ordering and exception-chain classification fixed it, and19 tests then passed on actual SQLServer.

Additive schema: SQLite11, SQLServer3 (version1 and2 sequential upgrades), PostgreSQL migration20261115010000 and model snapshot. SQLServer DDL runs with qualified validated schema via admin connection; store runtime principals gain no CREATE permission. No old order rows, payment fields or money values rewritten. Backup/archive code discovers both new tables normally.

Rollback retains additive tables/ledger and requires schema3-compatible startup; earlier binaries intentionally reject newer versions. Do not delete finance events or downgrade version markers. Restore requires reconciliation of later writes, as in docs35.

## Routes

GET/POST `/api/merchant/orders/{id}/shipping`; GET `/api/merchant/collections?page=1&pageSize=20&currency=EGP&carrier=...`. POST takes version, GUID requestKey, action and action-specific fields. All routes require Merchant plus existing host/token/subscription enforcement; responses no-store. Existing details/list/status routes unchanged.

UI: `/merchant/orders/:id` forms/journal; `/merchant/collections` paginated follow-up. EN/AR, RTL, mobile, retry busy-state and error messages. Packing print includes carrier/tracking only, hiding internal balances, costs and controls.

## Evidence

- Angular production build, regression18 and infrastructure19 SQLite passed. Infrastructure19 actual SQLServer passed, including upgrades, simultaneous collection, reversals and no order mutations.
- HTTP564 on SQLite (`shop-security-dc843002facc4105bb35a2ae2594d47d`) and shared SQLServer (`shop-security-812421087aec4ee098f28ce1f029b15f`): shipment/failure reasons, partial collection/remittance/direct, fees/precision/caps, missing IDs, role guards and retries.
- Shared SQLServer tenant336 (`shop-security-ac8d4a14012140c6a31c25286a1c3c34`): peer-host token rejection, private carrier journal and collections isolation, existing backup restore rehearsal and subscriptions.
- Actual browser writes used only isolated shared SQLServer (`shop-security-02595c88cefe43b0a1864f9208fe4760`). Simulated committed receipt with lost network response, refreshed balances and retried: same key/version and exactly one receipt. UI remittance net and reversal reconciled. EN/AR1440/390px no horizontal body overflow/page errors; print finance hidden; collections mobile table scroll contained. Evidence in ignored src/Shop.Api/obj/shipping-*.
- PostgreSQL migration supplied, execution not rerun. Existing .NET7/library advisories remain. No commit/push/deployment authorized.

Local activation completed: both live MAXSYSTEM tenant schemas version3. Order counts2/8 and pre/post checksum aggregates unchanged; shipping journals remain empty (no live test finance entries). Existing merchant read-only shipping/collections requests returned successfully; final live EN/AR desktop/mobile/print QA passed. Launcher39108; verify PID/start identity before future process operations.
