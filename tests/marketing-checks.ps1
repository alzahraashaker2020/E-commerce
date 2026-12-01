. (Join-Path $PSScriptRoot 'store-presentation-checks.ps1')
$mHost='alpha.localhost';$mOwner=$themeOwner
$null=StoreJson $mHost POST '/api/account/register' '' @{email='marketing-yes@example.invalid';fullName='Marketing yes';password='Marketing-Customer-12345';marketingConsent=$true}
$null=StoreJson $mHost POST '/api/account/register' '' @{email='marketing-no@example.invalid';fullName='Marketing no';password='Marketing-Customer-12345';marketingConsent=$false}
$d=StoreJson $mHost GET '/api/merchant/storefront' $mOwner;$d.newsletterEnabled=$true;$null=StoreJson $mHost PUT '/api/merchant/storefront' $mOwner $d
foreach($email in @('marketing-yes@example.invalid','marketing-no@example.invalid','marketing-signup@example.invalid')){$null=StoreJson $mHost POST '/api/storefront/subscribe' '' @{email=$email;consent=$true}}
$hub=StoreJson $mHost GET '/api/merchant/marketing' $mOwner
AssertValue (!$hub.sendingEnabled) 'Marketing prepares drafts without sending messages'
$audience=StoreJson $mHost GET '/api/merchant/marketing/audience?pageSize=100' $mOwner
AssertValue (@($audience.items|Where-Object email -eq 'marketing-yes@example.invalid').Count -eq 1 -and @($audience.items|Where-Object email -eq 'marketing-no@example.invalid').Count -eq 0) 'Consent dedupe and customer opt-out precedence'
$workspace=$hub.workspace;$stale=($workspace|ConvertTo-Json -Depth 15)|ConvertFrom-Json
$workspace.campaigns=@(@{id=[guid]::NewGuid().ToString();name='Prepared campaign';subject='Subject';body='Message';segment='all';lapsedDays=90;couponCode='';state='Draft'})
$workspace.suppressions=@(@{email='MARKETING-YES@example.invalid';reason='Customer requested exclusion'})
$saved=StoreJson $mHost PUT '/api/merchant/marketing' $mOwner $workspace
$null=StoreJson $mHost PUT '/api/merchant/marketing' $mOwner $stale 409
$audience=StoreJson $mHost GET '/api/merchant/marketing/audience?pageSize=100' $mOwner
AssertValue (@($audience.items|Where-Object email -eq 'marketing-yes@example.invalid').Count -eq 0 -and @($audience.items|Where-Object email -eq 'marketing-signup@example.invalid').Count -eq 1) 'Saved suppression removes contacts without changing consent'
$bad=($saved|ConvertTo-Json -Depth 15)|ConvertFrom-Json;$bad.campaigns[0].state='Sent'
$null=StoreJson $mHost PUT '/api/merchant/marketing' $mOwner $bad 400
$null=StoreJson $mHost GET '/api/merchant/marketing/audience?segment=unknown' $mOwner $null 400
$null=StoreJson $mHost GET '/api/merchant/marketing' $ledgerCustomer $null 403
$null=StoreJson $mHost GET '/api/merchant/marketing' $ledgerStaff $null 403
$null=StoreJson $mHost POST '/api/merchant/staff/roles' $mOwner @{name='Marketing team';permissions=@('marketing.manage')}
$team=StoreJson $mHost GET '/api/merchant/staff' $mOwner;$role=@($team.roles|Where-Object name -eq 'Marketing team')[0]
$null=StoreJson $mHost POST '/api/merchant/staff/members' $mOwner @{username='marketing-team';email='marketing-team@example.invalid';password='Marketing-Employee-12345';roleId=$role.id}
$mStaff=(StoreJson $mHost POST '/api/merchant/auth/login' '' @{username='marketing-team';password='Marketing-Employee-12345'}).token
$null=StoreJson $mHost GET '/api/merchant/marketing' $mStaff
$null=StoreJson $mHost GET '/api/merchant/customers' $mStaff $null 403
$null=StoreJson 'beta.localhost' GET '/api/merchant/marketing' $mStaff $null 401
$betaHub=StoreJson 'beta.localhost' GET '/api/merchant/marketing' $tokens.Beta
AssertValue ($betaHub.workspace.campaigns.Count -eq 0 -and $betaHub.workspace.suppressions.Count -eq 0) 'Campaign drafts and exclusions stay isolated'
$limitedPlan=Request POST '/api/platform/plans' $platformToken @{name='Marketing limited fixture';priceMinor=10000;currency='EGP';periodMonths=1;maxProducts=50;isActive=$true;features=@('Discounts','StorefrontDesign')}
ExpectStatus $limitedPlan 200 'Create isolated plan without newsletter'
$planId=($limitedPlan.Content|ConvertFrom-Json).data.id
$betaSubscription=StoreJson 'beta.localhost' GET '/api/merchant/subscription' $tokens.Beta
ExpectStatus (Request POST ("/api/platform/stores/"+$stores.Beta.id+'/subscription') $platformToken @{action='Assign';planId=$planId;version=$betaSubscription.subscription.version}) 200 'Assign isolated plan without newsletter'
$null=StoreJson 'beta.localhost' GET '/api/merchant/marketing' $tokens.Beta $null 403
$backup=Request POST ("/api/platform/operations/backups/"+$stores.Alpha.id) $platformToken;ExpectStatus $backup 200 'Marketing drafts and exclusions back up';$id=($backup.Content|ConvertFrom-Json).data.id
ExpectStatus (Request POST ("/api/platform/operations/backups/"+$id+'/verify') $platformToken) 200 'Marketing workspace restores and verifies'
Write-Host 'Marketing: draft-only workflow, consent precedence/dedupe, exclusions, CAS, role/plan/tenant boundaries and backup passed.'
