. (Join-Path $PSScriptRoot 'order-shipping-checks.ps1')
$platformLogin=Request POST '/api/platform/auth/login' '' @{username=$envValues.Platform__BootstrapUsername;password=$envValues.Platform__BootstrapPassword}
ExpectStatus $platformLogin 200 'Platform login for carrier administration'
$carrierPlatformToken=($platformLogin.Content|ConvertFrom-Json).data.token
function CarrierJson($method,$path,$token='',$body=$null,$expected=200){$r=Request $method $path $token $body;ExpectStatus $r $expected "$method $path";if($expected -eq 200){return ($r.Content|ConvertFrom-Json).data}}
$carrierTokens=@{};$carrierCompanies=@{}
foreach($suffix in @('A','B')){
 $row=CarrierJson POST '/api/platform/shipping-companies' $carrierPlatformToken @{name="Carrier $suffix";username="carrier-$suffix";password='Carrier-Test-12345';phone='01000000000';email='carrier@example.invalid';coverage='Cairo'}
 $carrierCompanies[$suffix]=$row
 $login=CarrierJson POST '/api/carrier/auth/login' '' @{username="carrier-$suffix";password='Carrier-Test-12345'}
 ExpectEqual $login.role 'Carrier' 'Carrier receives distinct role';$carrierTokens[$suffix]=$login.token
}
ExpectStatus (Request GET '/api/platform/shipping-companies' $adminToken) 401 'Merchant cannot administer global carriers'
ExpectStatus (Request GET '/api/merchant/products' $carrierTokens.A) 401 'Carrier cannot access merchant catalog management'
ExpectStatus (Request GET '/api/platform/stores' $carrierTokens.A) 401 'Carrier cannot access platform registry'
ExpectStatus (Request GET '/api/carrier/jobs' $adminToken) 401 'Merchant token cannot access carrier portal'
ExpectStatus (Request GET '/api/carrier/jobs' $customerToken) 401 'Customer token cannot access carrier portal'
ExpectStatus (Request GET '/api/carrier/jobs') 401 'Anonymous cannot browse shipments'
$store=(JsonRequest GET '/api/store').id
$directOrder=NewOrder @(@{productId=$product.id;quantity=1});Status $directOrder 'Confirmed'
$dispatchPath="/api/merchant/orders/$directOrder/dispatch"
$publish=@{version=0;requestKey=[guid]::NewGuid().ToString();action='Publish';mode='Direct';carrierId=$carrierCompanies.A.id;fee=25;pickupCity='Pickup area';pickupAddress='PRIVATE PICKUP';pickupPhone='PRIVATE PHONE';notes='PRIVATE NOTES';packageCount=2}
$published=JsonRequest POST $dispatchPath $publish
$jobPath="/api/carrier/stores/$store/jobs/$($published.id)"
$invite=CarrierJson GET $jobPath $carrierTokens.A
ExpectEqual ($null -eq $invite.details) $true 'Invitation hides customer and pickup contacts before acceptance'
if(($invite|ConvertTo-Json -Depth 15) -match 'PRIVATE'){throw 'Invitation exposed private fields'}
$null=CarrierJson GET $jobPath $carrierTokens.B $null 404
$accept=@{version=$published.version;requestKey=[guid]::NewGuid().ToString();action='Accept'}
$accepted=CarrierJson POST $jobPath $carrierTokens.A $accept
$replayed=CarrierJson POST $jobPath $carrierTokens.A $accept
ExpectEqual $replayed.version $accepted.version 'Accept retry is idempotent'
$details=CarrierJson GET $jobPath $carrierTokens.A
ExpectEqual $details.details.pickupAddress 'PRIVATE PICKUP' 'Assigned company sees pickup information'
$null=CarrierJson POST $jobPath $carrierTokens.A @{version=$accepted.version;requestKey=[guid]::NewGuid().ToString();action='Pickup'} 409
Status $directOrder 'Shipped'
$picked=CarrierJson POST $jobPath $carrierTokens.A @{version=$accepted.version;requestKey=[guid]::NewGuid().ToString();action='Pickup'}
$failed=CarrierJson POST $jobPath $carrierTokens.A @{version=$picked.version;requestKey=[guid]::NewGuid().ToString();action='ReportFailed';notes='Customer unavailable'}
$reported=CarrierJson POST $jobPath $carrierTokens.A @{version=$failed.version;requestKey=[guid]::NewGuid().ToString();action='ReportDelivered';notes='Reported to merchant'}
$orderDetail=JsonRequest GET "/api/merchant/orders/$directOrder"
ExpectEqual $orderDetail.status 'Shipped' 'Carrier report does not confirm fulfillment'
$ledger=JsonRequest GET "/api/merchant/orders/$directOrder/shipping"
ExpectEqual $ledger.collected 0 'Carrier report never invents cash receipt'
Status $directOrder 'Delivered'
$closed=JsonRequest POST $dispatchPath @{version=$reported.version;requestKey=[guid]::NewGuid().ToString();action='Close'}
$closedDetails=CarrierJson GET $jobPath $carrierTokens.A
ExpectEqual ($null -eq $closedDetails.details) $true 'Closed job no longer reveals contacts'
$openOrder=NewOrder @(@{productId=$product.id;quantity=1});Status $openOrder 'Confirmed'
$openPath="/api/merchant/orders/$openOrder/dispatch"
$open=JsonRequest POST $openPath @{version=0;requestKey=[guid]::NewGuid().ToString();action='Publish';mode='Open';pickupCity='Open city';pickupAddress='PRIVATE OPEN PICKUP';pickupPhone='PRIVATE OPEN PHONE';packageCount=1}
$openJob="/api/carrier/stores/$store/jobs/$($open.id)"
$appliedA=CarrierJson POST $openJob $carrierTokens.A @{version=$open.version;requestKey=[guid]::NewGuid().ToString();action='Apply';fee=30}
$appliedB=CarrierJson POST $openJob $carrierTokens.B @{version=$appliedA.version;requestKey=[guid]::NewGuid().ToString();action='Apply';fee=20}
$readA=CarrierJson GET $openJob $carrierTokens.A
ExpectEqual @($readA.bids).Count 1 'Company sees only its own bid'
ExpectEqual ($null -eq $readA.details) $true 'Bidding does not reveal contacts'
$merchant=JsonRequest GET $openPath
ExpectEqual @($merchant.job.bids).Count 2 'Merchant sees all competing bids'
$bid=($merchant.job.bids|Where-Object carrierId -EQ $carrierCompanies.B.id)
$selected=JsonRequest POST $openPath @{version=$appliedB.version;requestKey=[guid]::NewGuid().ToString();action='SelectBid';bidId=$bid.id}
$winner=CarrierJson GET $openJob $carrierTokens.B
$loser=CarrierJson GET $openJob $carrierTokens.A
ExpectEqual ($null -ne $winner.details) $true 'Only selected bidder sees full details'
ExpectEqual ($null -eq $loser.details) $true 'Losing bidder never sees customer information'
$cancel=JsonRequest POST $openPath @{version=$selected.version;requestKey=[guid]::NewGuid().ToString();action='Cancel'}
$revoked=CarrierJson GET $openJob $carrierTokens.B
ExpectEqual ($null -eq $revoked.details) $true 'Cancellation removes access to private details'
$jobs=CarrierJson GET '/api/carrier/jobs' $carrierTokens.B
if(($jobs|ConvertTo-Json -Depth 20) -match 'PRIVATE'){throw 'Carrier list exposed revoked contacts'}
$company=(CarrierJson GET '/api/platform/shipping-companies' $carrierPlatformToken|Where-Object id -EQ $carrierCompanies.A.id)
$null=CarrierJson PUT "/api/platform/shipping-companies/$($company.id)" $carrierPlatformToken @{version=$company.version;name=$company.name;username=$company.username;phone='';email='';coverage='';isActive=$false;password=''}
$null=CarrierJson GET '/api/carrier/jobs' $carrierTokens.A $null 401
$null=CarrierJson POST '/api/carrier/auth/login' '' @{username='carrier-A';password='Carrier-Test-12345'} 401
Write-Output 'Carrier accounts, invitations, open bids, privacy, reporting, idempotency and suspension passed.'
