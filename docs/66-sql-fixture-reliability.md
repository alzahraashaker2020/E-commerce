# SQL fixture investigation — 2026-11-26

## Observed evidence
The previous failure occurred while preparing a new fixture, during post-login, before the browser sale scenarios. Read-only diagnostics on `.\MAXSYSTEM` now showed a responsive connection (972ms in the health tool), available OS memory, no SQL low-memory flags, and 212 existing `matjark_test_*` databases with 6144MB allocated. Most existing sessions were internal SQL data-warehouse services, not application sessions. These observations do not prove the historical timeout's root cause; retained databases are a maintenance concern, not a confirmed explanation by themselves.

The report `src/Shop.Api/obj/sql-health-review.json` contains only instance/fixture metadata: test database names, creation dates, states and allocated sizes. It does not authorize deletion or prove that every prefix-matched database is unused. No database, SQL service, global memory setting or connection-pooling/isolation policy was changed.

## Changes (test tooling only)
- Shared `tools/SqlFixturePreparation.cs`, linked by the two fixture executables: bounded exclusive file lease serializes provisioning, read-only SQL readiness/name check runs before DDL, generated names/existing output are guarded, and fixture-only connect timeout is explicitly 30 seconds.
- No automatic replay of CREATE/DDL after an uncertain result. Failures emit an exit failure plus a credential-free `.failure.json` showing the stage and database name, with no cleanup performed. The lease releases on disposal/process exit.
- Read-only `--sql-health <output.json>` option in the unified fixture tool.
- Browser test runtime resolution now prefers installed project Playwright or `SHOP_TEST_PLAYWRIGHT`, then discovers the installed desktop runtime via the Windows package API. It no longer embeds an obsolete application version path. `SHOP_TEST_CHROME` can override the browser executable.
- The security harness checks browser prerequisites before allocating a sale-browser SQL fixture. No npm install/download, dependency upgrade or production app behavior change was introduced.

## Validation
Both fixture tool builds passed. Existing-output refusal preserved the original file hash before any SQL provisioning. A deliberately held fixture lease caused a bounded failure at `waiting-for-fixture-lock`, with no SQL preparation/retry/deletion. Read-only health reporting passed.

One fresh shared SQL fixture then completed preparation in 13.6 seconds. The actual Angular/browser sale flow passed in Arabic and English: registration, variant cart/checkout, merchant fulfillment, two-stage COD, partial return, inspection and recorded refund; the harness also passed 460 HTTP checks. Evidence: `src/Shop.Api/obj/sql-fixture-verified-journey.log` and fixture `shop-security-dbd4512027ed45038c1a69108f2a8468` screenshots. This closes the previously blocked repeat-verification step, but does not establish that the historical transient timeout can never recur.

## Remaining maintenance and rollback
Additional successful test runs retain additional test databases; there is deliberately no automatic destructive retention policy. Review actual references, active sessions and required evidence before separately approving cleanup. Live Matjark/Layan data was not modified. Supported-runtime/security updates and hosting readiness remain separate release work.

Revert fixture helper links/call sites and the browser preflight/resolver to roll back tooling only. No migration, live database rollback, commit, push or deployment is involved. Keep the existing successful and failed regression evidence.
