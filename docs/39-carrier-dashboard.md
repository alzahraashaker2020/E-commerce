# Automatic carrier opportunities and dashboard — 2026-11-16

User explicitly requested that shipping companies see all orders available for shipping, with limited details and a polished dashboard. This extends docs38; company assignment still requires merchant approval.

## Eligibility and privacy

Confirmed, Processing and ReadyToShip orders in active stores appear automatically when no CarrierJob exists and no manual OrderShipment carrier/tracking assignment exists. Pending/Paid-only/Shipped/Delivered/Cancelled orders do not become automatic opportunities. Existing direct invitations remain visible only to invited companies; assigned jobs remain company-scoped. A cancelled dispatch is not automatically reopened, even while its order is still ready.

Discovery is read-only. It projects an ephemeral `order-{id}` handle scoped to the registered store, version0, Open/Offered, with no database insert. Public response contains store name, pickup/delivery area, pricing currency and known parcel count only. Unknown pickup/parcel data is explicitly null/unspecified, never inferred from item quantities. Customer name/phone/address/email, original order number, products, totals, pickup contacts and private instructions remain absent until approved assignment.

First Apply atomically creates one tenant-local CarrierJob plus the carrier's bid/event, with unknown pickup contacts/count. Concurrent first interests serialize on the existing order-key range lock; one succeeds and the stale request refreshes. Synthetic URLs resolve to the real job after creation, preserving replay fingerprints after a lost response. No claim of physical shipment assignment follows from applying.

Merchant sees interest in order details and must Prepare pickup city/address/phone/parcel count before SelectBid. Preparing retains bids and does not change price, fulfillment, stock or finance. Selected company receives private data only after merchant approval. Existing manual publication/direct invitation, cancellation, closed-state revocation and carrier-report rules remain intact. Quotes may be withdrawn/reapplied before acceptance as before.

## Dashboard

Same `/carrier` route; management theme, dark green hero, four KPI cards, navigation, opportunity cards, region/store filters and paging. Views: opportunities, applications awaiting merchant, active assignments, completed dispatches and all activity. KPI counts derive from real eligible/authorized rows and match the selected region/store filters, independent of the current tab. Active includes delivery-reported jobs awaiting closure; completed means merchant-closed, not merely a carrier report. Follow-up failures count current failed assignments, not historical attempts. No financial amounts across currencies are combined.

GET `/api/carrier/jobs` adds `view` and `area` while retaining existing fields/default `all`. Response adds dashboard and storeOptions; page is clamped after filtering. Prepared/public jobs gain needsPickupDetails/isAutomatic; existing published parcel counts remain integers, automatic unknown count is null. Existing canonical GUID routes work; automatic handles remain subject to current eligibility/visibility checks on every read/action. No schema, migration, package, role, token or existing public order contract changes.

Discovery still scans active store contexts as documented in38; a central discovery index remains a measured future scale task. This feature deliberately authorizes sanitized default visibility for ready/unassigned orders, based on the user's new request. The prior explicit-publishing workflow is preserved for invitations and pickup coordination.

## Verification and rollout

- Carrier infrastructure tests7 passed on SQLite and actual SQLServer, including new read-only automatic discovery, privacy, manual-assignment exclusion, changed eligibility, replay, preparation gating and concurrent first interest. Existing selection/privacy tests retained.
- HTTP678 passed SQLite (`shop-security-2eced9702baa4db0b42aa4021680db1c`) and shared SQLServer (`shop-security-4959229e5ce743469a538b59550db743`). Covers overview/filter counts, application/active views, merchant preparation, no automatic cancellation reopening and private data.
- Browser721 HTTP plus actual company Apply, merchant Prepare/SelectBid, revealed contacts only after approval, area filter and KPI matching. Final isolated SQLite fixture `shop-security-1aa96b6a81594289bee07444692be6c2`; EN/AR1440/390px and actual document language/RTL verified, no page errors or horizontal body overflow. Final screenshots visually inspected. Initial UI assertion checked before filter response/render; test now waits for the matching response and result. An initial locale fixture forced English on reload; corrected before final Arabic verification.
- Backend/frontend builds passed. Component CSS currently exceeds the6kB warning budget (within10kB error budget); no budget was increased/suppressed. Existing framework/package advisories unchanged. PostgreSQL execution not rerun; no schema change here.

Rollback requires handling any newly received incomplete-pickup jobs before reverting to an older dispatch implementation: older code did not provide Prepare or its assignment guard. Do not discard bids/events or change schema versions. No live demo data/companies/dispatches created; live discovery tests are read-only. No commit/push/deploy authorized.

Activated locally, launcher23276 (verify PID/start identity before later process actions). Carrier page200, anonymous jobs401. Before/after live order counts3/8 and checksums803397771/1884030321 unchanged; directory retained the user's1 company and both job tables remain empty. No migration or test registration performed. Final regression18 and production UI build pass; CSS warning is7.79kB vs6.14kB (below10kB error threshold).
