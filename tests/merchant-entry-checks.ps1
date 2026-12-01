. (Join-Path $PSScriptRoot 'tenant-isolation-checks.ps1')
$entry=Request GET '/api/platform/merchant-access?host=alpha.localhost'
ExpectStatus $entry 200 'Public merchant entry resolves explicit ready store'
$data=($entry.Content|ConvertFrom-Json).data
AssertValue ($data.host -eq 'alpha.localhost' -and @($data.PSObject.Properties).Count -eq 1) 'Merchant entry exposes only the registered host, never accounts or connections'
ExpectStatus (Request GET '/api/platform/merchant-access?host=https%3A%2F%2Falpha.localhost') 400 'Merchant entry refuses a URL in the host contract'
ExpectStatus (Request GET '/api/platform/merchant-access?host=platform.localhost') 400 'Platform is not a merchant login destination'
ExpectStatus (Request GET '/api/platform/merchant-access?host=not-registered.localhost') 404 'Unregistered destinations cannot receive merchant sign in'
ExpectStatus (Request GET '/api/platform/merchant-access?host=ALPHA.LOCALHOST') 200 'Store lookup normalizes hostname case'
ExpectStatus (Request PUT ("/api/platform/stores/"+$stores.Beta.id+'/state') $platformToken @{state='Suspended'}) 200 'Suspend isolated fixture store'
ExpectStatus (Request GET '/api/platform/merchant-access?host=beta.localhost') 404 'Suspended store cannot be selected for sign in'
ExpectStatus (Request PUT ("/api/platform/stores/"+$stores.Beta.id+'/state') $platformToken @{state='Active'}) 200 'Restore fixture store state'
$null=StoreJson 'alpha.localhost' POST '/api/merchant/auth/login' '' @{username='merchant';password='Merchant-Isolation-12345'}
Write-Host 'Merchant entry: public exact-host lookup, safe projection and unchanged tenant authentication passed.'
