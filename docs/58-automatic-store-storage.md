# Automatic merchant storage in the unified SQL Server database

## Decision and behavior
In `Database:Layout=SharedSchemas`, approval and direct store creation accept an empty ConnectionKey. The server generates `AutoStore_<32 hex GUID characters>` and persists it using the existing Store record. The connection resolver derives `tenant_auto_<GUID>` using the server's PlatformConnection. No connection passwords or new per-store configuration entries are required. Existing configured references continue to resolve.

The admin UI obtains the authenticated `platform/onboarding/options` capability and hides the technical reference field only in automatic mode. If options cannot load, creation/approval is blocked. Store hostname still requires an intentional administrator choice; this feature does not configure external DNS.

## Changed responsibilities and files
- Infrastructure/Tenancy/StoreConnections.cs: durable generated-reference resolution, SQL Server/shared-layout validation.
- Infrastructure/Provisioning/PlatformRegistrationStore.cs: assign reference before existing preflight checks; application GUID provides stable identity across competing approvals.
- Application/Provisioning/StoreProvisioningService.cs: release a pending approval claim even when preflight throws.
- Api/Controllers/Platform/PlatformController.cs: permit omitted references for server-side layout validation.
- Api/Controllers/Platform/MerchantApplicationsController.cs: authenticated capability metadata.
- Angular platform overview and merchant applications components, Arabic translations: automatic setup explanation, conditional field and payload.

## Preserved rules and database impact
No migration or data conversion. New stores receive fresh schemas through the existing provisioner; existing schemas are neither adopted nor deleted. Platform authorization, merchant credentials, plan/trial validation, atomic approval claim, tenant identity checks and activation flow remain in place. Separate database deployments retain configured-reference validation. Existing API routes and response formats are retained; the options endpoint is additive.

## Verification
- 437 shared SQL Server HTTP checks passed using isolated fixture databases, including competing approvals (one success/one conflict), replay rejection, merchant login, tenant isolation, plans, direct creation, duplicate host rejection and backup verification.
- Generated connection resolver: three unit tests cover restart-stable mapping, schema isolation and unsupported-layout/malformed-reference rejection.
- Application regression suite plus preflight-exception claim-release test.
- Angular tests cover automatic payload, legacy reference payload and failed capability loading.

No real merchant application was approved as part of testing.

## Operational limits and rollback
The shared SQL Server service account needs the existing schema-provisioning permissions. Failed setup remains unavailable and requires operator review; no destructive automatic cleanup is introduced. Monitor existing provisioning failures and backups.

To stop new automatic provisioning, revert the UI/approval generation changes while retaining generated-reference resolution for stores already created. Removing that resolver would make those stores unavailable. Back up the platform and tenant schemas before any operational rollback. Never drop schemas to retry an approval.
