# Sale journey audit — 2026-11-25

## Scope and environment
Verified the current source using fresh fixture databases, including SQL Server SharedSchemas, without submitting orders or changing stock in Layan/Matjark. The public fixture uses the Atelier theme, real generated fixture uploads, two size/color variants and a delivery charge. API binaries were built into `src/Shop.Api/obj/sale-audit-api` because an already running local instance held the normal Debug DLLs. No live process needed to be stopped.

The browser suite serves the actual Angular production build and forwards its API/upload requests to the fixture API. Responses are real, with no mocked order, account, inventory or payment logic. This origin bridge isolates the test; it is not a production-domain/CORS or hosting acceptance test. Browser checks run in Arabic and English, customer viewport 390px and merchant desktop/mobile views.

## Verified business flow
- Customer registers through the UI; selects size/color and quantity; cart and checkout use the real API.
- Delivery district pricing is quoted, cash checkout creates an owned order and customer confirmation is displayed.
- Snapshot quantity, selected-variant unit price, subtotal, shipping and total arithmetic are checked from persisted order details.
- Pending orders do not deduct stock. Merchant confirms through the UI; only the selected variant loses the purchased quantity.
- Merchant records carrier, tracking and internal shipping cost, then ships/delivers. Neither status progression nor receipt recording deducts stock again or changes checkout totals.
- Customer collection and carrier remittance are recorded separately through the UI. Fixture example: two units at 125 + 17 shipping = 267; remitted 267 with 5 fees gives 262 net and zero carrier balance. This is manual ledger recording, not an external transfer.
- Customer sees the delivered order and requests a one-unit return through the mobile UI. Merchant approves, marks it suitable for resale, receives it and records a separate 125 refund. Only the returned variant gains one unit; other size/color stock is unchanged.
- API suites also verify cancellation/restock, duplicate confirmation, restart durability, insufficient stock, concurrent competing confirmations, multi-line rollback, return ownership, simultaneous inspection, damaged returns without restock, refund caps, retry/idempotency and receipt corrections/direct collection.

## Defects found and fixed
1. Delivered orders reveal a return form whose default fieldset minimum width and intrinsic select width pushed customer history beyond the mobile viewport. Bounded fieldsets/controls with border-box sizing, contained table columns and wrapping fix this; amounts stay on one line. Return submission/refresh buttons now use the existing primary/outline variants.
2. Return actions require Notes on the server, but the merchant screen did not identify that field as mandatory. Added visible guidance and an inline pre-submit message, preserving the existing API rule. Refund amount/reference checks now explain invalid input before sending. Current version and server enforcement remain unchanged.
3. Merchant return controls are bounded for mobile widths as well.

No stock, transaction, authentication, authorization, schema or status semantics were changed.

## Evidence
- SQL Server shipping/details/product suite: 632 HTTP checks passed.
- SQL Server returns/account/outbox suite: 749 HTTP checks passed. SMTP tests use isolated test delivery/failure mechanisms, not the real merchant sender.
- Full browser sale/return flow: Arabic and English passed on isolated SQL Server, alongside 460 harness HTTP checks. Browser assertions are additional to that HTTP counter.
- Angular regression suite: 103 tests passed; production UI/API builds passed. New targeted return tests cover missing notes, invalid refunds and preserving version/restock payloads.
- After the final money-column formatting change, the complete AR/EN browser journey was re-run on SQLite and passed with the same 460 harness checks. A repeat SQL fixture could not be allocated because SQL Server timed out during post-login before any scenario began. The earlier complete SQL browser and SQL API runs passed; the final repeat timeout remains an operational follow-up, not a passing run. No SQL service settings were changed to bypass it.
- Screenshots and logs are generated under each `shop-security-*` fixture directory and `src/Shop.Api/obj/sale-audit-*`. Counters overlap because suites reuse existing checks; they must not be added as unique coverage totals.

## Reproduction
Build the API into a separate output directory, build `client`, then run `tests/security-smoke.ps1` with `-ApiDll src/Shop.Api/obj/sale-audit-api/Shop.Api.dll -SqlServerTests -SharedSqlServerTests` and one `-AdditionalChecks` script: `tests/order-shipping-checks.ps1`, `tests/returns-checks.ps1` or `tests/sale-browser-checks.ps1`. SQL fixture tools must already be built. The browser script currently uses the installed local Codex Playwright runtime and Chrome. Fixture configuration contains test-only session material and is never written to tracked files.

## Remaining release gates
This validates functional behavior in isolated local environments, not full production readiness. Investigate SQL Server connection/resource behavior under repeated fixture creation before release. Real Layan products, policies and delivery areas still require merchant review; real SMTP/provider delivery, hosting/DNS/HTTPS/persistent images, supported-runtime/security updates, off-host backups/recovery and actual payment-provider onboarding remain separate work. Card payments and real transfers were not exercised. No live customer messages, real financial movements, commit, push or deployment occurred.

Rollback is limited to the three frontend presentation/validation changes; the API and database require no rollback. Preserve all new and existing regression scripts.

Follow-up 2026-11-26: SQL preparation and the complete AR/EN browser journey were successfully repeated after test-tool hardening and current browser runtime discovery (460 harness HTTP checks). See `66-sql-fixture-reliability.md` for observed resource data, limits and retained-database maintenance.
