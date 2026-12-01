# Carrier directory and dispatch portal — 2026-11-15

User approved both merchant invitations and carrier applications, with one platform-managed carrier account serving multiple stores. Implements central ShippingCompanies accounts and tenant-local dispatch/quotes/history, without copying customer orders to the platform database.

## Responsibilities and access

Platform ShippingCompaniesController manages explicit company DTO projections, password hashing, active state/version and session stamp. CarrierRegistrySchema adds only ShippingCompanies to the platform registry; existing operator/customer/merchant tables and bootstrap credentials are unchanged. Account edits rotate the carrier stamp; deactivation/reset revokes future authenticated requests. No default carrier account or email invitation is created.

Carrier tokens have only Carrier role, carrier_id and carrier_stamp, with no store_id. Authentication validates the active central company on every carrier request. Carrier tokens cannot authenticate merchant/platform/customer endpoints; existing token/store/security-stamp branches stay unchanged. Carrier API paths bypass storefront host resolution only inside SaaS and do not resolve ShopContext from caller-supplied keys.

Application CarrierPolicy/contracts define commands and workflow vocabulary. Infrastructure CarrierDispatchService resolves registered Active store IDs to server-configured StoreConnections, creates scoped tenant contexts, filters assignments and produces explicit projections. Merchant source ID always comes from StoreScope; carrier source IDs are registry-validated and job lookup runs in that tenant. No browser can supply a connection string/schema/company identity for authorization.

## Workflows

- Publish requires Confirmed/Processing/ReadyToShip order and no active dispatch. Pickup region/address/phone and package count are required. Direct invitation selects an active company and merchant-agreed fee in order currency; company accepts/declines. Open publication permits companies to apply/withdraw a quote; merchant selection accepts one company at the submitted fee. Company application constitutes willingness to perform that quote.
- Before assignment, projections expose store name, pickup/delivery region and package count, plus own quote or invited fee. They omit customer contacts, order number/items/total, pickup address/phone, merchant instructions and history. Companies never receive competitor quotes. After assignment, the selected company receives required pickup/customer details, item snapshots and current outstanding COD derived from the existing receipt ledger. It still must reconcile the amount with the merchant before collecting.
- Merchant marks Shipped in the existing fulfillment flow before the company can confirm Pickup. Company can report failed attempts with a reason and report delivery after pickup. These are dispatch reports only: no order/status/stock/payment/receipt mutations. Merchant reviews, confirms Delivered and reconciles cash separately. After independently confirming delivery, merchant can Close any active assigned dispatch, including when the company omitted a report.
- Merchant can cancel Offered/Accepted dispatch before pickup, then republish. Cycle increments invalidate previous bids. No reassignment/cancellation after pickup is provided here. Cancelled source orders immediately hide customer contacts; cancelled/closed dispatches expose summary only. Removing future access cannot retract information previously read or copied.
- Company coverage is descriptive, not automatic geography eligibility. A suspended store is unavailable in the carrier portal. Suspended carrier assignment after physical pickup needs operator/merchant coordination; this release does not silently reassign physical custody.

## Integrity and persistence

Tenant CarrierJobs has unique OrderId, mode/state, selected/invited carrier IDs, pickup fields, fee, cycle and concurrency version. CarrierBids is unique per job/cycle/company. CarrierJobEvents is append-only, unique per job/request key, with actor, normalized request SHA256 and UTC time. Replay is checked before version/transition gates. Client retains request identity for a failed network response; stale-version conflicts require refresh. SQLServer locks the job row/range before journal/version reads; serialization/unique conflicts map to409 through nested EF wrappers. Concurrent bid selection tests prove one winner.

SQLite version12, SQLServer version4 and PostgreSQL migration20261115020000 add three tenant tables; ShippingCompanies is an idempotent platform addition. Store DDL uses qualified validated schema via existing admin upgrade; runtime tenant principals retain no CREATE permission. No existing order rows, prices, stock or financial ledgers are rewritten. Platform metadata and tenant job transactions are not combined: company registry writes are central only, job mutations tenant-local only. In-flight requests already authenticated before a company suspension can complete; new requests are rejected.

Standalone retains manual shipping/COD. Central carrier API/portal and merchant dispatch discovery are unavailable there. Global company registry is not packaged in a standalone merchant export. Restore of tenant assignments and central identities should be reconciled if snapshots were taken at different times. Rollback retains new tables and needs version4-compatible startup; older SQLServer binaries intentionally reject newer schemas. Never discard dispatch history to downgrade.

## Routes and UI

Platform `/platform/shipping-companies`; API GET/POST `/api/platform/shipping-companies`, PUT `/{id}`.

Carrier `/carrier`; POST `/api/carrier/auth/login`, GET `/api/carrier/jobs?storeId=...&page=1`, GET/POST `/api/carrier/stores/{storeId}/jobs/{id}`.

Merchant details `/merchant/orders/:id`; GET `/api/merchant/shipping-companies`, GET/POST `/api/merchant/orders/{id}/dispatch`. Existing order/list/shipping routes/contracts remain intact. Private responses are no-store; tokens are attached only to the matching API route family. Login uses existing account rate limiter. EN/AR and narrow screens use the management theme; carrier shell does not expose merchant navigation.

Discovery currently scans active registered store contexts, applies company visibility filters, then returns pages of20. Intended for the current small rollout; large tenant counts need a measured central discovery index/read model before claiming broad performance readiness. No driver accounts, GPS, carrier API/webhook integration, labels, automatic customer messages or bank settlement is included.

## Verification

- Existing regression18 passed. Infrastructure22 passed on SQLite and actual SQLServer, including open-bid race, direct acceptance replay, privacy revocation and no order/cash mutations. Added cancelled-order privacy and independent-merchant-close edge cases: SQLite23 and final SQL carrier-specific4 tests passed.
- HTTP635 SQLite (`shop-security-23a44e1250ad484a8022a78e6ead7cb7`) and shared SQLServer (`shop-security-2c6d050035ad409c81b0d841188a9b8c`): both modes, private fields, roles, company suspension and idempotency.
- Shared SQL carrier/tenant358 passed (`shop-security-1a051150a2d34cd580bd9e89dfebcf05`): one global account, wrong source-store job404, peer merchant denial, source-aware discovery, existing backups/restore and session revocation. Initial parallel fixture creation timed out before API start; sequential rerun passed without changing assertions.
- Browser isolated SQL fixture `shop-security-b91b5ba2e530425eace848b8222da458`:639 HTTP plus actual admin company creation, merchant invitation, company login/accept/pickup/failure/delivery report, merchant close and PII revocation. EN/AR1440/390px: no horizontal overflow or page errors. Screenshot review completed. Initial browser assertion exposed unfriendly English state labels; shared human labels fixed it and rerun passed.
- Angular production build passed. User guide now27 chapters with carrier role. PostgreSQL migration supplied, not executed here. Existing framework/library warnings remain. No live demo companies/dispatches were created by tests; no commit/push authorized.

Activated locally: launcher14064 (verify identity before future process actions), MAXSYSTEM schemas version4. Read-only platform directory returned0 companies, carrier UI HTTP200, both live job tables empty. Before/after activation order counts3 kids/8 default and checksum aggregates803397771/1884030321 matched. The kids count had increased during user activity before activation; it is not a test order created by this feature. No live carrier account, dispatch or financial entry was added. Final regression18 and UI production build passed; cancellation/independent-close SQL tests4 passed.
