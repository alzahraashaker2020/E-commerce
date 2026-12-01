# E-commerce — Refactoring context and proposed implementation plan

Status: Phases 0–10 IMPLEMENTED and verified (2026-10-28); one pre-existing Windows operations-test failure remains explicitly documented. No deployment/commit/push.
Date: 2026-10-27. This is the persistent decision, evidence and phase ledger.

## 1. Baseline and limits

Assessment read in full: `C:/Users/moham/Downloads/# E-commerce Code-Quality and Archi.txt`.
Assessment commit and current HEAD: `4a4a1a05b180a63963d77fcaecd9104100b34c61`.
Initial working tree and diff against the assessed commit were empty. There are no post-assessment code changes. The earlier management UI work is included in this assessed baseline.

At the initial planning checkpoint, static verification covered source, project/lock files, routes, middleware, mappings, schema configuration and test assertions. No implementation/build/test was performed at that planning checkpoint; subsequent user-authorized execution is recorded below. Historical test results are not a current baseline. This is not a penetration test or package advisory audit. The separate reference project was not supplied and its claims were not independently verified.

The planning checkpoint created only REFACTORING_CONTEXT.md. The user subsequently approved Phase 0 and all remaining phases; execution details below supersede that initial gate. Commits, pushes, deployment and real data/schema changes remain unauthorized. At each phase entry refresh HEAD/status and the exact manifest below; explain additional files before editing.

## 2. Verified architecture findings

Paths are repository-relative; symbols anchor evidence independently of line-number changes.

| ID | Verification at HEAD | Treatment |
|---|---|---|
| F-01 | Confirmed: `src/Shop.Api/Controllers/CheckoutController.cs` PlaceOrder/PlaceCore/Quote own queries, receipt SQL, transaction, calculation and response. `Controllers/Merchant/MerchantOrdersController.cs` UpdateStatus owns stock/state/transaction. MerchantProductsController owns quota/variants/gallery/save. | Extract complex workflows after characterization, not a service per controller. |
| F-02 | Confirmed: Program.cs and `src/Shop.SL/TokenManager/TokenService.cs` read raw JWT values; expiry int.Parse; no JwtOptions/ValidateOnStart found. appsettings contains a development placeholder. | Typed validated options, explicit valid local/test configuration; never expose values. Startup hardening is an intentional behavior change requiring approval. |
| F-03 | Confirmed: `src/Shop.BLL/Response_VM/ApiResponse.cs` duplicates HTTP status in body. Delivery/currency/status/platform paths return bare NotFound/Conflict. Model validation uses envelope; exception middleware manually serializes default JSON. | Freeze actual per-path behavior. Universal error normalization would change contracts and is deferred. |
| F-04 | Confirmed: IRepoWrapper exposes entity repositories and synchronous Save; GenericRepo.Query exposes IQueryable; RepoWrapper constructs repositories; complex controllers also use ShopContext. | Feature-specific ports only where transactional/query complexity warrants them. No new generic repository. |
| F-05 | Confirmed: `src/Shop.Api/Security/OrderReturnsService.cs` combines action/state switch, refund math, SQL/CAS, serializable transaction, stock, audit/outbox. EmailOutbox combines SQL lease/retry/encryption. | Separate rules/orchestration/storage while keeping atomic SQL and shared transaction. |
| F-06 | Confirmed: tests/Shop.SchemaChecks is a console executable outside Shop.sln. Fifteen PowerShell scripts exist, including schema launcher. No conventional backend test project or Angular source spec files found. | Keep scripts; add focused tests incrementally. No present coverage percentage claimed. |
| F-07 | Confirmed for inspected request workflows: async EF calls omit request cancellation; UtcNow is direct. Workers already take cancellation. | Add IClock only where useful; cancellation must respect ambiguous commit/replay. No mechanical retrofit. |
| F-08 | Confirmed with qualification: role/state/action strings, USD fallback, image MaxLength(20), outbox five-attempt/retry literals and operational limits. Merchant currencies/status labels/shipping/CMS are already managed data. | Classify technical constants, invariants, vocabulary and configurable settings. Protected transitions are not merchant-editable labels. |
| F-09 | Confirmed: DAL/ViewModels contains HTTP contracts. Merchant delivery/currency/status return entities. MappingProfile already ignores server-owned product/discount write fields. | Selected DTO projections with exact wire equivalence; retain protections. |
| F-10 | Confirmed: Program owns composition/auth events/startup upgrades/pipeline; scoped email setup blocks on StorefrontContent.ReadAsync().GetAwaiter().GetResult(). | Registration cleanup last; awaited email content only after localization/tenant characterization. |

Additional observations/corrections:

1. Checkout's SendOrderSummaryAsync runs before commit, but DI supplies IEmailOutbox; BLL/Email/EmailService enqueues and returns. Normal request flow queues transactionally, not direct SMTP. Preserve shared scoped context; transport fallback is a separate seam.
2. Checkout checks stock but does not reserve/deduct it. Fulfillment first entering Confirmed/Processing/ReadyToShip/Shipped/Delivered deducts once using StockDeducted. Two pending orders may coexist; do not silently introduce checkout reservations.
3. Quote/place differ in grouping, validation precedence, variant error status/message and missing-settings handling. Share only equivalent math; preserve endpoint-specific decisions until a separately approved product change.
4. Checkout hash uses serialized request, not canonical cart semantics. Preserve hashing order, stored receipt JSON and regenerated tracking proof; do not normalize/reorder lines first.
5. PlatformController.CreateCore uses staged writes across platform and new tenant databases, not a distributed atomic transaction. Preserve Provisioning/Failed/unavailable states and final activation ordering.
6. Provisioning seed-cleanup DELETE statements exist only behind new/empty-target guards. Never reuse them on an existing merchant DB or execute them in this analysis. Rollback must not delete tenant data.
7. ApiExceptionMiddleware uses default JsonSerializer, unlike MVC web serialization. Snapshot actual casing/nulls/body/content-type and X-Error-Reference; bare/auth/rate-limit responses need not match envelope today.
8. Do not adopt the assessment's TimeProvider suggestion by silently adding a package/framework upgrade: use a minimal IClock on current net7.0 if needed.
9. Program's PlatformContext is SQLite-only; ShopContext supports SQLite and PostgreSQL via Tenancy/StoreConnections.cs. No platform provider migration is part of this plan.

## 3. Dependencies and diagrams

Declared backend packages, unchanged:

| Project | Project references / package versions |
|---|---|
| Shop.Api (net7.0) | BLL, SL, DAL; EF Design 7.0.20 (private tooling), Npgsql EF 7.0.18, AutoMapper + DI 12.0.0, JwtBearer 7.0.20, Swashbuckle 6.5.0, SkiaSharp + Linux native assets 3.119.4 |
| Shop.BLL (net7.0) | DAL; EF Core 7.0.20; Identity.Core 7.0.20 |
| Shop.DAL (net7.0) | EF Core/Relational/SQLite 7.0.20; Npgsql EF 7.0.18 |
| Shop.SL (net7.0) | DAL; System.IdentityModel.Tokens.Jwt + Microsoft.IdentityModel.Tokens 7.0.3 |
| Shop.SchemaChecks (net7.0 Exe) | DAL; not in solution |

All production projects enable nullable. Package versions are inventoried, not declared vulnerability-free. Different direct JWT versions warrant resolved-graph review during approved baseline; framework/package modernization is a separate proposal. No new MediatR/CQRS/event bus/domain project/generic result hierarchy/mapping framework is justified.

Angular package.json requests Angular 18.2 family, RxJS ~7.8, TS ~5.5 and zone ~0.14. package-lock resolves Angular core 18.2.14, CLI 18.2.21, RxJS 7.8.2, TypeScript 5.5.4, zone.js 0.14.10. Jasmine/Karma/coverage packages exist; no source specs found and generators skip tests. Keep current tooling and lockfile. package-lock.backup.json also exists; active package-lock.json remains authoritative, no cleanup now.

Frontend coupling verified: app.config.ts initializes language/runtime; ApiService unwraps data; checkout retains full envelope. CheckoutService persists pending submissions by hostname/owner and clears on HTTP 400 or X-Checkout-Outcome=NotCreated. Auth interceptor chooses platform/merchant/customer JWT by path. Features read error.message; statusCode remains declared even where direct branching was not found. Runtime guards depend on SaaS/Standalone, Commerce/Catalog, store feature names and current routes. Headers, enum wire forms, messages and token claims must remain compatible.

Current dependencies (arrows mean depends on/calls):

```mermaid
flowchart LR
  UI[Angular features] --> Core[Core services / guards / interceptors]
  Core --> API[Shop.Api HTTP + workflows + composition]
  API --> BLL[Shop.BLL repositories / email / hashing / envelope]
  API --> SL[Shop.SL JWT]
  API --> DAL[Shop.DAL EF / models / contracts / migrations]
  BLL --> DAL
  SL --> DAL
  API --> Registry[(Platform SQLite)]
  DAL --> StoreDB[(Resolved store SQLite or PostgreSQL)]
  API --> Files[Files / protection / operations]
  API --> Outbox[API outbox worker and SQL lease]
  Outbox --> DAL
  Outbox --> BLL
  BLL --> Mail[SMTP or development sink]
```

Proposed transitional compile-time dependencies (Infrastructure IMPLEMENTS Application ports; Application never references Infrastructure):

```mermaid
flowchart LR
  UI[Unchanged Angular contracts] --> API[Shop.Api controllers / mapping / composition]
  API --> App[Shop.Application feature policies / use cases / ports]
  API --> Infra[Shop.Infrastructure concrete adapters]
  Infra --> App
  Infra --> DAL[Existing DAL models / context / migrations]
  Infra --> BLL[Existing BLL adapters temporarily]
  Infra --> SL[Existing token adapter temporarily]
  BLL --> DAL
  SL --> DAL
  DAL --> DB[(Existing providers and schema)]
  Infra --> IO[SMTP / files / encrypted queue]
  Legacy[Untouched API endpoints] --> BLL
  Legacy --> DAL
```

Add Application with first tested policy, Infrastructure with first actual workflow adapter. Keep DAL migrations and untouched BLL/SL in place. Application commands/results are minimal feature-owned records, not DAL entities/ViewModels. No HTTP/EF/IQueryable/provider types in ports. No global project rename.

## 4. Decisions and protected behavior

- D1: Preserve exact routes/methods/status/body casing/types/nulls/messages/headers/enums. Keep ApiResponse.statusCode. ProblemDetails, new public codes and universal error envelopes need separate approval.
- D2: Preserve Merchant/Customer/PlatformAdmin, store_id, store_security_version, session_stamp, actor_id, signing algorithm/lifetime and existing validation for valid config. No key rotation. Unsafe-config startup rejection is explicit hardening only.
- D3: Preserve host resolution, SaaS/Standalone, Commerce/Catalog, feature/quota/subscription gates, and existing 404/401/403 distinctions.
- D4: Preserve decimal arithmetic/order/caps/rounding, discount time boundaries, shipping, fallback currency, tax zero. No tax/currency conversion changes.
- D5: No checkout reservation. Keep conditional stock updates, StockDeducted and state concurrency; restore only current cancellation/return conditions.
- D6: Same isolation/shared context and commit boundaries for order+receipt+outbox and return+audit+stock+outbox. Provisioning remains staged across databases.
- D7: Keep email localization and Angular translation/fallback. No mass message-to-key replacement.
- D8: Cash checkout and manual refund records remain; no actual gateway transfer implied.
- D9: Zero schema/migration/seed/history/provider change. No live database operation or reset.
- D10: Surprising or ambiguous business behavior is characterized and raised, never silently corrected.

## 5. Prioritized backlog

0/P0 isolated baseline + approved security config; 1/P0 characterization/contract safety net; 2/P1 small order/discount policies; 3/P1 fulfillment service; 4/P1 checkout; 5/P1 product lifecycle; 6/P1 returns; 7/P1 recovery; 8/P1 provisioning/subscriptions; 9/P2 outbox infrastructure; 10/P2 selected DTO/composition cleanup. All dependencies are sequential unless a reviewed slice proves independence. No large rewrite or service-per-CRUD rule.

## 6. Phase manifests and execution gates

Exact proposed paths follow. New means not present now. Manifests must be refreshed before each phase; no empty future files are created preemptively. Each slice includes this context update. These are PLANS, not current edits.

### Phase 0 — baseline, then explicit security configuration hardening (completed; original manifest)

Files: `src/Shop.Api/Program.cs`; `src/Shop.SL/TokenManager/TokenService.cs`; new `src/Shop.SL/TokenManager/JwtOptions.cs`; new `src/Shop.Api/Configuration/JwtOptionsValidator.cs`; `tests/security-smoke.ps1`; new `tests/jwt-configuration-checks.ps1`; new `tests/run-refactoring-baseline.ps1`; new `docs/32-refactoring-baseline.md`; `README.md`. No project/package/lock/frontend/migration edits planned. If resolved options APIs require an extra reference, explain it before proceeding.

Justification/responsibilities: record original behavior BEFORE adding guards. API validates typed configuration; SL issues tokens from the same effective values. Preserve source precedence (email-secrets then environment), claims, issuer/audience/algorithm/lifetime for valid config. Do not rotate keys or print values. Document local secret provisioning and generated isolated test keys.

Rules: reject blank/known placeholder/undersized signing key and invalid required issuer/audience/expiry. Before coding, enumerate exact accepted expiry bounds/placeholder rules for approval; do not silently reduce a supported lifetime or require HTTPS-form issuer strings. Minimum byte length is not proof of entropy. This startup change is intentional security hardening.

API/Angular: no HTTP/claim changes for valid config; unsafe deployment startup intentionally fails. Database/transaction: none; invalid-config tests must fail before startup database work. Tests: original isolated baseline first; valid environment override, blank/placeholder/malformed options, wrong signing key/issuer/audience, all three roles, modes, redacted diagnostics.

Acceptance: sanitized baseline records pass/fail and existing failures; approved unsafe configurations fail before database creation; valid configurations preserve auth and all previously passing checks. Rollback: reviewed restoration of phase wiring/validation only; correct external valid config rather than restore a known shared production key. No commit/revert operation without approval.

### Phase 1 — characterization and contract safety net

Files: `Shop.sln`; new `tests/Shop.RegressionTests/Shop.RegressionTests.csproj`; new `tests/Shop.RegressionTests/ApiContractTests.cs`, `WorkflowCharacterizationTests.cs`, `MappingContractTests.cs`; new `tests/fixtures/refactoring/contracts.json`; `tests/run-refactoring-baseline.ps1`; new `client/src/app/core/services/checkout.service.spec.ts`, `api.service.spec.ts`; new `client/src/app/core/interceptors/auth.interceptor.spec.ts`. No production frontend edit.

Justification/responsibilities: tests record observable behavior before relocation. Select exact net7-compatible xUnit/Test SDK versions at phase entry and disclose test-only dependencies; no mocking library initially. Isolated process fixtures can use the existing harness design, without changing host architecture.

Rules: golden status/content-type/body fields/casing/nulls/messages/headers plus durable effects; normalize only identified nondeterministic values, never omit business fields. No real store PII/secrets in fixtures. API/Angular: test data unwrap, error text, pending request recovery and role token routing with existing Jasmine/HTTP testing facilities. Database: disposable SQLite and temporary PG tenant DBs, SQLite registry; never EF InMemory for relational proofs or user databases.

Required tests: section 7 matrix, model validation/bare/auth/middleware errors, AutoMapper configuration and server-owned write fields. Acceptance: tests discover/run, branch matrix captured, no altered production behavior; failures recorded, not silently fixed. Rollback: remove only newly added wiring/files through reviewed patch if approved; all existing checks remain.

### Phase 2 — small policies (2A before 2B)

2A files: `Shop.sln`; new `src/Shop.Application/Shop.Application.csproj` (net7.0, no external packages); new `src/Shop.Application/Orders/OrderStatusTransitionPolicy.cs`; `src/Shop.Api/Shop.Api.csproj`; `src/Shop.Api/Controllers/Merchant/MerchantOrdersController.cs`; new `tests/Shop.Application.Tests/Shop.Application.Tests.csproj`; new `tests/Shop.Application.Tests/Orders/OrderStatusTransitionPolicyTests.cs`.

2B files: new `src/Shop.Application/Checkout/DiscountPolicy.cs`; new `src/Shop.Application/Common/IClock.cs`; new `src/Shop.Api/Adapters/SystemClock.cs`; `src/Shop.Api/Controllers/CheckoutController.cs`; `src/Shop.Api/Program.cs`; new `tests/Shop.Application.Tests/Checkout/DiscountPolicyTests.cs`.

Justification/responsibilities: deterministic decisions leave controllers; controllers retain loading/transactions and response order. Translate DAL enum values explicitly to feature values with exhaustive mapping tests; do not move stored enums or reference DAL from Application.

Rules: preserve delivered/cancelled and same-definition no-op precedence, same-behavior/different-ID cases, deduct/restore flags; discounts unknown/inactive/expired skipped, original messages/cap/decimal math/inclusive time boundaries. Quote/place keep their distinct validation. SystemClock returns UtcNow.

API/Angular and DB/transactions: unchanged. Tests: complete order behavior pairs x stock flag with definition identity cases; fixed/percentage/cap/time boundaries; controller regressions. Acceptance: pure tests require no EF/HTTP, policy results and wire snapshots identical. Rollback: restore policy calls/DI; no enum storage or data change.

### Phase 3 — fulfillment use case and first infrastructure adapter

Files: `Shop.sln`; new `src/Shop.Infrastructure/Shop.Infrastructure.csproj`; new `src/Shop.Infrastructure/Orders/EfOrderFulfillmentStore.cs`, `OrderNotificationAdapter.cs`; new `src/Shop.Application/Orders/OrderFulfillmentService.cs`, `OrderFulfillmentContracts.cs`, `IOrderFulfillmentStore.cs`, `IOrderNotification.cs`; `src/Shop.Api/Controllers/Merchant/MerchantOrdersController.cs`; new `src/Shop.Api/Mapping/OrderOutcomeMapper.cs`; `src/Shop.Api/Program.cs`; `src/Shop.Api/Shop.Api.csproj`; new `tests/Shop.Application.Tests/Orders/OrderFulfillmentServiceTests.cs`; new `tests/Shop.Infrastructure.Tests/Shop.Infrastructure.Tests.csproj`; new `tests/Shop.Infrastructure.Tests/Orders/OrderFulfillmentTransactionTests.cs`.

Justification/responsibilities: controller binds/authorizes/maps; service owns rule sequence; adapter loads aggregate, performs conditional updates and owns workflow-specific transaction scope. Existing email wrapped temporarily; no HTTP/EF/DAL models in Application. No new generic UoW; one workflow-specific transaction callback/scope suffices.

Rules: same status precedence, grouped quantities, active checks, stock flag, concurrency tokens, notification recipients and rollback. API/Angular: existing PUT status route, bool/envelope/messages/status; list untouched. Database: same scoped ShopContext/transaction, no independently committing ports/schema change.

Tests: repeated confirm/cancel, terminal behavior, dynamic statuses, variant/simple stock, parallel last-unit confirmation, later-line failure rollback, enqueue failure rollback on both providers. Acceptance: UpdateStatus has no EF/transaction/stock orchestration; matrix and integration checks pass. Rollback: restore old controller wiring; never reverse stock as part of code rollback.

### Phase 4 — checkout (Quote first, then Place)

Files: new `src/Shop.Application/Checkout/CheckoutService.cs`, `CheckoutContracts.cs`, `ICheckoutStore.cs`, `ICheckoutTrackingAccess.cs`; new `src/Shop.Infrastructure/Checkout/EfCheckoutStore.cs`, `CheckoutTrackingAdapter.cs`; `src/Shop.Api/Controllers/CheckoutController.cs`; new `src/Shop.Api/Mapping/CheckoutOutcomeMapper.cs`; `src/Shop.Api/Program.cs`; new `tests/Shop.Application.Tests/Checkout/CheckoutServiceTests.cs`; new `tests/Shop.Infrastructure.Tests/Checkout/CheckoutTransactionTests.cs`; new `tests/Shop.RegressionTests/CheckoutContractTests.cs`.

Justification/responsibilities: service coordinates trusted input/calculation and outcomes; adapter owns receipt/transaction/provider exception mechanics. Preserve exact request fingerprint at API boundary, with actual serialized request and current ordering. Tracking adapter regenerates proof on replay without service locator. Share only equivalent calculation, not endpoint-specific validation behavior.

Rules: cash-only, auth failure never becomes guest, server-derived ownership, serialized fingerprint/key replay, duplicate lines, stock checks without deduction, discount skip, area/currency and expected-total rules, initial status/tax/order number/tracking. API/Angular: exact routes/bodies/headers/messages, especially NotCreated and retry semantics. Database: order+receipt+outbox one commit, same isolation/connection lifetime and PG unique-violation handling; no migration.

Tests: owner/guest/other actor, same/changed replay, inactive/missing variants, aggregate quantity, changed quote, discount boundaries, concurrent same-key/restart, insert/enqueue/commit failures. Cancellation before commit rolls back; ambiguous outcome after commit remains reconcilable by same key. Do not invent NotCreated on unknown commit outcome. Acceptance: no controller receipt SQL/transaction/business orchestration; golden API and effects match on both providers. Rollback: old wiring reads same receipt JSON; no data/schema rollback or new submission key.

### Phase 5 — product lifecycle, variants and galleries

Files: new `src/Shop.Application/Catalog/ProductManagementService.cs`, `ProductManagementContracts.cs`, `IProductCatalogStore.cs`, `VariantChangePolicy.cs`; new `src/Shop.Infrastructure/Catalog/EfProductCatalogStore.cs`; `src/Shop.Api/Controllers/Merchant/MerchantProductsController.cs`; new `src/Shop.Api/Mapping/ProductOutcomeMapper.cs`; `src/Shop.Api/Program.cs`; new `tests/Shop.Application.Tests/Catalog/VariantChangePolicyTests.cs`; new `tests/Shop.Infrastructure.Tests/Catalog/ProductLifecycleTests.cs`.

Justification/responsibilities: small create/update/delete/bulk workflow methods; variant policy protects identity; adapter owns tracked graph/reference queries/save. Leave simple list/detail unchanged.

Rules: current all-products quota count, serializable create, current slug algorithm/unique error, server-owned fields, ordered galleries/null-vs-empty/primary image, stable sold/cart variant IDs, no sold size/color mutation; upload ownership guard stays. API/Angular: same merchant paths/ProductDetailVM and gallery bindings. Database: retain SaveChanges atomicity; do not add isolation/locks to update silently. No schema change.

Tests: capacity race, duplicate/foreign IDs, used variant delete/change, image 20/null/empty/order limits, no partial mutation on rejection, bulk calculations/overflow and slug conflict. Acceptance: equivalent galleries/stock/variant IDs; product-order and tenant checks pass. Rollback: restore mapping/workflow calls; no reseed/ID replacement.

### Phase 6 — returns

Files: new `src/Shop.Application/Returns/ReturnPolicy.cs`, `ReturnService.cs`, `ReturnContracts.cs`, `IReturnStore.cs`; new `src/Shop.Infrastructure/Returns/SqlReturnStore.cs`; `src/Shop.Api/Security/OrderReturnsService.cs` (temporary facade); `src/Shop.Api/Controllers/ReturnsController.cs`; `src/Shop.Api/Controllers/Merchant/MerchantReturnsController.cs`; `src/Shop.Api/Program.cs`; new `tests/Shop.Application.Tests/Returns/ReturnPolicyTests.cs`; new `tests/Shop.Infrastructure.Tests/Returns/ReturnAtomicityTests.cs`.

Justification/responsibilities: policy owns transition/refund/notes decisions, service owns sequence, adapter keeps parameterized SQL/CAS/audit/restock/outbox in one serializable transaction. Internal enum/constant names do not change public strings.

Rules: ownership/private proof, delivered+stock-consumed eligibility, identical-key replay, cumulative non-rejected quantity, original proportional refund excluding shipping/floor cents, Receive-only optional restock, manual refund/ref required when positive. API/Angular: same routes/entries/error semantics. Database: same tables/decimal strings/version update/shared commit.

Tests: complete state/action matrix, stale version/parallel Receive, mismatch replay, exact fractional caps/zero/precision, unavailable original stock/overflow guard, audit/enqueue failure rollback. Acceptance: same transitions and effects, no double stock, both providers pass. Rollback: restore facade; no SQL migration or restock compensation job.

### Phase 7 — recovery/authentication boundary, scoped to recovery first

Files: new `src/Shop.Application/Accounts/CustomerRecoveryService.cs`, `RecoveryContracts.cs`, `ICustomerRecoveryStore.cs`; new `src/Shop.Infrastructure/Accounts/CustomerRecoveryAdapter.cs`; `src/Shop.Api/Controllers/CustomerRecoveryController.cs`; `src/Shop.Api/Security/CustomerEmailSecurity.cs`; `src/Shop.Api/Program.cs`; new `tests/Shop.Application.Tests/Accounts/RecoveryPolicyTests.cs`; new `tests/Shop.Infrastructure.Tests/Accounts/RecoveryAtomicityTests.cs`.

Justification/responsibilities: extract recovery orchestration, keep hashing/token technical adapters. Ordinary login/social flows are not rewritten; inspect separately if future complexity warrants it.

Rules: identical known/unknown response, purpose-bound expiring single-use proof, reset session revocation, localized encrypted email, no logs/secrets, no-store/rate limits. API/Angular: same account paths and current nested messages. Database: same token/hash/stamp representations and consume transaction/tenant scope. Tests: enumeration, purpose swap, expiry/replay, concurrent consume/reset, enqueue failure, cross-store proof and JWT invalidation. Acceptance: no role/claim/lifetime change; security/account email/localization suites pass. Rollback: old adapter wiring only, never restore passwords or consumed tokens.

### Phase 8 — merchant provisioning/subscription workflow

Files: new `src/Shop.Application/Provisioning/StoreProvisioningService.cs`, `ProvisioningContracts.cs`, `IStoreProvisioner.cs`, `IPlatformRegistrationStore.cs`; new `src/Shop.Infrastructure/Provisioning/StoreProvisioner.cs`, `PlatformRegistrationStore.cs`; `src/Shop.Api/Controllers/Platform/PlatformController.cs`; `src/Shop.Api/Program.cs`; new `tests/Shop.Infrastructure.Tests/Provisioning/ProvisioningFailureTests.cs`; new `tests/Shop.Application.Tests/Provisioning/ProvisioningServiceTests.cs`.

Justification/responsibilities: API supplies authorized actor/request; application controls existing stages; infrastructure validates identities and initializes fresh target. Tenancy implementations may be wrapped without moving middleware/schema simultaneously. Subscription CRUD is not automatically extracted.

Rules: reserved hostname, canonical identity/alias rejection, new/empty target, pending version gate, plan snapshot/trial/manual paid proof, final activation and failed-unavailable states. API/Angular: unchanged approval/store creation paths/statuses/messages. Database: current independent platform/tenant stages, not distributed transaction; no automatic adoption/retry/delete/schema change.

Tests: failure before/after registry, tenant init/commit and final platform save; simultaneous approval, aliases/hosts/existing DB, trial/payment/suspension. Acceptance: no existing tenant touched, partial store remains unavailable and stage behavior matches baseline. Rollback: code only; leave failed resources unavailable for explicit operator reconciliation, never delete as compensation.

### Phase 9 — outbox infrastructure

Files: new `src/Shop.Application/Notifications/IEmailQueue.cs`; new `src/Shop.Infrastructure/Notifications/SqlEmailQueue.cs`, `OutboxDeliveryService.cs`, `EmailPayloadProtector.cs`; `src/Shop.Api/Security/EmailOutbox.cs`; `src/Shop.Api/Security/EmailOutboxWorker.cs`; `src/Shop.Api/Program.cs`; new `tests/Shop.Infrastructure.Tests/Notifications/OutboxLeaseTests.cs`. Existing BLL IEmailOutbox stays as compatibility adapter until callers migrate.

Justification/responsibilities: separate SQL lease/crypto/transport, hosted lifecycle remains API. Rules: original crypto purpose/key ring/tenant paths, five automatic attempts, two-minute lease, existing backoff/expiry/payload clearing, manual retry/history and per-store mail settings. Do not promise exactly-once SMTP: crash after send before acknowledgement is inherently uncertain; characterize, do not silently change guarantee.

API/Angular: same history/retry shapes; payload/secrets excluded. Database: same parameterized CAS, lease+attempts transaction; enqueue uses caller's context. Tests: competing workers/lease expiry/crash window, encrypted restart/restore, attempt limits/expiry. Acceptance: no plaintext durable payload or cross-tenant delivery; email/outbox/ops checks pass. Rollback: restore adapters while retaining key purposes/ring and schema so queued mail remains readable.

### Phase 10 — selected DTOs, result mapping and composition

10A files: new `src/Shop.Api/Contracts/Merchant/DeliveryContracts.cs`, `CurrencyContracts.cs`, `OrderStatusContracts.cs`; `src/Shop.Api/Controllers/Merchant/MerchantDeliveryController.cs`, `MerchantCurrenciesController.cs`, `MerchantOrderStatusesController.cs`; new `tests/Shop.RegressionTests/ManagedSettingsContractTests.cs`. Keep legacy DAL contracts until callers are migrated, no global relocation.

10B files: new `src/Shop.Api/Composition/AuthenticationRegistration.cs`, `DataRegistration.cs`, `EmailRegistration.cs`; `src/Shop.Api/Program.cs`; `src/Shop.BLL/Email/EmailService.cs`; new `src/Shop.Infrastructure/Notifications/StoreEmailComposer.cs`; new `tests/Shop.RegressionTests/HostCompositionTests.cs`; new `tests/Shop.Infrastructure.Tests/Notifications/EmailLocalizationTests.cs`.

Justification/responsibilities: explicit API DTO projections, then readable registration groups and awaited email composition. Program remains composition root; keep pipeline order visible. No hidden service locator or business rules in AutoMapper. Feature-local result mappers preserve existing outcomes.

Rules/API/Angular: exact serialized fields/case/null/enum/messages/bare errors, statusCode retained. New public codes/ProblemDetails/global error normalization require separate approval. Database: same model/migration assembly/history/startup upgrade logic and scoped lifetimes, no schema edit. Tests: exact JSON before/after, overposting prevention, mapping validation, cold startup/auth/host/modes, AR/EN email/CMS/fallback per tenant. Acceptance: selected endpoints no longer expose entities, extracted Application has no EF/HTTP dependencies, blocking scoped read removed with same mail output. Rollback: restore one DTO/registration group at a time, frontend unchanged.

## 7. Feature impact and test coverage gaps

Assertions were inspected statically, not executed. Counts of assertion sites are not coverage or runtime test counts: loops/fixtures/conditional paths differ. Missing below means no adequate focused proof was identified, not a claim that every related branch has no smoke check.

| Feature | Existing evidence retained | Additional required evidence before moving |
|---|---|---|
| Checkout/retry | checkout-integrity: cash/card, key/session/owner, replay/change, price replay, notification duplication, concurrent same key/restart. product-order: total/discount/area/variants/stock. | Exact status/body/casing/header snapshots; validation precedence and serialized fingerprint; injected failure between order/receipt/enqueue/commit; ambiguous commit/cancellation; missing settings. |
| Fulfillment | product-order: competing confirmations, state/stock and persisted variant identity. returns: delivered cannot reopen. | Exhaustive state x state x stock-flag and dynamic definition identity matrix; multi-line/enqueue rollback; real-provider concurrency outcomes. |
| Catalog/images/quota | product-order, storefront, upload-tracking, tenant-isolation and onboarding cover gallery/variant/stock/config flows. | Pure variant policy, null/empty/order/20-image limits, duplicate slug/error shape, concurrent quota, rejected mutation leaves data unchanged, bulk boundaries. |
| Returns | returns: ownership/private proof, partial quantities, replay, cap/reference, manual refund, repeated and parallel variant restock/other variant unchanged. | Full action/state matrix, stale and changed replay, precise floor rounding/zero, audit/enqueue rollback, unavailable original stock/overflow branches. |
| Auth/recovery | security-smoke + email-account-security: roles, reset revocation, single-use, purpose mismatch, expiry, enumeration-safe result. | Startup options and signing-key/issuer/audience negative matrix, raw serialization, concurrent consumption and tenant-proof tests. |
| Outbox | email-outbox: failed transport does not lose order, five attempts, restart/manual retry/history privacy. account email: replay dedup. | Fixed-time lease/backoff/expiry tests, competing worker and crash window, crypto purpose/key continuity, enqueue transaction fault injection. |
| Tenancy/plans/modes | tenant-isolation, deployment-profile, onboarding, marketplace: host/actor boundaries, quotas/features/trial/paid gates/aggregation. | Provisioning stage fault injection, simultaneous approvals and capacity, full middleware vs use-case actor matrix; mixed SQLite registry/PG tenant environment. |
| Operations | operations: restore rehearsal/assets/hash/private paths, recovery invalidation, schedules and safe logs. | No initial ops refactor; prove existing paths/key purposes/recovery behavior if adapters move. Never restore a real DB during verification. |
| Localization/frontend | localization/storefront/marketplace: filtering, translated search, composed AR email; Jasmine/Karma installed, no source specs found. | Data-wrapper/auth-interceptor/pending-checkout/runtime-guard tests; customer/merchant/platform browser smoke in AR/EN/mobile after affected contracts. No UI redesign in refactor. |
| Schema/providers | SchemaChecks Program.cs/PostgresChecks.cs + postgres-schema launcher; SQLite version upgrader and PG migrations. | Real-provider adapter constraint/transaction/CAS tests and before/after schema/history equality. EF InMemory cannot prove relational behavior. |

Future baseline runbook (NOT executed):

1. Record HEAD/dirty tree, dotnet SDK/runtime, no-restore resolved dependencies and production schema/migration/lockfile checksums. Never output effective secrets or use live tenant connection strings.
2. Build into dedicated verification output, never overwrite a running API's bin. Pass its DLL explicitly to security-smoke. Build SchemaChecks separately where required. Do not stop current API/UI.
3. Feature scripts rely on helpers/fixtures from security-smoke: use `pwsh -NoProfile -File tests/security-smoke.ps1 -ApiDll <isolated-built-dll> -AdditionalChecks <absolute-feature-script>` with a fresh isolated environment per run. Do not invoke feature extensions standalone. Original report commands suggesting this for all scripts standalone are insufficient.
4. postgres-schema-checks requires explicit PostgresBin; -ApiIsolation currently expects `src/Shop.Api/obj/verification-output/Shop.Api.dll`. Match the isolated build location before running. Use its temporary loopback cluster, not a production instance. Run affected workflows on PG as fixture support allows; document any gap rather than substituting SQLite.
5. dotnet test becomes meaningful after test projects exist. Angular build/focused Jasmine tests use existing locked tooling; no npm install/update. Translation coverage check remains required when messages/mapping are touched.
6. Save sanitized command/provider/pass-fail/count/duration/artifact manifests. Existing failures must be recorded, not asserted fixed or removed. Runtime pass status and coverage remain unknown until this approved execution.

Preserve every existing script/check: `security-smoke.ps1`, `checkout-integrity-checks.ps1`, `product-order-checks.ps1`, `returns-checks.ps1`, `tenant-isolation-checks.ps1`, `upload-tracking-security-checks.ps1`, `email-outbox-checks.ps1`, `email-account-security-checks.ps1`, `operations-checks.ps1`, `storefront-checks.ps1`, `localization-checks.ps1`, `deployment-profile-checks.ps1`, `merchant-onboarding-checks.ps1`, `platform-marketplace-checks.ps1`, `postgres-schema-checks.ps1`, and `Shop.SchemaChecks/Program.cs` + `PostgresChecks.cs`. No assertion removal/weakening.

## 8. Risk matrix

Likelihood is qualitative before controls; impact is business consequence.

| Risk | Likelihood / impact | Mitigation / gate |
|---|---|---|
| JWT guard breaks valid demos or alters tokens | High / critical | Baseline before guards, explicit temporary test keys, valid-config token parity; no rotation |
| Duplicate/lost checkout or broken retry recovery | Medium / critical | Same fingerprint/receipt/headers/status; parallel/restart/ambiguous commit tests |
| Double/partial stock deduction or restock | High / critical | Same CAS/status concurrency and transaction; later-write/enqueue failures, both providers |
| Cross-tenant session/data/asset leak | Medium / critical | Scoped tenant adapter, same host/token stamps, negative host/alias/actor tests; never singleton tenant data |
| DTO/error mapper silently breaks Angular | High / high | Freeze real shapes incl bare errors/casing, client retry/interceptor tests; no universal normalization |
| Provisioning partial store publicly active | High / critical | Faults at every stage, new-empty guard, Failed/unavailable until complete; manual reconciliation |
| Outbox encryption unreadable or uncertain duplicate delivery | Medium / high | Same purpose/key paths, lease/crash/restart proofs; no exactly-once SMTP promise |
| PG/SQLite behavior diverges | High / high | Both real providers, same isolation/SQL, no schema changes |
| Cancellation misreports committed order as not created | Medium / critical | Commit-boundary failure tests, same-key recovery, no invented NotCreated |
| New layers grow without value | Medium / medium | Feature ports only, no empty CRUD wrappers/frameworks/generic repos/namespace megamove |
| Async email content changes language/store settings | Medium / high | Cold-start per-tenant AR/EN email snapshots before blocking-read removal |
| Dependency upgrades obscure behavior regressions | High / high | Separate package/runtime proposal; inventory is not vulnerability clearance |

## 9. Measurable acceptance criteria and rollback

For each approved slice:

- Exact manifest/responsibility delta recorded before editing; baseline dirty files protected. No commit/push/deployment without separate explicit approval.
- Zero schema/migration/upgrader/seed/history/provider changes. Compare source checksums and isolated schema catalogs; retain row IDs and intended fixture effects.
- 100% of captured HTTP cases preserve status, shape/case/types/nulls/messages/headers after only documented nondeterministic normalization. Adding a field/code is not assumed universally safe.
- 100% of previously passing relevant regression checks remain passing, no removed/weakened checks. Both SQLite and PG persistence tests required for accepting extracted adapters; record blockers/failures honestly.
- Exhaustive existing OrderStatus transition and return state/action matrices, plus time/money/refund boundaries. Pure policy tests require no database or HTTP host.
- Application project has zero references to Api/DAL/BLL/SL/Infrastructure, ASP.NET, EF or provider packages; ports expose no IQueryable/DbContext/entity graphs/HTTP types. Keep explicit enum/contract translation tests.
- Converted controller actions only bind/authenticate/map/call use case: no SQL, transaction coordination, stock calculation or state machine in those actions. Untouched simple queries/CRUD may retain data access.
- Fault-injection tests show no partial order/receipt/outbox or return/audit/restock commit; actor/tenant spoof behavior unchanged. Preserve staged provisioning rather than pretend atomicity across DBs.
- Baseline build and focused unit/integration/Jasmine checks pass using isolated output. Backend-only slices leave storefront themes, AR/EN and responsive product behavior unchanged.
- Update this context at phase exit with actual files/tests/results/deviations/risks and rollback readiness. Stop on contract/security/schema ambiguity.

Rollback: reviewed restoration of only phase-specific code/wiring, never whole-tree reset. Git revert/commit still requires explicit approval. Do not roll back live database state, replay stock compensation or delete provisioned tenant DBs. Old code must continue reading unchanged receipts, queue payloads and return records. Leave partial provisioning unavailable for explicit operator action.

## 10. Unresolved decisions / proposed defaults

| ID | Required decision | Safe proposed default |
|---|---|---|
| U1 | Phase 0 exact JWT bounds, placeholder list and local provisioning | Explicit invalid-config rejection; preserve valid configured values/claims; generate isolated test secrets. Present precise bounds before coding. |
| U2 | Phase 1 test package versions and availability | net7-compatible xUnit/Test SDK; no mock package until demonstrated need. |
| U3 | Application/Infrastructure projects | Add only with first tested policy/adapter; keep BLL/SL transitional, no rename. |
| U4 | Global error contract/new codes/ProblemDetails | Deferred; existing shape/status/casing and bare errors preserved. |
| U5 | Quote/place differences and serialized request hashing | Preserve now; any normalization is a separate product proposal. |
| U6 | Merchant transition graph/refund authority | Protected current transitions; cash-only and manual refund records. |
| U7 | Provisioning retry/recovery improvement | Preserve Failed state/manual operator reconciliation; no automatic deletion/saga framework. |
| U8 | Runtime/package security/lifecycle update | Separate audited proposal; no current advisory clearance claimed. |
| U9 | Runtime baseline and coverage numbers | Unknown until approved isolated execution; static inspection is not a pass result. |

## 11. Persistent phase ledger

| Phase | Status | Actual production files changed this session | Evidence |
|---|---|---|---|
| Planning | APPROVED by user | Planning only | Findings, manifests and phase entry updates retained below |
| 0 | COMPLETE (approved continuation) | Program.cs, TokenService.cs; new JwtOptions/validator | Before/after builds and isolated HTTP suites passed; see execution update |
| 1 | COMPLETE | Test projects/specs/HTTP snapshots | .NET + Angular characterization passes |
| 2 | COMPLETE | Application policy project; controller policy calls | Full transition/discount matrix passes |
| 3 | COMPLETE | Fulfillment service + EF session + HTTP mapper | Stock/status rollback on SQLite and PG |
| 4 | COMPLETE | Checkout service/store/receipt codec and mapper | Retry/hash/atomic order-receipt-outbox verified |
| 5 | COMPLETE | Catalog lifecycle/variant policy + EF adapter | Galleries, identities and quotas verified |
| 6 | COMPLETE | Return policy/service/SQL store + facade | Version/audit/restock rollback verified |
| 7 | COMPLETE | Recovery service/store + host link adapter | Purpose, session, language and tenant checks pass |
| 8 | COMPLETE | Staged provisioning + six relocated tenancy helpers | Existing DB guard/stage failure/onboarding verified |
| 9 | COMPLETE with known baseline ops limitation | Queue/crypto/transport ports + SQL adapter | Lease/retry/key-ring tests pass; existing Windows blocked-recovery timeout retained |
| 10 | COMPLETE | Wire-identical DTOs + registration groups + async composer | Contract, cold scope, EN/AR, auth and frontend gates pass |

Planning-session output was REFACTORING_CONTEXT.md only. Subsequent authorized changes and phase manifests are recorded below. No permission for silent product/API changes or commit/push/deploy was inferred.


## Phase 0 execution update — 2026-10-27

User authorized continuation. Executed Phase 0 only; planning sections above describe the original planning-session limits, not current execution status. Detailed evidence and rollback: docs/32-refactoring-baseline.md.

Actual files: modified src/Shop.Api/Program.cs, src/Shop.SL/TokenManager/TokenService.cs, tests/security-smoke.ps1, README.md; added src/Shop.SL/TokenManager/JwtOptions.cs, src/Shop.Api/Configuration/JwtOptionsValidator.cs, tests/jwt-configuration-checks.ps1, tests/run-refactoring-baseline.ps1, docs/32-refactoring-baseline.md; updated this context. No additional production manifest files required; no new packages/projects.

U1 resolved for this slice: key >=32 UTF-8 bytes and no documented placeholder markers; issuer/audience nonblank; expiry positive Int32, omitted=120. No arbitrary lifetime cap/HTTPS issuer, no transformed config values. Shared startup settings prevent issuer/validator drift. Existing valid claim/session behavior preserved, including initially empty store_security_version.

Baseline and after builds passed. HTTP suites before/after: checkout 413/413, deployment 396/396, returns 697/696 (email-poll-count variation; all assertions/scenarios passed). JWT HTTP 172 checks and 14 startup/lifetime configuration cases passed. Invalid config verified to exit before file/DB initialization with redacted diagnostics. Schema/migration source and client lockfile hashes unchanged. PostgreSQL not rerun in this configuration-only slice; no all-provider certification claimed.

Existing warnings remain: NETSDK1138, NU1903 AutoMapper, NU1902 JWT. No upgrades/suppression. Next launch requires private key if using committed demo defaults; existing local key untouched. No live restart, DB operation, frontend/dependency change, commit, push or deploy.

Phase 0: COMPLETE; final test and working-tree review passed. Phase 1: NOT STARTED. Next: characterization/contract tests; refresh manifest and test package versions before implementation.


## Remaining phases execution authorization — 2026-10-27

User explicitly requested all remaining phases. Phase 1 entry: preserve Phase 0 dirty files. Proposed test-only packages xUnit 2.9.3, runner 2.5.6 and Microsoft.NET.Test.Sdk 17.8.0 (net7-compatible); no production package changes. Added manifest files: tests/api-contract-checks.ps1 (HTTP snapshots), tests/fixtures/refactoring/contracts.json; these complement the planned RegressionTests project and three Angular specs. Capture contracts with the existing Phase 0 DLL before production workflow edits. Gates: status/body/header parity, mapping protections, Angular retry/token behavior; no schema/front-end production change. Rollback removes only new test wiring; existing regression checks retained. Infrastructure/policy manifests will be refreshed at each entry.


### Phase 1 evidence and Phase 2 entry (2026-10-28)
10 .NET contract/mapping tests and 13 Angular tests passed. HTTP capture corrected to decode byte[] problem+json before parsing; initial long-running host expired its tokens after a wall-clock interruption, so it is rerun fresh rather than weakening auth checks. An unrelated local CartController message edit appeared while work was running; preserve it and exclude it from refactoring. Phase 2 exact manifests follow section 6: Application project, pure order/discount policy and IClock/SystemClock, Api reference/DI, controller policy calls, Application.Tests; no route/schema/frontend production edits. Existing branch order/messages are invariants; matrix tests and existing HTTP suites gate extraction. Rollback is policy-call/DI restoration only.


Phase 1 accepted: 10 .NET + 13 Angular tests pass; corrected baseline HTTP JSON snapshots captured and Phase 2 HTTP comparison passes. Phase 2 accepted: 263 pure cases; HTTP contracts and product/order regression pass (manifest phase2-ecc21b29362446b792bb62dac1a70d01). Phase 3 entry: section 6 files, consolidated OrderNotificationAdapter into the workflow session adapter to keep the existing shared-context enqueue inside the transaction; no independent notification service/commit. New IOrderFulfillmentSession is feature-specific, not generic UoW. Required tests include fake-session no-commit/conflict/cancellation and SQLite/PG transaction rollback; controller list unchanged. No schema or API change; rollback controller/DI only.

Phase 3 SQLite gates: 266 application tests, two real transaction rollback tests, unchanged HTTP snapshots/product-order checks. Additional test-only manifest file tests/refactoring-postgres-checks.ps1 composes existing isolation with infrastructure tests in the disposable PG cluster. No production database change. First PG run passed 33 schema assertions but could not find this extension because its earlier creation command timed out before execution; no test failure was suppressed. The cluster stopped normally; rerun uses an absolute extension path.

Phase 3 accepted: PostgreSQL 33 schema checks + 318 tenant HTTP checks + two PG transaction rollback tests passed; temporary cluster stopped. Missing pg_dump path was a test prerequisite resolved only in process environment. Phase 4 entry: planned CheckoutService/contracts/store/codec/tracking ports, EF adapter, API outcome mapper and controller/DI; additionally API Adapters/CheckoutBoundary.cs implements receipt codec + tracking + feature capability and mirrors existing wire DTOs. Keep order-number helper adapter-backed (no algorithm change). Hash stays computed from original API request; persisted receipt encoding stays existing ApiResponse<OrderConfirmationResponse>. Validation precedence, shared transaction, fresh replay proof, no reservation and cancellation ambiguity invariant. Tests: HTTP contracts, checkout/restart/concurrent, app/failure-injection cases and PG. Rollback old controller wiring only, no receipt/schema changes.

Phase 4 accepted: 270 application tests, 3 transaction integration tests on SQLite and PG, HTTP snapshots + checkout + returns pass; PG 33 schema +318 HTTP, cluster stopped. Phase 5 entry: planned Catalog service/contracts/store/policy, EF adapter, controller/DI, focused tests. Aggregate snapshots preserve entity IDs; adapter applies scalars and tracked children, no persistence types enter Application. Added internal catalog aggregate types in the planned contracts file. Existing sync SaveChanges and serializable create remain; no new update transaction/isolation. API read projections and raw contracts remain unchanged. Gate: variant references/gallery null-vs-empty/quota and product-order/tenant suites; rollback service/adapter wiring only.

Phase 5 accepted: 273 app tests, four integration tests on both providers; HTTP snapshots/product-order/deployment pass; PG33+318 and isolated cluster cleanup pass. Phase 6 entry: section 6 ReturnPolicy/ReturnService/contracts/IReturnStore/SqlReturnStore/facade/DI and tests. Keep owner/private-proof at existing HTTP boundary; facade receives Order and passes its trusted ID, store reloads inside serializable transaction. Same parameterized SQL/version/audit/refund strings and transaction; optional restock only Receive, manual refund unchanged. No schema/API change. Rollback facade implementation/DI only.

Phase 6 accepted: 303 app tests, five integration tests on SQLite/PG, unchanged HTTP snapshots/returns/tenant checks, PG33+318. Phase 7 entry: planned recovery service/contracts/port/SQL adapter and facade/controller/DI; added API Adapters/AccountLinkSettings.cs to keep HTTP language/host/config out of infrastructure. SQL/token hashing/credential stamps/expiry/purpose are retained byte-for-byte apart from IClock. No login/social/auth middleware changes; facade preserves registration verification caller. Tests: known/unknown recovery paths, existing account-email/localization and tenant proofs; rollback wiring only, never password/token data.

Phase 7 SQLite gates passed (306 app cases; HTTP snapshots/email-account/localization/tenant suites). PostgreSQL result is recorded below once complete. Phase 8 entry expanded manifest: physically relocate PlatformContext.cs, StoreScope.cs, StoreConnections.cs, StorefrontContent.cs, PlanFeatures.cs, DeploymentProfile.cs from Api/Tenancy to Infrastructure/Tenancy, retaining existing namespaces/type names and exact mapping/SQL to avoid a broad caller rename. These mutually dependent host-resident persistence helpers are needed by the provisioning adapter; no schema definition edits. Add explicit IConfiguration using where formerly supplied by Web SDK. No API assembly reference from Infrastructure. Planned provisioning contracts/service/ports/adapter and API mapper/controller/DI; consolidate registration and tenant initialization adapter as a scoped PlatformRegistrationStore with separately named stage methods, not a generic repository. Approval's staged failure/reset logic and existing new-empty DB guards preserved. Test gates: onboarding/marketplace/deployment + injected stage failures + both providers. Rollback wiring and file locations, never delete initialized DBs.

Phase 7 PG gate passed 33 schema +318 HTTP + five integration tests. Phase 8 HTTP contracts/onboarding/deployment/marketplace passed; 309 app tests pass. Infrastructure.Tests adds a framework reference to the already installed Microsoft.AspNetCore.App for ConfigurationBuilder in isolated provisioning tests (test-only, no package or production reference). An accidental renamed word inside one preflight error string was caught by source review and restored before final verification. Final rebuilt Phase 8 gates follow.

Phase 8 accepted: six SQLite/PG integration tests, 309 app cases, HTTP onboarding/deployment/marketplace/contract suites, PG33+318. Phase 9 entry: Application IEmailQueue/metadata and transport/protector/failure-journal ports; Infrastructure SqlEmailQueue and EmailPayloadProtector; API EmailOutbox compatibility facade + Adapters/OutboxFailureJournal.cs + DI. Worker lifecycle remains unchanged. Delivery/CAS remains one cohesive 80-line SQL adapter rather than an empty delivery wrapper. Host supplies unchanged DataProtection purpose StoreEmailOutbox/storeId through a narrow string protector, avoiding an ASP.NET dependency in Application/Infrastructure. Keep lease/attempt/expiry/backoff and history shapes. Tests: multi-worker lease/expiry, encryption restart, current email-outbox and operations/regression checks; rollback facade wiring only, never crypto purposes/key ring or queue data.

Phase 9: eight infrastructure tests and 11 regression tests passed (real protection key-ring compatibility included). Existing operations scheduling check failed on both Phase 0 control DLL and Phase 9: it waits 15 seconds while unconfigured scheduler defaults to 60 seconds. Production scheduler remains unchanged. Test harness now explicitly sets Operations__SchedulerPollSeconds=1, with prior environment restored; no assertions removed/timeouts weakened. Re-run both controls with identical test configuration. This test-only manifest addition is necessary to establish deterministic existing coverage.

Phase 9 accepted with a pre-existing operations limitation: PG33+318 and eight integration tests passed, 11 regression tests pass, API snapshots/email-outbox pass. With explicit scheduler cadence both original and Phase 9 pass the schedule assertions, then both fail at the existing Windows blocked-recovery child process failing to exit within 15s (instance-lock exception before guarded recovery). No production recovery protection or assertions changed. Treat as known baseline failure, not a passing full ops certification. Add test-only timeout child cleanup in tests/operations-checks.ps1 to prevent orphaned test processes; preserve failure. Phase 10 entry: exact section 6 DTOs/controllers + composition classes/Program and async StoreEmailComposer. Added Application/Notifications/IStoreEmailContent.cs, API/Adapters/StoreEmailContent.cs; EmailOptions is scoped and existing transport stays BLL. Remove only sync-over-async CMS read from DI; per-scope first message awaits same content, worker sends queued snapshot. Pipeline/startup upgrade ordering unchanged. HTTP snapshots expanded BEFORE DTO changes for governorates/areas/statuses. Gate: exact shape, enum/null/casing, mapping+email+startup+AR/EN+existing regressions; no schema/public-error normalization. Test files HostCompositionTests, ManagedSettingsContractTests, EmailLocalizationTests; rollback one mapping/registration group at a time.

Phase 10 gates in progress: 17 regression +10 infrastructure tests pass, full 10-suite HTTP manifest phase10-491d69fe36184c0b87480f40137f6bd1 passed. Async content initialization verified in EN/AR; DTO enum/null/nested fields serialized identically. Final review removes obsolete fulfillment controller email/logger injection, preserves direct PostgreSQL serialization-failure translation in catalog create, and removes SDK-added unused x86/x64 solution configs. Formatting limited to refactoring-owned C# files; unrelated CartController edit excluded. Final JWT, PG, Angular build/tests and source/schema hashes follow before marking complete.


## Final execution result — 2026-10-28

All authorized implementation phases 1–10 completed incrementally. Detailed final architecture/results: docs/33-refactoring-implementation.md. No commits, pushes, deployments, current server restart or real merchant database operation. API routes/request types/response envelope/messages/enum wire forms and middleware order retained. Existing CartController text edit is unrelated and preserved.

Final checks: 309 Application +10 Infrastructure +17 Regression tests =336 .NET tests passed; Angular production build +13 ChromeHeadless tests passed; 719 template phrases audited, zero missing. Final JWT matrix 14 configuration/lifetime cases +172 HTTP checks passed. PostgreSQL temporary-cluster run:33 schema assertions +318 tenant HTTP checks +10 infrastructure tests passed (7 provider-dependent transaction tests on PG, one SQLite platform guard and two pure email composition cases); cluster stopped normally. Ten-suite HTTP manifest phase10-491d69fe36184c0b87480f40137f6bd1 all passed; counts reflect nested suites/polling, not unique coverage percentage. Final focused HTTP confirmation is recorded separately.

Verified hashes/source diff: all Shop.DAL models/data/migrations unchanged; existing production package references and Angular manifest/lock unchanged. Api adds only Application/Infrastructure project references; test-only xUnit/runner/Test SDK packages and test framework reference documented. Six mutually dependent tenancy helpers moved to Infrastructure without renaming their legacy namespace/type names or changing platform model mappings. Scoped contexts and DataProtection application/purpose/key paths unchanged.

Accepted deviations: feature-local transaction session ports instead of generic UoW; cohesive SQL queue adapter rather than empty delivery wrapper; HTTP scalar copy keeps current contracts at edge; facade classes keep existing registration/return/worker callers. Untouched simple CRUD/query controllers may still use existing repositories/EF. BLL/SL and remaining DAL ViewModels are transitional by design, not a claimed full clean-architecture conversion.

Known baseline failure: operations-checks on BOTH Phase0 control and modified code hangs waiting for blocked offline-recovery child process to exit on Windows. Production lock/recovery behavior was not modified; test timeout cleanup added to stop only its child. Original scheduler polling mismatch (60s vs15s test wait) resolved solely via explicit test-only 1s cadence, no production default change. Operations suite remains failing at the pre-existing child-process exit check; no assertion removed or false pass. Existing .NET7/AutoMapper/JWT package warnings remain for a separate security/runtime upgrade, not hidden by this refactor.

U1/U2/U3 resolved for this execution. U4/U5/U6/U7 defaults preserved. U8 (package/runtime modernization) and the baseline Windows recovery-test issue remain open separate work. No approval implied for API normalization, payment gateway, schema changes or production release. Rollback remains phase-specific code/wiring restoration; no database compensation/reset or deletion is authorized.

Final focused confirmation passed on the exact final API DLL: src/Shop.Api/obj/refactoring-evidence/final-confirmation-c78ff6c394b4422baf07e1bce1299c10/manifest.json (HTTP contracts151 + checkout413). Baseline literal failure-message review found no missing message from the extracted checkout/order/catalog/provisioning controllers. Final diff check clean. All phase implementation work is complete with the explicitly retained pre-existing Windows offline-recovery test failure and package/runtime warnings.

## 2026-11-07 — Explicitly authorized database-provider change

User requested SQL Server for the platform and all merchants **with existing data preserved**. This is a separate feature after architecture refactoring, not an unapproved change during the original schema-preserving phases. No commit/push/deployment authorized. Detailed scope, exact component responsibilities, data invariants, regression approach and rollback are in docs/34-sqlserver-migration.md. Migration is staged to new databases; original SQLite files and image/key paths remain intact. Current state: implementation and provider verification in progress; activation awaits successful checks. Do not claim complete until actual transfer, hashes, tests and live startup are verified.

### SQL Server conversion — completed and activated locally

Final databases on localhost (Windows authentication): matjark_20261107_platform, matjark_20261107_store_0 (KidsClothingDemo), matjark_20261107_store_1 (DefaultStore). Verified before activation: all 73 source tables (492 rows) match full canonical hashes/counts; 60 asset/key files unchanged after restart. Original SQLite files retained; prior staging attempts left unpublished. Local overlay is ignored; no committed credentials/config switching for other installations.

Validation: Application 309, Regression 17, final Infrastructure 11 pass; retained SQLite Infrastructure 10 also passed. SQL Server HTTP suites: returns/account/outbox/checkout chain 678, native platform+merchant backup/real restore/CHECKDB 426; five-suite manifest sqlserver-final-148ace2f109f43c4a9c944795c81a12e (contracts151/localization433/onboarding362/marketplace358/deployment396). Exact final assembly tenant confirmation318 passed: sqlserver-confirmation-3012d74fde664d9e98cd4346a6b18048/manifest.json. One preceding confirmation exceeded its 30s client timeout during native backup; the SQL-Server-only harness now allows120s; no assertions removed. Final repeat passed in93s total. Original SQLite timeouts remain unchanged.

Live read-only verification: platform login/two stores, kids merchant login/16 products, uploaded image200, original customer login, both UI hosts200. Launcher36948 (verify before any future process operation; PID can be reused) owns the running UI/API. Existing usernames/password hashes were not rotated. No live test orders/products created, no commit/push/external deployment. Known framework/package advisories and old Windows SQLite offline-recovery failure are not claimed fixed. Detailed transfer/rollback/permissions in docs/34-sqlserver-migration.md. After future SQL Server writes, old SQLite copies are stale and cannot be used as a lossless rollback without reconciliation.

## 2026-11-09 — Unified SQL Server database explicitly authorized

User chose one database for the platform and every merchant, with per-merchant separation, on MAXSYSTEM. Chosen implementation is schema-per-tenant within one Matjark database, preserving overlapping IDs and APIs; it is not a shared-table TenantId rewrite. Exact responsibilities, migration/rollback and permission boundaries are documented in docs/35-unified-database-maxsystem.md. Sources are retained. Final Matjark staged import verified 75 tables/500 rows (including SQL Server schema-version metadata), plus peer/platform SQL permission rejection; not yet marked activated. Tests and final activation in progress. Unpublished Matjark_Stage* attempts retained, never overwritten. No commit/push/deployment authorized.

### Unified database completed and activated 2026-11-09

Matjark on .\MAXSYSTEM is now the active physical database. dbo=platform, tenant_defaultstore=original merchant, tenant_kidsclothingdemo=kids merchant;75 tables,500 source rows. All rows/identity counters copied and hashed before activation, then registered DB identities intentionally updated. Store principals are distinct WITHOUT LOGIN owners; cross-tenant/platform reads denied in actual SQL probes. Scoped connections disable pooling and impersonate only on open. Config SharedSchemas rejects unrelated databases and missing tenant schemas. Source databases/SQLite remain retained. Previous local overlay saved in transfer folder.

Regression evidence: shared schemas tenant chain318 passed (temp shop-security-df4d1a684452426bb796ff046657568f), returns/account/outbox chain679 (shop-security-6e454e1940d5486793c92efc0853f464), backups/actual restore426 (shop-security-7a6bcabfe2f44223895ac8b626332736), contract/architecture17. Isolated archives export a single schema only; platform backups cover the full shared database. Parameterized restores preserve DateTime2 precision and avoid bulk-copy metadata locking. Earlier failures were fixed and chains repeated without removing assertions. Source archives/proposed overlay/verification in src/Shop.Api/obj/unified-transfer/Matjark-20261109013835. Details docs/35-unified-database-maxsystem.md.

Live checks: existing platform/merchant/customer credentials work, two stores visible,16 kids products/two orders, existing image200, UI200. No live test order/product additions; no password rotation; no commit/push/external deploy. After new shared writes, old sources are stale: reconcile changes before rollback. Unrelated CartController local edit preserved. Known .NET/package advisory/old SQLite offline recovery issues remain separate.

## 2026-11-15 — Merchant order details (launch backlog item 3)
User explicitly requested implementation. Completed additive details API/merchant route, purchase-snapshot lines/current images, address/totals/payment, existing status action, transactional status events and print packing summary with English/Arabic responsive UI. New SQLite10/PostgreSQL migration/SQLServer2 schema; no existing data rewritten. Actual SQLServer startup upgraded both live schemas to2. Regression18, infrastructure12 on each SQLite/SQLServer, HTTP491 on each SQLite/shared SQL, tenant324 passed. Browser EN/AR desktop/mobile/print verified. Existing live order read only. PostgreSQL not rerun; prior warnings retained. Guide updated. Exact responsibilities, evidence and rollback caveats: docs/36-merchant-order-details.md. Unrelated CartController local edit preserved. No commit/push/deploy for this feature.

## 2026-11-15 — Shipping and COD collection (launch backlog item 4)
User requested implementation and confirmed two-stage collection/remittance plus direct collection. Added Application ShippingPolicy, Infrastructure OrderShippingService, merchant API/controller, order forms/journal and paginated collections route. Schema-only additions: OrderShipments/OrderShippingEvents, SQLite11/SQLServer3/PG migration. Existing order totals, statuses, payment state, stock and returns untouched. Append-only corrections, version and fingerprint replay, SQL update lock prevent duplicate/overcollection. Initial SQL concurrent-writer failure was an EF-wrapped deadlock; fixed locking and error-chain handling,19 SQL tests pass. SQLite19, regression18, HTTP564 on each provider and shared tenant336 pass. Browser isolated SQL fixture verifies lost-response+refresh+retry, remittance/reversal, EN/AR/mobile/print. PostgreSQL not rerun. Full responsibilities, invariants, evidence and rollback in docs/37-shipping-and-cod.md. User guide updated. Live activation verification pending. Unrelated CartController edit preserved; no commit/push.

Shipping/COD activation complete: local launcher39108 (verify identity before future process operations), both MAXSYSTEM schemas version3. Live kids/default order counts2/8 and checksum aggregates1866299662/1884030321 unchanged before/after; new live shipping journals empty. Existing kids merchant read-only shipping/collections endpoints and EN/AR desktop/mobile/print succeeded. No live test receipts or order edits. No commit/push.

## 2026-11-15 — Carrier directory and portal
User approved both direct merchant invitation and open carrier applications, and central platform-managed carrier accounts across stores. Implemented ShippingCompanies registry/account/session stamps; distinct Carrier JWT path; tenant-local CarrierJobs/Bids/Events with source-scoped registry resolution, optimistic version, serializable locks and replay fingerprints. Sanitized offers expose no customer/pickup contacts; only accepted assignment sees full details; cancellation/closed/source-order cancellation revokes future contact access. Reports do not mutate existing fulfillment/stock/cash; merchant confirms and reconciles through existing workflows. SaaS only; standalone manual shipping retained. SQLite12/SQLServer4/PG migration additive. API635 each SQLite/sharedSQL; tenant358; infrastructure22 both providers, then SQLite23 including new cancellation/independent-close cases; regression18. Browser actual three-role workflow639 checks and EN/AR desktop/mobile passed. Guide27 chapters with carrier role. Full design/evidence/rollback/scale limits: docs/38-carrier-portal.md. Final SQL edge-case verification/live activation pending. No commit/push; unrelated CartController local edit preserved.

Carrier portal completed/activated locally: SQL carrier-specific4 tests pass including cancelled-order privacy and independent merchant close; final regression18 and UI build pass. Both live MAXSYSTEM schemas version4; platform directory0 companies and tenant jobs0. Live order counts3 kids/8 default and checksums803397771/1884030321 match immediately before/after activation. Kids order count increased during user work before activation; no live test orders/companies/dispatches were inserted. Launcher14064 (verify PID/start ticks before later process operations). Registry/API read and carrier UI200 verified. Guide27 chapters. No commit/push. All feature work complete with documented limitations.

Carrier creation validation UX fix (2026-11-15): user screenshot showed disabled Add with no explanation. Existing 12-character password minimum was enforced silently by Angular. Kept backend/security rules unchanged; added persistent minimum/count helper, short-password error styling, required-field summary, optional-reset guidance and invalid-submit guards. Angular build passes. Browser verifies11 characters disabled with clear error,12 enabled/error cleared, Arabic390px no overflow; no live company submitted. Evidence ignored obj/company-validation-*; no commit/push.

## 2026-11-16 — Automatic opportunities and carrier dashboard
User explicitly requested all eligible shipping orders with limited details plus an improved carrier dashboard. Added read-only automatic summaries for confirmed/processing/ready orders without dispatch/manual carrier assignment; synthetic store-scoped handles create no rows on discovery. First interest creates one job/bid atomically and replays safely; merchant Prepare is required before approval/revealing contacts. Cancelled dispatches never reopen automatically. Added real filtered KPIs, views, region/store filters, pagination and EN/AR responsive dashboard. No schema/packages/auth changes. Carrier tests7 each SQLite/SQLServer, HTTP678 each, final browser721 plus actual Apply/Prepare/approval/filters EN/AR1440/390 pass. Guide updated. CSS warning6kB remains under10kB error limit; no budget changes. Detailed evidence/rollback in docs/39-carrier-dashboard.md. Live activation pending. No commit/push; unrelated CartController edit preserved.

Automatic carrier dashboard activation complete: launcher23276 (verify process identity before future operations). Live UI200/anonymous API401; before/after orders3 kids/8 default and checksum803397771/1884030321 unchanged, user's1 carrier account retained, no live jobs inserted. Final regression18 and production build pass (component CSS7.79kB warning retained, below10kB error threshold). Source schema4 unchanged. Final browser721 verifies actual EN/AR document language and mobile/desktop screenshots; final evidence shop-security-1aa96b6a81594289bee07444692be6c2. All requested work complete; no commit/push.

## 2026-11-16 — Carrier sign-in entry
Added dedicated /carrier/login component using the existing carrier login API/token, redirecting to /carrier after success. Visible entry in platform header/footer (including mobile), account choice, customer login and merchant login; store login links gated to SaaS. Existing /carrier embedded-login fallback retained for old links; no auth/backend/database changes. Browser verified home/account-choice navigation and EN/AR1440/390 with no overflow; no live registrations or orders changed. Build passes with pre-existing carrier dashboard CSS warning. No commit/push.

## 2026-11-16 — Isolated Makani client demo
User requested both temporary public access and persistent hosting, identified SmarterASP.NET, and has not created the hosting website yet. Added catalog-only Shop.DemoPack exporter, build-makani-demo.ps1 and process-identity-checked stop script. Added opt-in standalone same-origin SPA fallback in Program.cs; SaaS/default API routing and all API contracts unchanged. Export uses a fresh portable SQLite database (original MAXSYSTEM SQL remains unchanged), excludes all customers/orders/private platform and tenant operational data, copies only referenced DefaultStore uploads, generates fresh merchant/JWT secrets, disables outbound email/newsletter and sanitizes contact info. No original secrets/static-webassets manifests/store-data copied to deployable package. Password file outside web root/archive. See docs/40-makani-standalone-demo.md for boundary, deployment, tests and rollback.

Temporary demo private directory obj/makani-demo/preview-20261116-01; isolated API port4971, recorded PID20720 and tunnel31176 (verify ticks before stopping), public URL recorded in tunnel.err.log. Verified public HTTPS login, 15 products, create/update/delete temporary product, zero old customers/orders, configuration/credential URLs404, platform API404, browser login/products, no page errors/broken homepage images/overflow at1440/390. Original SQL counts8 default/3 kids confirmed unchanged. Hosting archive obj/makani-demo/hosting-20261116-01/makani-smarterasp.zip is unopened and has a local hostname placeholder; actual site creation/domain/HTTPS/upload pending user hosting dashboard. Separate hosting credentials from temporary demo. Builds pass; existing EOL/dependency/CSS advisories remain. No commit/push or hosting deployment.

Final verification: hosting ZIP247 entries, no original secret configs/static-webassets manifests/platform DB/store-data/logs/private access file. Extracted verification copy booted on4972; release login/products15/SPA200/private DB/config/API404 passed. Stopped verification PID4788 after start-time check; temporary4971 and tunnel remain running. External Chrome QA also passed HTTPS merchant login/products and1440/390. Original SQL counts8/3 unchanged. User confirmed no hosting website/domain yet; durable deployment pending new SmarterASP.NET website. Temporary URL https://congressional-park-acm-deer.trycloudflare.com, also saved in private demo-links.json. Archive itself was inspected but never started as a live runtime; only extracted throwaway verification copy started. No remote deployment completed.

## 2026-11-16 — Classic catalog variant checkout fix
User reported Arabic quote error despite stock. Reproduced root cause: classic catalog quickAdd always stored variantId=null, including HasVariants products101/102/etc whose stock exists only on variants. Fixed classic catalog to open product options before adding variant items; simple stocked products retain direct add and out-of-stock simple items are disabled. Added explicit cart item editing from basket and checkout summary, preserving saved quantity and replacing the original product/variant line only after customer confirms. Nonvariant products always submit null variantId even if obsolete variants remain. No backend stock rules/API/schema/seed quantities changed; unrelated CartController edit preserved. Arabic labels added.

Production frontend build passes with preexisting carrier CSS warning. Isolated extracted hosting verification process4972: browser reproduces old null-variant basket, repairs it, retains quantity2, quotes200, missing variant409, excess stock409, places a real dummy order through UI confirmation with correct variant/quantity; simple quick-add remains valid. Test order exists only in throwaway hosting-verify copy, not original SQL or public demo. Test script obj/makani-demo/variant-checkout-qa.cjs. Updated temporary demo static files and hosting package frontend; same public URL retained. No commit/push.

## 2026-11-16 — Platform home visual refresh, first iteration
User supplied matgarak.com/en and layan-store.matgarak.com/ar, then explicitly prioritized platform before merchant store. Read platform reference content; Layan unavailable to web reader and browser navigation timed out. Windows browser control subsequently stopped because current URL could not be verified; no rendered visual QA completed or parity claim. Implemented home-specific green/lime layout, live product preview, independent benefits/onboarding component, real published pricing/loading/retry/empty states, FAQ, responsive menu, Arabic/English labels and role login footer. Existing dynamic platform content and planId registration handoff retained; no API/auth/DB/dependency changes, original shared CSS untouched. Static copy check103 Arabic strings present; production build passes. Home CSS10.13kB warning under unchanged10.24kB error cap; preexisting carrier warning unchanged. See docs/41-platform-public-refresh.md for remaining visual/interaction checks and next registration/store phases. No commit/push.

Original local servers were stopped before this task's checks (ports5000/4300 refused). Started existing launcher -NoBrowser, PID36780 (verify start ticks before stopping). Temporary standalone demo is separate and not overwritten with platform content.

## 2026-11-16 — Authenticated merchant reference audit (incomplete)
User explicitly authorized their Chrome and provided login for matgarak.com/store/layan-store/account/profile, requesting read-only screen-by-screen comparison. Existing Chrome Matgarak window7212912 was already authenticated; profile and navigation inspected, no credentials entered or persisted, no saves. Next navigation/state capture timed out; fresh window recovery also timed out; alternate CUA binding timed out. Stopped UI. Only profile truly inspected, remaining menu links inventoried, not validated as working features. Preliminary repository-backed gap matrix and resume checklist in docs/42-matgarak-merchant-audit-in-progress.md. Merchant profile/team/billing/automatic offers/popups absent in inspected route/model scope; customer view basic and revenue sums all date/currency orders. No production code/dependencies/DB/external account changes this audit. Must finish actual screen inspection before claiming full reference parity review.

## 2026-11-16 — Screenshot merchant comparison and implementation report
User supplied Matgarak image.zip and requested a prioritized report. Reviewed all 33 original PNGs: 32 meaningful screenshots and one 33x64 irrelevant crop. Extracted evidence/contact sheets remain in ignored Shop.Api/obj; report includes an evidence index without credentials or team contact details. Verified gaps against current repository, distinguishing existing variants/images/order detail/returns/shipping/COD/translations/merchandising from missing staff permissions, quantitative inventory ledger, historical cost/profit, expanded customer management, marketing and content workflows. Identified merchant orders UI reads the first paged response without pagination controls; overview revenue currently sums order totals without payment/status filtering. Proposed additive M1-M8 phases, permissions matrix, acceptance criteria, business decisions, contract/data preservation and rollback constraints. Deliverables docs/reports/MATJARK_MERCHANT_GAP_REPORT_AR.md and printable RTL HTML. No production code, dependencies, database, external account or Git publication changes. Static screenshots do not prove reference backend behavior; live interaction audit remains incomplete. Next proposed phase M1 awaits implementation request.

## 2026-11-17 — Merchant workspace organization, first slice
User authorized beginning merchant dashboard organization. Added six navigation groups preserving all existing destinations and feature/SaaS/operations conditions; scoped green management shell, accessible current link, mobile menu and real dashboard shortcuts. Orders now explicitly request page/pageSize, show totals and previous/next, preserve query state, cancel stale reads, recover out-of-range pages, distinguish load/status errors, retain mutation failure and block duplicate pending status changes. Corrected earlier audit assumption: MerchantService requested50 despite backend default12; actual first-response-only issue holds. No backend/auth/stock/DB changes. Arabic labels added. Production build and six headless paging regression checks passed; isolated mocked65-order browser checks passed at1440/390, EN/AR, page4/back, menu/no document overflow; screenshots inspected. Docs43 records limits: setup checklist and server search/filter not yet implemented, other M1 consistency work remains. No commit/push/deployment. Existing unrelated work retained.

## 2026-11-17 — Merchant server-side order filters and basic setup checks
User asked to continue organization. Added optional search/status/payment/UTC date filters to current merchant orders route, applied before count/paging with stable timestamp/id ordering and input validation; small MerchantOrderListFilter adapter preserves request-scoped queries. Frontend URL/apply/reset keeps filters across page/details navigation and shows distinct no-match states. Added authenticated no-store merchant/setup read checks for category, active product, correct active variant/simple stock, configured active currency and matching active governorate/area; no writes. Dashboard checklist explains each condition, links existing screens, handles loading/failure without fabricated completion, excludes commerce-only checks in Catalog mode. No DB/schema/auth/tenant/checkout/stock changes. Docs44 details responsibility, scope, rollback and validation. Final production Angular build, nine headless checks, and21 backend regression checks passed, including invalid filter coverage. Isolated mocked API browser checks passed1440/390 EN/AR with filter URL apply/reset and checklist3/5, mobile screenshots inspected. No live SQL writes or external integrations. No commit/push/deployment.

## 2026-11-17 — Merchant products/customers organization
User requested continuing. Products default to browsable list with explicit Add/Edit editor, retained draft on Close, existing images/variant payload and saved-image verification preserved. Local full-response search/category/activity/available-stock filters, sorting and pagination; variant availability excludes inactive variants. Bulk selection clears with page/filter changes, only visible IDs sent, duplicate pending requests blocked and selection scope explained. Customers response mismatch fixed: API was paged but UI expected array. Added typed paged service, URL-based server search/marketing-consent filters and complete pagination with stale cancellation/retry/no-match handling. Optional backend params preserve defaults/envelope, scoped repos, roles and consent data; no schema/auth/tenant changes. Production build,14 merchant frontend checks and23 backend regression checks passed. Mocked45-product/65-customer Chrome QA EN/AR1440/390 passed paging/search/selection, editor2-image retention, customer page3/no-match/reset/no document overflow; Arabic mobile screenshots inspected. No real writes, commit/push/deploy. Docs45 includes scope, cost of full product loading and rollback. Staff/CRM/import-export remain later phases.

## 2026-11-17 — Per-store staff and permissions
User explicitly authorized staff/permissions and said continue during execution. Implemented store-local MerchantStaffRoles/Members, separate internal MerchantStaff account role, owner-only team APIs/UI,18 explicit permissions and4 editable presets, direct account creation, role assignment/disable/reactivate/reset, self password change, optimistic role/member checks and atomic stamp rotation. Existing Admin/Merchant owners and their sessions retain full access; no API edits/deletes/promotes owners. New staff require membership and signed staff stamp; auth rechecks active account/stamp and existing store binding/version. Global action filter fails closed for unmapped merchant controllers, scopes read/manage and financial/shipping actions consistently with command trimming; tenant access resolved lazily to avoid breaking platform/carrier requests. Staff guards/navigation/read-only controls and My access, Arabic/responsive. Additive SQLite13/SQL Server5 upgrades + Postgres migration/snapshot; no original live database changes, configured startup will apply upgrades after restart. Docs46 records pre-phase scope, exact responsibilities, behavior/permissions/rollback, usage and limitations (no invitation emails or ownership transfer). Production build and17 frontend checks,30 backend checks,24 SQLite schema assertions,400 SQLite HTTP checks,402 shared SQL Server MAXSYSTEM HTTP checks incl staff backup/restore,653 carrier/shipping regression checks passed on isolated data. PostgreSQL offline migration SQL checked, live Postgres not run. Mocked UI EN/AR1440/390 owner role/account and readonly staff guard checks passed, screenshots inspected. No credentials logged/persisted in reports, no commit/push/deployment; unrelated work retained.

## 2026-11-17 — Inventory movements ledger
User authorized recording stock movements. Added immutable per-store InventoryMovements with snapshot product/variant IDs/names/size/color/SKU, before/delta/after, kind/reason, trusted server actor, order/return references and UTC time. No backfill or seeded fake history, no delete/update API or cascading history FK. SQLite14/SQLServer6 and additive PostgreSQL migration/snapshot, balance constraints/indexes. Infrastructure writer participates in catalog create/update/delete/bulk transactions, fulfillment deduction/cancellation and inspected-return restoration; rollback covers ledger and quantity. Zero/no-op changes do not log, existing first stock-consuming status policy retained (OrderDeducted reason captures actual target name). Catalog quantity concurrency tokens plus optional product/variant ExpectedStockQuantity from frontend guard both server-load and stale-editor races; old clients may omit expected fields and retain old behavior. Optional StockChangeReason goes only to audit; image verification retry refreshes expected values. Auth actor adapter, catalog.view read API with paged search/kind/product/variant/UTC filters and no-store. EN/AR responsive ledger page, scoped product links, no order-detail links without orders.view. Docs47 records scope/files/rules/acceptance/rollback/usage/limits. Production build,22 frontend,309 application,32 backend regression,34 SQLite infrastructure checks passed;11 isolated SQLServer transactional checks passed;463 HTTP on SQLite and463 shared MAXSYSTEM SQLServer passed incl stale variant409, role denial/actor, replay, cross-store, deletion history and ledger backup/restore;655 carrier/order/shipping/COD HTTP checks and24 SQLite schema assertions passed. PostgreSQL offline script only, no live PG. Mocked UI1440/390 EN/AR checked, Arabic screenshots inspected; ignored QA inventory-movements-qa.cjs. No original live Matjark DB/public demo changes, no commit/push/deploy. Local restart applies configured additive upgrade; do not run old backend concurrently against upgraded store. Cost valuation/CSV/warehouses/separate adjustment API remain later; adjustments use current product editor. Unrelated CartController edit and all existing regression checks retained.

## 2026-11-17 — Product cost and merchandise profitability
User authorized cost/profitability and continued execution. Added private nullable manual UnitCost/Currency/CostVersion per simple product/exact variant; no implicit parent or FX fallback. Isolated merchant cost API validates active currency, two decimals, optimistic revision and stock concurrency. Existing catalog writes/DTOs preserve private costs; JsonIgnore guards accidental entity serialization. Fulfillment captures cost/currency/time once at the first actual stock deduction under its existing transaction, including captured-unknown; rollback covers snapshot and stock/ledger. Already consumed historical orders remain unknown; later edits/replays/cancellation do not revalue snapshots. Added pure profitability policy and tenant-scoped delivered-order report, UTC placement cohort, one currency, discounts and recorded refunds, actual restock COGS reversal, unknown/tax-refund/unsettled-return warnings. Full gross profit is null when incomplete; known subset is explicitly labelled. Shipping/tax/fees/overhead excluded; this is merchandise gross profit, not net profit or collected cash. Existing sales overview unchanged.
Three independent permissions costs.view/costs.manage/profitability.view, navigation/guards/read-only staff UX, EN/AR responsive cost editor and historical order breakdown, product-filtered links. SQLite15/SQLServer7 additive upgrades and PostgreSQL migration/model snapshot. SQL archive importer allows only missing additive cost fields from old backups, with unknown/zero revision defaults, core-column validation and rollback retained. No backfill/destructive migration. Docs48 has pre-phase contract, files, acceptance/rollback, implementation/usage, tests and limitations.
Validation: API/Angular production builds pass;321 application tests,41 SQLite infrastructure tests,35 regression tests (incl offline PG script/privacy/permissions),27 SQLite schema assertions,7 focused real SQLServer cost/archive/concurrency tests passed.530 real shared MAXSYSTEM SQLServer HTTP checks passed including tenant isolation, cost privacy/ignored generic input, confirmations/replay, returns/refunds, independent read-only permissions and backup/restore. SQLite HTTP suite also validated (final count recorded in docs48).28 Angular merchant checks passed; mocked Chrome EN/AR1440/390 validated exact variant/revision save, paging/back, read-only/guards, unknown/loss display, no overflow; Arabic screenshots inspected. Live PostgreSQL not run. Existing .NET7/JWT/AutoMapper and unrelated CSS advisories remain. Original live Matjark DB, public demo and unrelated edits (including CartController text) untouched; normal restart applies configured additive schema. No commit/push/deploy. Manual costing only; valuation/FIFO, purchase receipt ledger, shipping/net margin and large-cohort DB aggregates remain separate future features.

## 2026-11-17 — Product tools phase1
User requested product tools and explicitly chose suggested order: export/bulk first, import with preview afterward. Added catalogCsv allowlisted UTF8-BOM quoted/formula-neutralized report (one row per variant incl inactive; excludes private costs), filtered/visible-selected exports, duplicate into unsaved inactive editor with zero stock/no IDs/no SKUs/no expected quantities and independent gallery arrays; normal create API/quota applies on Save. Added bulk action chooser for existing base-price/activate/hide endpoints; visible-page selection and catalog.manage checks remain; explanatory variant-price/visibility scope. ProductManagementService rejects negative bulk price/no action. No schema/auth/DTO/route changes. Docs49 captures pre-phase scope/files/rules/rollback and delivery. API/Angular builds and9 targeted Angular tests pass; focused real SQLite and SQLServer tests preserve images/variants/cost/stock and no false ledger entries. Mocked browser EN/AR1440/390 actual CSV download/privacy, duplicate draft, bulk payload, read-only controls and overflow passed, Arabic screenshot inspected. No live data changes/commit/push/deploy. Import validation/preview is next phase; current export is catalog report, not yet an import contract.

## 2026-11-17 — Product import with validation preview
User authorized continuing the agreed product-tools sequence. Added create-only CSV importer with dedicated strict UTF8/comma template (1MiB/200 data records/100 products), grouped unique slug keys and exact size/color rows, private cost exclusion, inactive products, explicit currency and store-local existing reference IDs. Pure parser validates quoted/multiline CSV, field/row/count limits, consistent group fields, IDs/quantities/price precision/SKUs/images. Infrastructure preview has no writes; commit repeats slug/SKU/reference/currency/quota checks inside serializable transaction. Shared BuildNew construction preserves existing create behavior. Catalog save and trusted inventory actor write opening stock, all products/variants and a new durable CatalogImportReceipts UUID/hash/result row atomically; replay returns IDs, changed content409. Wrapper classifies EF-deep SQLServer deadlock and returns safe conflict after rollback; no global retry changes. Nullable costs remain unknown. No overwrite/update/imported HTML/cost/XLSX or remote image downloads; HTTPS/own uploads only.
Added SQLite16/SQLServer8 additive supplemental receipt table and PG migration; no EF model snapshot change needed for this raw supplemental table. Import metadata/preview/commit all require catalog.manage, same tenant boundary, no-store responses; Angular Products/import page/link/guard with template/reference ID guide, upload/preview/errors/variant rows, stable-key retry and success, EN/AR/mobile. Docs50 records pre-phase files/contracts/tests/rollback and usage/limitations.
Verified API/Angular production builds;329 application,46 SQLite infrastructure,38 regression incl offline PG script/permissions,29 SQLite schema assertions,4 isolated real SQLServer import tests incl rollback/concurrent replay passed.576 HTTP SQLite and576 shared MAXSYSTEM SQLServer checks passed (preview/no-write, inactive items/stock actor/unknown cost, replay, conflicting key, validation/currency, role/tenant denial, backup/restore).37 Angular merchant checks and mocked browser EN/AR1440/390 template/upload/error/variant preview/stable retry/readonly/no overflow passed; Arabic screenshots inspected. Live PG not run. Original live Matjark DB/public demo untouched; startup applies additive upgrade. Existing package/EOL/CSS warnings remain, unrelated edits preserved. No commit/push/deploy.

## 2026-11-17 — Merchant customer profile
User explicitly authorized starting customer profile after product tools/import. Added store-scoped /merchant/customers/:id and list-name links: read-only contacts/account type/created date/marketing consent; paged linked order history/custom status/payment state/detail links; delivered grand totals separated by recorded currency (tax/shipping included, before refunds, not cash receipts); paged return history with historical product, quantity/state/restock/refund. Only CustomerId establishes order linkage; guest email/phone matching never merges identities. No customer credential/email/consent edits.
Infrastructure CustomerProfileService projects explicit safe DTOs, no costs/passwords/social IDs; exact CustomerId and tenant scope throughout. customers.view for profile/internal-note reads, additional orders.view for orders/totals and returns.view for returns. New customers.manage implies customer view only and grants append-only private text notes. Actor ID and current username are trusted server values, timestamps UTC; no edit/delete endpoint or customer DTO/navigation exposing notes. Atomic single-row insert with UUID PK and identical-text replay, changed-key-content409; failed confirmation preserves client draft/key. Existing API/list contracts and staff permissions preserved. CustomerNote model/context/index/restrict FK + SQLite17/SQLServer9 upgrade and PostgreSQL migration/snapshot are additive. Docs51 captures pre-phase exact groups/rules/acceptance/rollback, implementation and limitations.
Verified API/Angular production builds,50 SQLite infrastructure checks,4 focused isolated SQLServer profile checks,40 regression incl safe DTO/permission/offline PG SQL,31 SQLite schema assertions,41 Angular merchant checks.630 real HTTP checks each SQLite and shared MAXSYSTEM SQLServer passed including direct endpoint/section denials, forged actor rejection, owner/reader/note-writer role boundaries, replay/conflict, pagination, tenant privacy and verified note backup/restore, while retaining previous import/catalog/cost/order/stock/returns/staff checks. Mocked Chrome EN/AR1440/390 profile paging/back, separate currencies, returns, literal note text/XSS inertness, same-key retry, restricted sections/no write controls and no overflow passed; Arabic screenshots inspected. No live PostgreSQL test. Original Matjark DB/public demo unchanged; restart applies configured additive schema. No commit/push/deploy; existing EOL/dependency/CSS warnings and unrelated edits remain. Read-only account data, no guest merge/CRM email sends; very large lifetime delivered histories use narrow in-memory amount aggregation for SQLite decimal compatibility.

## 2026-11-17 — Store settings, content and themes
User authorized settings/content/themes. Extended existing StorefrontContent JSON document (no schema migration) with optional same-store raster logo, address/HTTPS social links/WhatsApp digits, browser title/meta description, custom colors/corners and plain-text published/draft About/Shipping/Returns/Privacy/Terms pages. Public JSON/translations and page endpoints exclude unpublished pages. Existing classic/kids keys and API version/CAS retained; new boutique key uses existing managed storefront/card/catalog/cart capabilities with scoped editorial styling. Classic catalog now honors saved hero copy/top banner, photo/age cards, featured selections, second banner and benefits, plus configured navigation/promotions/footer contacts/pages. Logo/primary/accent/corner tokens apply on public storefront only; platform/merchant/carrier/access management styling stays separate. No demo seeding, product/stock/order or auth changes. Legacy classic custom-color defaults off; Kids primary/red strip preserved; primary/accent foregrounds derived for readability. SEO metadata client-rendered only.
Reorganized /merchant/storefront into same-component settings/content/themes query tabs and3 sidebar links. Draft survives tab changes, Save includes all tabs, CAS conflict keeps draft. Explicit reload asks before discarding. Identity/contact/activity/marketplace, content/page/collection editors, three theme cards/palettes/local preview and existing currency/shipping/notification/language links preserve permissions and standalone locking. All document writes retain design.manage plus existing StorefrontDesign feature gate. Added design-only editor-options (IDs/names only) rather than granting catalog/stock/cost access; internal document/options no-store. Upload uses existing validated endpoint; saved public skin never installs packages or runs user HTML/CSS/JS. Docs52 contains pre-phase exact groups/contracts/acceptance/rollback, usage, evidence and limitations.
Verified API/production Angular builds;57 SQLite infrastructure tests,7 focused isolated SQLServer presentation tests,40 regression tests,52 full frontend checks plus6 focused editor/theme checks after explicit-reload addition passed.665 real HTTP checks each SQLite and shared MAXSYSTEM SQLServer passed including draft/public translation privacy, publication404, invalid/cross-store logo/social/colors/pages, CAS, design-only metadata and isolation/backup/restore plus prior customer/import/catalog/cost/order/stock/staff regressions. Mocked Chrome EN/AR1440/390 editor draft/theme/palette/tab/CAS retention, actual Boutique/Classic public rendering and white-primary/black-button contrast, pages/draft404, no management skin leak or overflow passed; Arabic screenshots inspected. Existing .NET7/JWT/AutoMapper and unrelated platform/carrier CSS warnings remain, no budget increase. No original live DB/public demo writes, commit/push/deploy. Appearance publishes on Save (no persistent appearance drafts/version history); plain-text policy drafts private; no SSR/domain provisioning/rich HTML/theme code installation. Deploy matched backend/frontend to avoid older writers dropping new JSON fields.

## 2026-11-18 — Marketing preparation and platform account directory completed
- Added versioned MarketingWorkspace supplemental schema (SQLite18 / SQLServer10 /
  additive PostgreSQL migration), pure consent/segment policies, merchant service/API,
  independent marketing.manage permission, Newsletter plan gating, EN/AR marketing hub.
- Preserved customer opt-out precedence, dedupe, saved exclusions, optimistic version
  conflicts and tenant isolation. Draft/Archived only; no outbound email or attribution.
- Added read-only PlatformAdmin user directory: central operators/applications/carriers
  and explicitly scoped store owner/staff/customer projections. No credential exposure,
  implicit fanout, identity merge, role changes or authentication semantic changes.
- Validation: application333, infrastructure SQLite60, focused SQL marketing3,
  regression42, schema33, Angular58; HTTP729 each SQLite/shared SQL Server; API and
  production frontend builds passed. EN/AR desktop/mobile browser checks passed and
  screenshots reviewed (mocked UI fixtures; real APIs validated separately by HTTP).
- Usage, acceptance, rollback and limits: docs/53-marketing-and-platform-users.md.
- Remaining: real email sender/unsubscribe/delivery monitoring; large-audience scale
  benchmark; further account-management workflows beyond the delivered directory.
  Existing .NET/package advisories retained, no live PostgreSQL test. No original live
  DB mutation, commit, push, deployment or message sending.

## 2026-11-18 — Promotion automation and employee invitations
- Added bounded coupon rules, best automatic selection/no stacking, transactional usage
  quota and per-authenticated-customer caps; quote/read and receipt replay never consume
  twice. Preserved manual invalid-code behavior and current order/stock flow.
- Added managed bilingual/scheduled offer popups with store theme and real deduplicated
  view/click/server-attributed placed-order analytics; delivered order value by currency.
- Added owner-issued/revoked/rotated email invitations with hashed single-use tokens,
  expiry, trusted tenant origin, employee credential choice and encrypted atomic outbox.
  Existing direct staff creation and current permission/session semantics remain.
- Schema SQLite19 / SQLServer11 / additive PG migration, no destructive operations.
- Validation: application335, infrastructure SQLite66, focused SQL growth6, regression42,
  schema33; real HTTP798 SQLite and798 shared SQL Server, Angular68; production builds;
  EN/AR/mobile screenshots and interaction checks. One transient SQL backup failure was
  investigated; export plus two complete subsequent SQL HTTP runs passed.
- docs/54-promotions-and-staff-invitations.md records behavior, exact files, rollout,
  rollback and remaining large-store analytics/SMTP/live PG limitations. No live-data
  edits during tests, campaign sending, commit, push or deployment. Dev invitation/account
  link fallback is configurable and Development now matches the existing4300 UI launcher.

## 2026-11-18 — Visual Studio one-click full UI
- Selected Shop.Api startup project and Shop Full UI profile in the actual Shop
  Visual Studio window; saved local ActiveDebugProfile (ignored .csproj.user).
- launchSettings.json puts full UI first and resolves the launcher via ProjectDir.
- start-local/stop-local now restart only PID/start-time-verified recorded processes,
  wait for port release, retain child identities and refuse unrelated port owners.
- local-process-job.ps1 uses Windows KILL_ON_JOB_CLOSE for owned server processes;
  actual Shift+F5 proved both 5000 and4300 listeners stop, including descendants.
- Actual F5 builds and serves both API/UI HTTP200; browser opens automatically.
  Default browser destination is public platform homepage; administration remains linked.
- Found and replaced an old Nov16 launcher with stale backend/frontend watcher through
  the verified workspace marker. No unrelated application was stopped. Business code,
  auth rules and database configuration unchanged. Normal startup runs existing additive
  schema initialization. No commit/push. Usage: docs/55-visual-studio-full-ui.md.

## 2026-11-18 — Platform/access identity consistency
- Fixed blank home CTA text at its source: the broad anchor color rule excluded buttons.
- Added access.css scoped green/cream identity and unified access header/language controls.
- Merchant registration now has responsive intro and personal/business/plan cards, separate
  plan-load retry preserving draft fields, and the same validation/submission/status flow.
- Reviewed/unified account choice, customer/merchant access, recovery, invitation acceptance
  and carrier login. Recovery/carrier login render the access shell; auth guards unchanged.
- Validation: production Angular build,70 tests; EN/AR built-UI browser checks including
  320px overflow, actual CTA contrast and mocked submit; screenshots reviewed. Restarted
  from Visual Studio; real public plans API returned200 and existing Chrome UI updated.
- No backend/schema/dependency changes or real application submission; no commit/push.
  File list, behavior, verification and rollback: docs/56-platform-access-ui-identity.md.

## 2026-11-18 — Merchant sign-in incorrectly reached new registration
- Verified legacy merchantLoginHostGuard forced platform-host login links to registration.
  Removed redirect; all existing entry links now reach the sign-in route.
- Platform login resolves an explicitly entered registered active store host using a
  narrow public rate-limited lookup; navigation carries no token/password. Tenant and
  standalone credential login APIs and actor isolation remain unchanged.
- Failed merchant store refresh returns to sign-in, preserving safe intended destination.
- Validation: API/UI builds;75 Angular tests;410 SQLite checks and414 shared SQL Server
  checks (four extra resolver/state cases on SQL); EN/AR browser link, error, tenant
  transition, tenant-only credentials, standalone and mobile checks; screenshot reviewed.
- No schema/account/role changes, real credential use, commit/push. Usage/rollback scope
  and file list: docs/57-merchant-signin-entry.md. Local backend needs normal F5 restart
  for the additive public lookup endpoint if still running an older build.

## 2026-11-18 — Automatic shared-schema merchant storage
Implemented server-generated durable store references in SharedSchemas SQL Server mode; admin approval/direct creation no longer require per-store configuration. Legacy configured references and separate mode preserved. No migration or real application approval. Verified 437 isolated shared-SQL HTTP checks, three resolver tests, application regression tests and Angular behavior checks. Details, files, risks and rollback: docs/58-automatic-store-storage.md.


## 2026-11-18 — Merchant credential entry and interactive login
Replaced platform domain prompt with username/email and password authentication. Verified current tenant accounts yield one-time, store-bound 60-second handoffs; multiple matches show verified store choices. Customer/merchant login responsive identity refreshed with EN/AR, password visibility, pending/errors and validation. No database changes. Process-local ticket and tenant-search scaling limits documented in docs/59-merchant-credential-entry.md. Tests cover tenant isolation and replay, no real user credentials altered.

### Layan local browser correction
Verified live server CORS failures for http://layan.localhost:4300, while direct store GET succeeded. Allowed known localhost development ports 4200/4300 only; production configured origins unchanged. Corrected misleading expired-handoff error for network failures. Restarted local workspace server and verified actual response/preflight headers; 8 regression tests and 84 Angular checks passed. No database or credential changes.


## 2026-11-19 — Guided storefront setup and template sections
Resolved hidden-tab validation silently disabling Save. Added required/optional guidance, format examples, inline errors and linked cross-tab summary; photo errors point to the actual item. Templates configure palette and home block order/visibility with a draft preview and optional advanced colors. JSON homeLayout is additive with bounded keys and no migration. Verified 88 Angular, eight presentation and 424 isolated HTTP checks plus EN/AR desktop/mobile browser flows. No live merchant draft or catalog data edited. Files, acceptance and rollback: docs/60-simple-storefront-editor.md.

## 2026-11-19 — Atelier fashion template
Added an opt-in atelier storefront theme with ivory/charcoal palette, portrait fashion imagery layout, split campaign and responsive editorial styling. Merchant picker/default block order and server whitelist updated; no existing merchant theme or content changed. Verified 88 Angular and eight presentation tests plus EN/AR browser fixtures. Details: docs/61-atelier-fashion-theme.md.


## 2026-11-19 — Template setup assistant (AI deferred by user)
Added activity-based preparation, clickable editable preview, fill-missing/explicit-replace modes, unpublished sample pages and undo before save. No AI calls or API credentials used. Explicit placeholder flags permit temporary illustrations while preserving tenant image ownership; no mock stock/products/prices are created. Verified 95 Angular, nine persistence and 430 isolated HTTP checks plus EN/AR desktop/mobile browser flows. Details and rollback: docs/62-guided-storefront-starter.md.

## 2026-11-19 — Natural banner fit and palette correction
Fixed legacy RTL mirroring plus forced image crop/height and copy overlap in Atelier. Complete artwork now sits beside top-aligned text; mobile stacks without stretching. Default warm ivory/brown/blush palette and promotion contrast corrected, explicit custom colors retained. Verified actual Layan artwork in both languages at desktop/mobile widths and 95 Angular checks. No live content or artwork edited. Details: docs/63-banner-natural-fit.md.


## 2026-11-19 — Brand-informed setup and optional page placement
Added logo/header reuse/upload and optional locally sampled/manual palette before template generation. Explicit identity choices persist without overwriting existing banner copy in fill mode. Page links can appear in header, footer or both; old documents default footer and drafts never enter navigation. Verified 100 Angular, ten persistence and 435 HTTP checks plus EN/AR mobile browser fixtures. No live merchant content modified. Details: docs/64-brand-guided-setup-navigation.md.


## 2026-11-25 — End-to-end sale audit
Executed isolated SQL Server sale/shipping (632 checks), returns/outbox (749 checks), and real Angular browser journeys in AR/EN with registered customer, variant checkout, merchant fulfillment, two-stage COD, partial return, inspection and manual refund. Browser fixture harness: 460 HTTP checks, plus browser assertions. Fixed customer/mobile return form overflow and non-wrapping money, and clarified/enforced existing mandatory merchant return notes and refund input requirements. Angular suite 103 passed. No live Layan orders, stock, financial movement or messages changed. Release limits and reproduction: docs/65-sale-journey-audit.md.

Follow-up evidence: final money-column formatting was confirmed in the complete SQLite browser journey (AR/EN, 460 HTTP checks). The repeated SQL fixture creation timed out during post-login, before scenarios; earlier SQL sale/return/browser runs passed. SQL connection/resource investigation remains a release follow-up. No service configuration changed.

## 2026-11-26 — SQL test preparation and browser preflight
Read-only SQL investigation found 212 existing test databases / 6144 MB allocated; connection currently healthy, no confirmed historical timeout root cause. Added test-only serialized fixture preparation, readiness/name/output guards, explicit 30s fixture connection timeout and failure-stage reports without DDL replay/cleanup. Browser test now resolves the installed runtime and preflights before SQL allocation. Verified both builds, existing-output refusal, lock-contention safety and successful full AR/EN SQL browser journey plus 460 HTTP checks. No database deletion, global SQL setting or live app behavior changes. Details: docs/66-sql-fixture-reliability.md.
