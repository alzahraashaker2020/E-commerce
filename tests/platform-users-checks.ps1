. (Join-Path $PSScriptRoot 'marketing-checks.ps1')
ExpectStatus (Request GET '/api/platform/users') 401 'Platform users anonymous denied'
ExpectStatus (Request GET '/api/platform/users' $ledgerCustomer) 401 'Customer cannot inspect platform users'
ExpectStatus (Request GET '/api/platform/users' $mOwner) 401 'Merchant owner cannot inspect platform users'
$options=Request GET '/api/platform/users/options' $platformToken;ExpectStatus $options 200 'Platform user store selection available'
$safe=($options.Content|ConvertFrom-Json).data
AssertValue (($safe|ConvertTo-Json -Depth 10) -notmatch 'connectionKey|databaseIdentity|passwordHash|securityStamp') 'Directory metadata has no database or credential material'
foreach($kind in @('operators','applications','carriers')){
 $response=Request GET "/api/platform/users?kind=$kind&pageSize=1" $platformToken;ExpectStatus $response 200 "Read central account type $kind"
 $data=($response.Content|ConvertFrom-Json).data
 AssertValue ($data.items.Count -le 1 -and ($data|ConvertTo-Json -Depth 10) -notmatch 'passwordHash|securityStamp|connectionKey') 'Central directory is paged and safe'
}
foreach($kind in @('merchants','staff','customers')){
 $response=Request GET ("/api/platform/users?kind=$kind&storeId="+$stores.Alpha.id+'&pageSize=1') $platformToken;ExpectStatus $response 200 "Read store account type $kind"
 $data=($response.Content|ConvertFrom-Json).data
 AssertValue ($data.items.Count -le 1 -and $data.totalCount -gt 0 -and $data.storeId -eq $stores.Alpha.id -and ($data|ConvertTo-Json -Depth 10) -notmatch 'passwordHash|securityStamp|permissionsJson|connectionKey') 'Store directory remains explicitly scoped and projected'
}
$alpha=Request GET ("/api/platform/users?kind=customers&storeId="+$stores.Alpha.id+'&search=same-customer') $platformToken;ExpectStatus $alpha 200 'Read Alpha matched customer'
$beta=Request GET ("/api/platform/users?kind=customers&storeId="+$stores.Beta.id+'&search=same-customer') $platformToken;ExpectStatus $beta 200 'Read Beta matched customer'
$a=($alpha.Content|ConvertFrom-Json).data.items[0];$b=($beta.Content|ConvertFrom-Json).data.items[0]
AssertValue ($a.email -eq $b.email -and $a.storeId -ne $b.storeId -and $a.name -ne $b.name) 'Same email stays a different store identity'
ExpectStatus (Request GET '/api/platform/users?kind=customers' $platformToken) 400 'No implicit all-store customer read'
ExpectStatus (Request GET '/api/platform/users?kind=customers&storeId=not-registered' $platformToken) 404 'Unknown store cannot choose arbitrary connection'
ExpectStatus (Request GET '/api/platform/users?kind=unknown' $platformToken) 400 'Unknown directory kind rejected'
ExpectStatus (Request GET '/api/platform/users?kind=operators&page=2147483647&pageSize=100' $platformToken) 400 'Directory offset overflow rejected'
Write-Host 'Platform users: all account types, explicit store scope, same-email isolation, safe projections, pagination and role denial passed.'
