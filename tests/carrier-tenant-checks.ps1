. (Join-Path $PSScriptRoot 'tenant-isolation-checks.ps1')
$alphaLogin=StoreJson 'alpha.localhost' POST '/api/merchant/auth/login' '' @{username='merchant';password='Merchant-Isolation-12345'}
$tokens.Alpha=$alphaLogin.token
$companyResponse=Request POST '/api/platform/shipping-companies' $platformToken @{name='Cross-store carrier';username='shared-carrier';password='Carrier-Test-12345';phone='';email='';coverage='Egypt'}
ExpectStatus $companyResponse 200 'Create global carrier'
$company=($companyResponse.Content|ConvertFrom-Json).data
$carrierLogin=Request POST '/api/carrier/auth/login' '' @{username='shared-carrier';password='Carrier-Test-12345'}
ExpectStatus $carrierLogin 200 'Global carrier login'
$carrierToken=($carrierLogin.Content|ConvertFrom-Json).data.token
$freshBody=@{}+$checkoutBody;$freshBody.idempotencyKey=[guid]::NewGuid().ToString();$freshBody.Remove('customerId');$freshBody.guestName='PRIVATE ALPHA CUSTOMER'
$placedCarrier=StoreJson 'alpha.localhost' POST '/api/checkout' '' $freshBody
$carrierOrder=(StoreJson 'alpha.localhost' GET '/api/merchant/orders?pageSize=100' $tokens.Alpha).items|Where-Object orderNumber -EQ $placedCarrier.orderNumber
$null=StoreJson 'alpha.localhost' PUT "/api/merchant/orders/$($carrierOrder.id)/status" $tokens.Alpha @{status='Confirmed'}
$dispatch=StoreJson 'alpha.localhost' POST "/api/merchant/orders/$($carrierOrder.id)/dispatch" $tokens.Alpha @{version=0;requestKey=[guid]::NewGuid().ToString();action='Publish';mode='Direct';carrierId=$company.id;fee=15;pickupCity='Alpha area';pickupAddress='PRIVATE ALPHA PICKUP';pickupPhone='PRIVATE ALPHA PHONE';packageCount=1}
$before=StoreJson 'beta.localhost' GET "/api/carrier/stores/$($stores.Alpha.id)/jobs/$($dispatch.id)" $carrierToken
AssertValue ($null -eq $before.details) 'Carrier global session sees invitation without contacts on either host'
$null=StoreJson 'beta.localhost' GET "/api/carrier/stores/$($stores.Beta.id)/jobs/$($dispatch.id)" $carrierToken $null 404
$acceptedCarrier=StoreJson 'beta.localhost' POST "/api/carrier/stores/$($stores.Alpha.id)/jobs/$($dispatch.id)" $carrierToken @{version=$dispatch.version;requestKey=[guid]::NewGuid().ToString();action='Accept'}
$detailsCarrier=StoreJson 'beta.localhost' GET "/api/carrier/stores/$($stores.Alpha.id)/jobs/$($dispatch.id)" $carrierToken
AssertValue ($detailsCarrier.details.pickupAddress -eq 'PRIVATE ALPHA PICKUP') 'Assigned global carrier reads only the explicitly selected source store'
$betaDispatch=StoreJson 'beta.localhost' GET "/api/merchant/orders/$($carrierOrder.id)/dispatch" $tokens.Beta $null 404
$allCarrier=StoreJson 'beta.localhost' GET '/api/carrier/jobs' $carrierToken
AssertValue (@($allCarrier.items|Where-Object id -EQ $dispatch.id).Count -eq 1) 'Cross-store discovery keeps one source-scoped job'
Write-Output 'Global carrier identity and source-store dispatch isolation passed.'
