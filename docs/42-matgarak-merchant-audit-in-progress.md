# Merchant reference audit — INCOMPLETE

Update 2026-11-16: the user subsequently supplied a ZIP containing 33 PNGs.
All originals were reviewed: 32 meaningful interface captures and one tiny crop.
The repository-backed screenshot comparison, evidence index, proposed permissions,
and prioritized implementation plan are now in
[the Arabic merchant report](reports/MATJARK_MERCHANT_GAP_REPORT_AR.md), with a
[readable RTL HTML version](reports/MATJARK_MERCHANT_GAP_REPORT_AR.html).
That report supersedes the preliminary screenshot gap analysis below. The live
authenticated interaction audit remains incomplete; screenshots do not verify
saving, backend authorization, calculations, or third-party integrations.

Date: 2026-11-16. Requested scope: inspect the user's authenticated Matgarak
merchant account screen by screen, then compare it with this repository.
This is a preliminary evidence log, **not a completed competitor audit**.
No credentials, account contact information or screenshots are stored here.

## Access and blocker

Selected the existing Chrome window titled Matgarak. The requested profile URL
was already authenticated; no password entry or login submission was needed.
Read the profile and navigation through Windows accessibility and its screenshot.
Profile exposes full name, phone/country prefix, email, language, password controls,
cancel/save, and a trial-end notice linking to subscription. No fields changed or
saved. The password-change workflow was not tested.

The next navigation action had an unknown outcome because `get_window_state`
timed out. Refreshed the selected window once; state capture timed out again.
The alternate provided computer-use binding also timed out. Stopped UI actions;
no stale indexes/coordinates reused. No settings, orders or products were saved.
Only one actual screen has been inspected. Menu presence is NOT proof of the
feature's behavior, completeness, subscription availability or quality.

## Screen inventory and repository comparison

| Reference screen/section | External evidence | Our current implementation | Work to assess/plan |
|---|---|---|---|
| Profile settings | Screen inspected, controls visible | Customer profile exists; no dedicated merchant profile route/controller found | Merchant identity/contact/language, validated password change and session handling |
| Subscription | Menu link observed; not opened | Merchant subscription read view, platform-managed plans/activation | Renewal/change requests, expiry notices and clear limits; keep payment account dependency explicit |
| Invoices | Menu link observed; not opened | No dedicated merchant subscription invoice area found | Billing ledger/receipts and invoice requirements; distinguish subscription invoices from packing slips |
| Home/dashboard | Menu link observed; not opened | Merchant sales overview, inventory signals | Operational summary, recent orders, setup checklist, clear actions |
| Analytics | Menu link observed; not opened | Basic sales totals/top products/date window | Correct revenue definitions, collected cash vs order value, cancellations/returns, charts/export |
| Products submenu | Parent menu observed; not expanded | Products/variants/multi-image gallery/categories/sizes/colors/inventory | Inspect reference subpages; assess search/import/export/bulk editing/media UX |
| Customers | Menu link observed; not opened | Paginated customer list | Customer search/profile/order history/notes and PII access controls |
| Orders submenu | Parent menu observed; not expanded | Order list/details/status history/packing print/shipping/COD/returns | Inspect subpages; assess filters, bulk preparation, manual orders and saved views |
| Coupons | Menu link observed; not opened | Fixed/percentage code and start/end validity | Usage limits, minimum spend, product/category/customer eligibility; tests for concurrency |
| Auto Discounts | Menu link observed; not opened | No equivalent automatic promotion policy found | Define application/stacking/priority rules before implementation; do not assume reference behavior |
| Store settings submenu | Parent menu observed; not expanded | Currency, regions/fees, statuses and store content settings split across screens | Unified settings, contact/policies/domain/payment/email configuration and setup status |
| Appearance submenu | Parent menu observed; not expanded | Classic/kids styles, colors, supported content blocks and translations | Inspect editor first; assess previews, draft/publish and reusable section controls |
| Popups | Menu link observed; not opened | Homepage banners/newsletter exist, no managed popup campaigns found | Optional campaigns with schedule, targeting, frequency and accessibility |
| Team management | Menu link observed; not opened | Merchant role exists; no team invitation/permission matrix found | Tenant-scoped staff permissions, invitations, revocation and activity attribution |
| Shipping | Menu link observed; not opened | Regions/fees, central carrier accounts, private offers/assignment, tracking and COD | External carrier API/labels, delivery failure/return-to-sender workflow as separate requirements |
| Currencies | Menu link observed; not opened | Dynamic currency configuration exists | Currency display vs actual conversion/settlement; no assumed automatic FX |
| Store selector / public store | Links observed; not followed | Platform store registry and marketplace/store URLs exist | Merchant multi-store switching is not established by our current merchant session; inspect reference selector first |

## Findings verified against our code

- Merchant navigation is a long flat list, placing notifications/returns/activity
  before sales/products/orders. A grouped information architecture is a concrete
  UX improvement: Overview, Selling, Customers, Marketing, Store, Account.
- `MerchantSalesController.GetOverview` sums every order in the date/currency
  window into TotalRevenue and top-product totals, without a status or collection
  filter. It is order value, not verified collected/net revenue. Establish metric
  definitions and regression fixtures before changing existing output semantics.
- `MerchantCustomersController` provides paginated list only. A full merchant
  customer workspace is missing from this controller/view scope.
- `Discount` has code/type/value/active/start/end; no usage counters, minimum-spend
  or eligibility relationships. Advanced campaign semantics are new work.
- `MerchantAuthController` is login-only; do not treat the customer `/account/profile`
  route as a merchant identity/settings feature.
- Existing shipping, COD, tenant isolation and returns features should be retained
  and surfaced coherently. This partial review cannot rank them above/below the
  reference implementation without inspecting its actual pages.

## Provisional priorities (independent of uninspected reference behavior)

1. **P0 — trust and daily operations:** accurate labelled dashboard metrics,
   clear order actions and grouped merchant navigation. Preserve stock, idempotency,
   tenant isolation and transaction behavior. Define revenue semantics first.
2. **P1 — merchant account and people:** merchant profile, staff permissions and
   scoped access; subscription notices/renewal requests and billing records.
3. **P2 — efficient selling:** customer details/search, product bulk/import/export,
   media management, richer coupon rules and automatic campaigns with explicit
   stacking/usage policies.
4. **P3 — branding and growth:** draft/preview/publish design editing, SEO fields,
   optional targeted popups, and validated integrations. Payment provider remains
   deferred until an actual merchant gateway account is available.

Visual quality targets: consistent spacing and typography, semantic statuses,
accessible controls, responsive tables, useful empty/error/loading states,
Arabic/English/RTL parity, and tenant-specific branding. These are proposed goals,
not claims proven by inspecting the reference's single profile screen.

## Resume checklist

Restore responsive Chrome control, observe fresh state, open Home and Analytics,
expand Products and Orders, inspect all child pages, inspect Customers/Coupons/
Auto Discounts, then Settings/Appearance child pages, Team, Shipping, Currencies,
Subscription and Invoices. For each record purpose, fields, filters, actions,
validation visible without submission, empty/paywall state, mobile layout and
matching repository support. Do not submit changes, orders, invitations, payments,
password changes or destructive actions as part of this read-only audit.

Only after this checklist is complete should a final screen-by-screen parity
matrix and implementation backlog replace this provisional document.

### Resume attempt after user said “continue”

Fresh Chrome inventory and profile accessibility capture succeeded. Coordinate
input was unavailable without capture geometry. Used the observed address field
to navigate to the already-observed dashboard URL via native set_value/Return.
Immediate capture still showed the prior profile during navigation. Subsequent
accessibility capture timed out; rehydrated-window screenshot-only recovery also
timed out. Dashboard contents therefore remain **unverified**, not inspected.
No further app input issued after the failed recovery. No form saves or account
changes made. User screenshots or restored responsive UI control are needed to
complete the screen-by-screen audit; do not retrieve browser cookies/passwords or
pretend menu labels are a completed functional assessment.
