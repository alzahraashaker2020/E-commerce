# Run through security-smoke.ps1. Existing tenant checks provision isolated Alpha/Beta.
. (Join-Path $PSScriptRoot 'tenant-isolation-checks.ps1')
$hostName='alpha.localhost'
# The preceding recovery checks deliberately revoke Alpha sessions; obtain a fresh owner session.
$owner=(StoreJson $hostName POST '/api/merchant/auth/login' '' @{username='merchant';password='Merchant-Isolation-12345'}).token
$null=StoreJson $hostName POST '/api/merchant/staff/roles' $owner @{name='Catalog readers';permissions=@('catalog.view')}
$team=StoreJson $hostName GET '/api/merchant/staff' $owner
$role=@($team.roles|Where-Object name -eq 'Catalog readers')[0]
AssertValue ($null -ne $role) 'Owner can create staff role'
$null=StoreJson $hostName POST '/api/merchant/staff/members' $owner @{username='catalog-reader';email='catalog-reader@example.invalid';password='Employee-Test-Password-123';roleId=$role.id}
$login=StoreJson $hostName POST '/api/merchant/auth/login' '' @{username='catalog-reader';password='Employee-Test-Password-123'}
$staff=$login.token
$access=StoreJson $hostName GET '/api/merchant/session' $staff
AssertValue (!$access.isOwner -and 'catalog.view' -in $access.permissions -and 'finance.view' -notin $access.permissions) 'Staff access is explicit and limited'
$null=StoreJson $hostName GET '/api/merchant/products' $staff
$null=StoreJson $hostName GET '/api/merchant/sales/overview' $staff $null 403
$null=StoreJson $hostName GET '/api/merchant/customers' $staff $null 403
$null=StoreJson $hostName GET '/api/merchant/collections' $staff $null 403
$null=StoreJson $hostName GET '/api/merchant/staff' $staff $null 403
$null=StoreJson $hostName GET '/api/merchant/operations/status' $staff $null 404
$null=StoreJson $hostName POST '/api/merchant/products' $staff @{name='Unauthorized';categoryId=1;basePrice=10;stockQuantity=2;isActive=$true} 403
$null=StoreJson $hostName POST '/api/merchant/staff/roles' $staff @{name='Escalation';permissions=@('catalog.manage')} 403
$null=StoreJson 'beta.localhost' GET '/api/merchant/products' $staff $null 401
$team=StoreJson $hostName GET '/api/merchant/staff' $owner
AssertValue (($team|ConvertTo-Json -Depth 8) -notmatch 'passwordHash|Employee-Test-Password') 'Staff list never returns passwords'
$member=@($team.members|Where-Object username -eq 'catalog-reader')[0]
$null=StoreJson $hostName PUT "/api/merchant/staff/members/$($team.owners[0].id)" $owner @{roleId=$role.id;revision=$member.revision;isActive=$false} 404
$null=StoreJson $hostName POST '/api/merchant/staff/roles' $owner @{name='Owner';permissions=@('catalog.view')} 400
$null=StoreJson $hostName PUT "/api/merchant/staff/roles/$($role.id)" $owner @{name='Catalog readers';version=$role.version;permissions=@('customers.view')}
$null=StoreJson $hostName GET '/api/merchant/products' $staff $null 401
$login=StoreJson $hostName POST '/api/merchant/auth/login' '' @{username='catalog-reader';password='Employee-Test-Password-123'};$staff=$login.token
$null=StoreJson $hostName GET '/api/merchant/customers' $staff
$null=StoreJson $hostName GET '/api/merchant/products' $staff $null 403
$team=StoreJson $hostName GET '/api/merchant/staff' $owner;$member=@($team.members|Where-Object username -eq 'catalog-reader')[0]
$null=StoreJson $hostName PUT "/api/merchant/staff/members/$($member.id)" $owner @{roleId=$role.id;revision=$member.revision;isActive=$false}
$null=StoreJson $hostName GET '/api/merchant/session' $staff $null 401
$null=StoreJson $hostName POST '/api/merchant/auth/login' '' @{username='catalog-reader';password='Employee-Test-Password-123'} 403
$team=StoreJson $hostName GET '/api/merchant/staff' $owner;$member=@($team.members|Where-Object username -eq 'catalog-reader')[0]
$null=StoreJson $hostName PUT "/api/merchant/staff/members/$($member.id)" $owner @{roleId=$role.id;revision=$member.revision;isActive=$true}
$null=StoreJson $hostName GET '/api/merchant/session' $staff $null 401
$login=StoreJson $hostName POST '/api/merchant/auth/login' '' @{username='catalog-reader';password='Employee-Test-Password-123'};$staff=$login.token
$null=StoreJson $hostName PUT '/api/merchant/session/password' $staff @{currentPassword='Employee-Test-Password-123';newPassword='Employee-Changed-Password-123'}
$null=StoreJson $hostName GET '/api/merchant/session' $staff $null 401
$null=StoreJson $hostName POST '/api/merchant/auth/login' '' @{username='catalog-reader';password='Employee-Test-Password-123'} 401
$null=StoreJson $hostName POST '/api/merchant/auth/login' '' @{username='catalog-reader';password='Employee-Changed-Password-123'}
$ownerAccess=StoreJson $hostName GET '/api/merchant/session' $owner
AssertValue ($ownerAccess.isOwner) 'Existing owner session retained full access'
$staffBackupResponse=Request POST ("/api/platform/operations/backups/"+$stores.Alpha.id) $platformToken
ExpectStatus $staffBackupResponse 200 'Staff-enabled store can be backed up'
$staffBackup=($staffBackupResponse.Content|ConvertFrom-Json).data
ExpectStatus (Request POST ("/api/platform/operations/backups/"+$staffBackup.id+'/verify') $platformToken) 200 'Staff tables and relationships restore in isolated verification database'
Write-Host 'Staff role enforcement, session revocation, password change and cross-store isolation passed.'
