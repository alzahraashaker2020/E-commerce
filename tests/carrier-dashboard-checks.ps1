. (Join-Path $PSScriptRoot 'carrier-portal-checks.ps1')
$autoOrder=NewOrder @(@{productId=$product.id;quantity=1});Status $autoOrder 'Confirmed'
$autoPath="/api/carrier/stores/$store/jobs/order-$autoOrder"
$before=(JsonRequest GET "/api/merchant/orders/$autoOrder/dispatch").job
ExpectEqual ($null -eq $before) $true 'No dispatch exists before discovery'
$areaQuery=[uri]::EscapeDataString((JsonRequest GET "/api/merchant/orders/$autoOrder").city)
$board=CarrierJson GET "/api/carrier/jobs?view=opportunities&area=$areaQuery" $carrierTokens.B
$card=$board.items|Where-Object id -EQ "order-$autoOrder"
ExpectEqual @($card).Count 1 'Unpublished confirmed order is visible automatically'
ExpectEqual $card.isAutomatic $true 'Automatic opportunity marked explicitly'
ExpectEqual ($null -eq $card.details) $true 'Automatic opportunity has no customer information'
ExpectEqual ($null -eq $card.packageCount) $true 'Unknown package count is not invented'
ExpectEqual $board.dashboard.available $board.totalCount 'Overview and filtered opportunities agree'
if(($card|ConvertTo-Json -Depth 15) -match 'Stock Test|stock@example.invalid|Test address|01000000000|ORD-'){throw 'Automatic summary exposed customer/order contact details'}
ExpectEqual ($null -eq (JsonRequest GET "/api/merchant/orders/$autoOrder/dispatch").job) $true 'Browsing never creates a dispatch'
$interest=@{version=0;requestKey=[guid]::NewGuid().ToString();action='Apply';fee=22}
$applied=CarrierJson POST $autoPath $carrierTokens.B $interest
$replay=CarrierJson POST $autoPath $carrierTokens.B $interest
ExpectEqual $applied.version $replay.version 'First interest retry is idempotent through the automatic URL'
$applications=CarrierJson GET "/api/carrier/jobs?view=applications&area=$areaQuery" $carrierTokens.B
ExpectEqual @($applications.items|Where-Object id -EQ $applied.id).Count 1 'Application moves into company pending view'
$merchant=(JsonRequest GET "/api/merchant/orders/$autoOrder/dispatch").job
ExpectEqual $merchant.needsPickupDetails $true 'Merchant must complete pickup information'
$bid=$merchant.bids[0]
$null=JsonRequest POST "/api/merchant/orders/$autoOrder/dispatch" @{version=$merchant.version;requestKey=[guid]::NewGuid().ToString();action='SelectBid';bidId=$bid.id} 409
$prepared=JsonRequest POST "/api/merchant/orders/$autoOrder/dispatch" @{version=$merchant.version;requestKey=[guid]::NewGuid().ToString();action='Prepare';pickupCity='Warehouse city';pickupAddress='PRIVATE WAREHOUSE';pickupPhone='PRIVATE WAREHOUSE PHONE';packageCount=3}
$assigned=JsonRequest POST "/api/merchant/orders/$autoOrder/dispatch" @{version=$prepared.version;requestKey=[guid]::NewGuid().ToString();action='SelectBid';bidId=$bid.id}
$active=CarrierJson GET '/api/carrier/jobs?view=active' $carrierTokens.B
$assignedCard=$active.items|Where-Object id -EQ $applied.id
ExpectEqual $assignedCard.details.pickupAddress 'PRIVATE WAREHOUSE' 'Contacts appear only after merchant approval'
$cancel=JsonRequest POST "/api/merchant/orders/$autoOrder/dispatch" @{version=$assigned.version;requestKey=[guid]::NewGuid().ToString();action='Cancel'}
$afterCancel=CarrierJson GET '/api/carrier/jobs?view=opportunities' $carrierTokens.B
ExpectEqual @($afterCancel.items|Where-Object { $_.id -eq $assigned.id -or $_.id -eq "order-$autoOrder" }).Count 0 'Cancelled dispatch is not republished automatically'
$manualOrder=NewOrder @(@{productId=$product.id;quantity=1});Status $manualOrder 'Confirmed'
$null=JsonRequest POST "/api/merchant/orders/$manualOrder/shipping" @{version=0;requestKey=[guid]::NewGuid().ToString();action='Shipment';carrierName='Manual assigned company';trackingNumber='MANUAL';shippingCost=0}
$pendingOrder=NewOrder @(@{productId=$product.id;quantity=1})
$remaining=CarrierJson GET '/api/carrier/jobs?view=opportunities' $carrierTokens.B
ExpectEqual @($remaining.items|Where-Object { $_.id -eq "order-$manualOrder" -or $_.id -eq "order-$pendingOrder" }).Count 0 'Manual assignments and unconfirmed orders remain private'
$emptyBoard=CarrierJson GET '/api/carrier/jobs?view=opportunities&area=NoSuchArea' $carrierTokens.B
ExpectEqual $emptyBoard.totalCount 0 'Area filter affects list'
ExpectEqual $emptyBoard.dashboard.available 0 'Area filter affects overview counts'
Write-Output 'Automatic opportunities, dashboard counts/filters, privacy, preparation and merchant approval passed.'
