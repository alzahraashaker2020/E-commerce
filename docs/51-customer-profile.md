# Merchant customer profile — 2026-11-17

Pre-phase scope: linked customer contact/account details, paged linked orders,
delivered purchase totals separated by currency, paged returns and append-only
internal notes. No editing customer credentials/email/marketing consent; no merging
guest orders by matching email. Only persisted CustomerId links establish ownership.

Exact change groups: Infrastructure/Customers profile reader + note writer; new DAL
CustomerNote model/context mapping, CustomerNoteSchema and SQLite17/SQLServer9/PG
additive migration/model snapshot; new merchant profile controller/DI, permission
catalog customers.manage (implies customers.view); Angular customer detail component,
route/list link/service/nav guard/translations/tests. Existing list/API contracts stay.

customers.view grants basic profile and internal-note read, customers.manage permits
append notes. Order history/totals additionally require orders.view; returns additionally
require returns.view. Private cost, passwords, identity-provider IDs and authentication
material are never returned. Author/time come from trusted claims/server, not body.
Note UUID permits safe same-content replay; no note edit/delete API. FK restricts
customer deletion. The note is one atomic insert; the UUID primary key arbitrates
concurrent inserts. A losing request receives409 and can safely retry with the same
key/text in a fresh request; no multi-row transaction is needed.

Purchase totals mean delivered order grand totals including shipping/tax, grouped
by recorded currency, before refunds. They are not cash receipts or net sales.
Returns/refunds are separate current records; no cross-currency totals. No schema
backfill, stock/order changes or external messages. Notes are store-private text.

Acceptance: zero-order customer, missing/foreign customer404, exact CustomerId matching,
permission-dependent sections and direct API denials, paged orders/returns/notes,
currency/delivery totals, safe note replay/author/validation and privacy; SQLite/SQL
Server schema/backup/transaction coverage plus EN/AR/mobile. Rollback disables added
UI/endpoints while retaining notes/table; no destructive migration/commit/push/deploy.

## Delivered and usage

Open Customers in the merchant portal and click the customer's name. Profile URL:
`/merchant/customers/{id}`. The existing customer list/search/paging contract stays
unchanged. Contact details, account type, creation date and marketing consent are
read-only; account-security semantics and consent remain unchanged.

Order history, current custom status labels, payment state, grand total and order
detail links require customers.view + orders.view. Delivered purchase totals are
shown per recorded currency, before refunds (including tax/shipping). Pending and
cancelled orders do not contribute. The customer-to-order link is CustomerId only;
matching guest emails/phones do not merge identities. Missing customers return404.

Returns require customers.view + returns.view, and show historical product name,
quantity, current state, actual restock flag and recorded refund. History and notes
are server-paged with URL-restored tab/page state. No shipping address is guessed
from the latest order; authorized staff can open the existing order detail screen.

All staff with customers.view can read internal notes. Owners can grant the new
customers.manage permission ("Add internal customer notes") to appropriate roles.
It implies customers.view, not orders/returns/finance. Existing staff permissions
are not expanded automatically. Notes are plain text (1–2000 characters), keep the
trusted current account name/actor ID and server UTC timestamp, and have no edit/
delete action. To correct a note, append a correction. Unconfirmed-save retries use
the same UUID/text; changed content with a used UUID conflicts. The customer account
API has no notes navigation/DTO addition, so notes are not exposed to customers.

## Verified checks and limits

- API/production Angular builds pass; existing .NET7/JWT/AutoMapper advisories and
  unrelated platform/carrier stylesheet budget warnings remain.
- 50 SQLite infrastructure checks and4 focused real SQLServer profile checks pass:
  zero-order profile/missing account/privacy, delivered totals/currency and paging,
  linked vs guest/other-customer orders/returns, note validation/replay/original author.
- 40 regression tests (including permission normalization and offline additive PG
  migration SQL),31 SQLite schema assertions and41 Angular merchant checks pass.
- 630 real HTTP checks each on isolated SQLite and shared MAXSYSTEM SQLServer pass,
  including metadata and direct endpoint scopes, pagination, forged-author rejection,
  replay/conflict, no customer/catalog access, separate staff read/manage permissions,
  tenant privacy and verified backup/restore with notes. Earlier catalog, import,
  cost, order/stock/returns and staff checks are retained.
- Mocked Chrome EN/AR1440/390 checks profile paging/browser back, separate currency
  totals, return tab, literal note text/stable retry, successful save and restricted
  sections/write controls; no document overflow. Arabic screenshots inspected.
  PostgreSQL migration is tested offline; live PostgreSQL was not run.

SQLite17/SQLServer9 startup upgrades add only the notes table/index/FK; existing
accounts and data are untouched. Current backups include notes; old backups restore
with no invented notes. Original live Matjark database and public demo were not
changed, and no commit/push/deployment was performed. A local restart applies the
configured additive upgrade. Lifetime delivered totals currently aggregate a narrow
list of currency/amount records in memory for SQLite decimal compatibility; very
large customer histories may eventually need provider-specific database aggregates.
