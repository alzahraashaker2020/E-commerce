# Merchant credential entry and login experience

## User behavior
Platform merchant sign-in accepts username or email and password. The server verifies current tenant account credentials before returning any store choice. A single matching store opens automatically; multiple verified stores produce a choice. Store and standalone merchant portals continue to authenticate directly, now accepting email as well as username. Customers retain store-scoped email/password authentication.

Both login forms now share a responsive green/cream layout with Arabic/English copy, password visibility controls, required-field validation, pending indicators, explicit error states, keyboard focus, and reduced-motion support. No account registration, password, or customer identity data is changed.

## Boundaries and contracts
- `MerchantEntryController`: additive POST `/api/platform/merchant-entry`, rate-limited credential verification against active tenant accounts. Returns name/host and opaque handoff only for verified eligible accounts. Unknown user and wrong password share a generic error. Disabled stores/accounts are not offered. Username/email collisions with multiple verified accounts inside one store fail closed.
- `MerchantEntryTickets`: cryptographically random, 60-second, store-bound, single-use handoff. Password hashes remain in server memory only. A browser navigation uses a URL fragment, not a query string; the receiving page clears it immediately and exchanges it in a POST body. No password or bearer token is navigated in URLs.
- `MerchantAuthController`: additive `/api/merchant/auth/handoff` consumes the code and rechecks the current account's activation, password hash, role and staff membership before minting the existing tenant-bound token. Existing login route and response shape are preserved.
- Auth interceptor/permission filter treat handoff as public authentication, avoiding stale-session interference. No other authorization rules change.
- Merchant auth service and component: persist the token only at the destination store origin, preserve safe merchant return URLs and offer verified store choices.

## Database and operational impact
No migration, new table, provisioning or account mutation. Existing tenant contexts perform read-only identity queries. Current implementation searches active tenants sequentially, so a tenant database outage returns a generic 503 instead of presenting an incomplete set. For large deployments, introduce a synchronized identity directory as a separate measured improvement.

Handoffs are intentionally process-local: restarting the API expires them. Multiple API instances require sticky routing for the short handoff exchange or a shared atomic ticket store before scaling out. No lasting session is lost on ticket expiry; users can retry sign-in. Existing tenant sessions, stock/order transactions and recovery behavior are untouched.

## Validation and rollback
- Isolated shared SQL HTTP checks cover username/email, multi-store choices, bad credentials, suspension, cross-store rejection, single-use redemption and token isolation.
- Ticket unit test verifies random generation, binding and replay rejection.
- Angular tests cover central versus direct authentication, automatic selection, multi-store selection and 503 retry state. Browser QA checks both languages, desktop/mobile widths, password toggle, required inputs and error display.
- Build backend/Angular and run existing Angular regression suite.

Results: backend and production UI builds passed; 429 HTTP checks passed on both the initial shared-SQL run and the final SQLite run. Ticket regression passed. Browser review passed in both languages at desktop and 390px mobile widths. A subsequent shared-SQL rerun stopped during fixture startup with SQL Server error 701 (insufficient memory), before exercising the endpoints; no server configuration or live data was changed to bypass it.

Rollback the new entry controller, handoff/service/UI changes together; retain existing tenant login and the older public hostname resolver. No database rollback is required. No live application approval, password reset, commit, push or deployment was performed.

## Local browser follow-up
The live Layan failure was a denied browser origin: development CORS accepted localhost subdomains on 4200 but the Visual Studio launcher serves Angular on 4300. Added a narrowly scoped development-only origin helper supporting both ports; configured production origins are unchanged. Handoff now reports expired credentials only for HTTP 401 and distinguishes transport/server failure. Eight origin regression cases and 84 Angular tests passed. Restarted the workspace launcher and verified live deployment/store GET responses and handoff OPTIONS include the exact Layan:4300 allowed-origin header.

