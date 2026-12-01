. (Join-Path $PSScriptRoot 'merchant-entry-checks.ps1')
ExpectStatus (Request POST '/api/platform/merchant-entry' '' @{username='unknown';password='Wrong-Password-12345'}) 401 'Unknown merchant has generic credential error'
ExpectStatus (Request POST '/api/platform/merchant-entry' '' @{username='merchant';password='Wrong-Password-12345'}) 401 'Wrong password exposes no store choices'
$entry=Request POST '/api/platform/merchant-entry' '' @{username='owner@example.invalid';password='Merchant-Isolation-12345'}
ExpectStatus $entry 200 'Merchant signs in with email without a domain'
$choices=@(($entry.Content|ConvertFrom-Json).data.stores)
AssertValue ($choices.Count -eq 2) 'Only password-verified stores appear as choices'
$alpha=@($choices|Where-Object host -eq 'alpha.localhost')[0]
AssertValue ($alpha.code.Length -eq 64 -and @($alpha.PSObject.Properties).Count -eq 3) 'Handoff contains only store name, hostname and short-lived opaque code'
$null=StoreJson 'beta.localhost' POST '/api/merchant/auth/handoff' '' @{code=$alpha.code} 401
$signed=StoreJson 'alpha.localhost' POST '/api/merchant/auth/handoff' '' @{code=$alpha.code}
AssertValue ($signed.role -eq 'Merchant') 'Correct tenant exchanges one-time handoff for merchant session'
$null=StoreJson 'alpha.localhost' POST '/api/merchant/auth/handoff' '' @{code=$alpha.code} 401
$null=StoreJson 'beta.localhost' GET '/api/merchant/products' $signed.token $null 401
$null=StoreJson 'alpha.localhost' POST '/api/merchant/auth/login' '' @{username='owner@example.invalid';password='Merchant-Isolation-12345'}
ExpectStatus (Request PUT ("/api/platform/stores/"+$stores.Beta.id+'/state') $platformToken @{state='Suspended'}) 200 'Suspend fixture before central authentication'
$entry=Request POST '/api/platform/merchant-entry' '' @{username='merchant';password='Merchant-Isolation-12345'}
ExpectStatus $entry 200 'Username entry also works without store host'
AssertValue (@(($entry.Content|ConvertFrom-Json).data.stores).Count -eq 1) 'Suspended stores are never offered'
ExpectStatus (Request PUT ("/api/platform/stores/"+$stores.Beta.id+'/state') $platformToken @{state='Active'}) 200 'Restore fixture after entry checks'
Write-Host 'Direct merchant login: email/username, verified choices, tenant binding, one-time redemption and suspension checks passed.'
