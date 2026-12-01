# Generated security-smoke fixtures only; include previous workflow regressions.
. (Join-Path $PSScriptRoot 'catalog-import-checks.ps1')
$profileHost='alpha.localhost';$profileOwner=$costOwner
$customerRows=StoreJson $profileHost GET '/api/merchant/customers?search=same-customer' $profileOwner
$customerId=@($customerRows.items|Where-Object email -eq 'same-customer@example.invalid')[0].id
AssertValue ($customerId -gt 0) 'Customer fixture is linked by its account ID'
$root="/api/merchant/customers/$customerId"
$profile=StoreJson $profileHost GET $root $profileOwner
AssertValue ($profile.customer.id -eq $customerId -and $profile.canManageNotes -and $profile.canViewOrders -and $profile.canViewReturns) 'Owner sees full customer profile'
$orders=StoreJson $profileHost GET "$root/orders?page=1&pageSize=1" $profileOwner
AssertValue ($orders.totalCount -gt 0 -and $orders.items.Count -eq 1) 'Linked order history is server-paged'
$customerReturns=StoreJson $profileHost GET "$root/returns?page=1&pageSize=1" $profileOwner
AssertValue ($customerReturns.totalCount -gt 0 -and $customerReturns.items.Count -eq 1) 'Linked returns are server-paged'
$noteBody=@{requestKey=[guid]::NewGuid().ToString();text='PRIVATE-CUSTOMER-NOTE';actorName='FORGED';actorId='forged';createdAtUtc='2000-01-01'}
$note=StoreJson $profileHost POST "$root/notes" $profileOwner $noteBody
AssertValue ($note.actorName -eq 'merchant' -and [datetime]$note.createdAtUtc -gt [datetime]::UtcNow.AddMinutes(-5)) 'Note author and time are trusted server values'
$replay=StoreJson $profileHost POST "$root/notes" $profileOwner $noteBody
AssertValue ($note.id -eq $replay.id) 'Note replay returns original record'
$conflict=@{}+$noteBody;$conflict.text='Different text'
$null=StoreJson $profileHost POST "$root/notes" $profileOwner $conflict 409
$null=StoreJson $profileHost POST "$root/notes" $profileOwner @{requestKey=[guid]::NewGuid().ToString();text=' '} 400
$notes=StoreJson $profileHost GET "$root/notes" $profileOwner
AssertValue ($notes.totalCount -eq 1 -and $notes.items[0].text -eq 'PRIVATE-CUSTOMER-NOTE') 'Private note saved exactly once'
$null=StoreJson $profileHost DELETE "$root/notes/$($note.id)" $profileOwner $null 404
$null=StoreJson $profileHost GET '/api/merchant/customers/2147483647' $profileOwner $null 404
$null=StoreJson $profileHost GET $root $ledgerCustomer $null 403
$null=StoreJson $profileHost GET $root $ledgerStaff $null 403
$null=StoreJson $profileHost GET "$root/orders?page=2147483647&pageSize=100" $profileOwner $null 400
AssertValue (($profile|ConvertTo-Json -Depth 10) -notmatch 'passwordHash|externalId|securityStamp|unitCost') 'Customer profile never returns credentials or private costs'
$null=StoreJson $profileHost POST '/api/merchant/staff/roles' $profileOwner @{name='Customer profile readers';permissions=@('customers.view')}
$team=StoreJson $profileHost GET '/api/merchant/staff' $profileOwner;$profileRole=@($team.roles|Where-Object name -eq 'Customer profile readers')[0]
$null=StoreJson $profileHost POST '/api/merchant/staff/members' $profileOwner @{username='profile-reader';email='profile-reader@example.invalid';password='Customer-Profile-Password-123';roleId=$profileRole.id}
$profileToken=(StoreJson $profileHost POST '/api/merchant/auth/login' '' @{username='profile-reader';password='Customer-Profile-Password-123'}).token
$limited=StoreJson $profileHost GET $root $profileToken
AssertValue ($null -eq $limited.purchases -and !$limited.canViewOrders -and !$limited.canViewReturns -and !$limited.canManageNotes) 'Customer-only staff do not receive order aggregates or write access'
$null=StoreJson $profileHost GET "$root/orders" $profileToken $null 403
$null=StoreJson $profileHost GET "$root/returns" $profileToken $null 403
$null=StoreJson $profileHost POST "$root/notes" $profileToken $noteBody 403
$null=StoreJson $profileHost GET "$root/notes" $profileToken
$null=StoreJson $profileHost PUT "/api/merchant/staff/roles/$($profileRole.id)" $profileOwner @{name='Customer profile readers';version=$profileRole.version;permissions=@('customers.manage')}
$profileToken=(StoreJson $profileHost POST '/api/merchant/auth/login' '' @{username='profile-reader';password='Customer-Profile-Password-123'}).token
$access=StoreJson $profileHost GET '/api/merchant/session' $profileToken
AssertValue ('customers.view' -in $access.permissions -and 'orders.view' -notin $access.permissions) 'Manage notes implies customer view but not order/financial access'
$staffNote=StoreJson $profileHost POST "$root/notes" $profileToken @{requestKey=[guid]::NewGuid().ToString();text='Employee follow-up'}
AssertValue ($staffNote.actorName -eq 'profile-reader') 'Employee note retains its real author'
$null=StoreJson 'beta.localhost' GET $root $profileToken $null 401
$betaCustomers=StoreJson 'beta.localhost' GET '/api/merchant/customers?search=same-customer' $tokens.Beta
$betaId=@($betaCustomers.items|Where-Object email -eq 'same-customer@example.invalid')[0].id
$betaNotes=StoreJson 'beta.localhost' GET "/api/merchant/customers/$betaId/notes" $tokens.Beta
AssertValue ($betaNotes.totalCount -eq 0) 'Matching accounts in another store cannot see notes'
$backup=Request POST ("/api/platform/operations/backups/"+$stores.Alpha.id) $platformToken;ExpectStatus $backup 200 'Customer notes back up'
$id=($backup.Content|ConvertFrom-Json).data.id
ExpectStatus (Request POST ("/api/platform/operations/backups/"+$id+'/verify') $platformToken) 200 'Customer notes restore and verify'
Write-Host 'Customer profile: owner/read/manage scopes, paged order/return history, note replay/author/privacy, role isolation and verified backup passed.'
