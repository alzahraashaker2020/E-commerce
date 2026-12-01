. (Join-Path $PSScriptRoot 'merchant-order-details-checks.ps1')
$product=JsonRequest POST '/api/merchant/products' @{name='Shipping ledger test';slug=('shipping-ledger-'+[guid]::NewGuid().ToString('N'));categoryId=$categories[0].id;basePrice=100;stockQuantity=50;isActive=$true;hasVariants=$false}
$shippingId=NewOrder @(@{productId=$product.id;quantity=1})
$path="/api/merchant/orders/$shippingId/shipping"
function ShippingAction($action,$fields=@{},$expected=200) {
    $state=JsonRequest GET $path
    $command=@{version=$state.version;requestKey=[guid]::NewGuid().ToString();action=$action;reference='Test receipt';notes='Test reason'}
    foreach($key in $fields.Keys){$command[$key]=$fields[$key]}
    JsonRequest POST $path $command $expected
}
$before=JsonRequest GET "/api/merchant/orders/$shippingId"
$null=ShippingAction 'Collect' @{amount=1} 400
$s=ShippingAction 'Shipment' @{carrierName='Test Express';trackingNumber='TRACK-001';shippingCost=7}
ExpectEqual $s.shippingCost 7 'Carrier cost is saved'
ExpectEqual $s.trackingNumber 'TRACK-001' 'Shipment tracking is saved'
Status $shippingId 'Shipped'
$null=ShippingAction 'DeliveryFailed' @{notes=''} 400
$s=ShippingAction 'DeliveryFailed' @{notes='Customer unavailable'}
ExpectEqual $s.events[0].notes 'Customer unavailable' 'Failure reason persisted'
$after=JsonRequest GET "/api/merchant/orders/$shippingId"
ExpectEqual $after.total $before.total 'Internal shipping cost does not change checkout total'
ExpectEqual $after.shippingTotal $before.shippingTotal 'Customer shipping charge preserved'
ExpectEqual (Stock $product.id) 49 'Failure does not restock shipped product'
Status $shippingId 'Delivered'
$s=JsonRequest GET $path
$collect=@{version=$s.version;requestKey=[guid]::NewGuid().ToString();action='Collect';amount=60;reference='Customer receipt'}
$s=JsonRequest POST $path $collect
$repeat=JsonRequest POST $path $collect
ExpectEqual $repeat.version $s.version 'Retry does not add receipt'
ExpectEqual $repeat.collected 60 'Customer receipt not duplicated'
$changed=@{}+$collect;$changed.amount=20
$null=JsonRequest POST $path $changed 409
$null=ShippingAction 'Collect' @{amount=41} 400
$null=ShippingAction 'Remit' @{amount=61;fees=0} 400
$null=ShippingAction 'Remit' @{amount=10;fees=11} 400
$null=ShippingAction 'Remit' @{amount=1.001;fees=0} 400
$s=ShippingAction 'Remit' @{amount=50;fees=5;reference='Transfer receipt'}
ExpectEqual $s.netReceived 45 'Net transfer deducts withheld fee'
ExpectEqual $s.carrierOutstanding 10 'Outstanding carrier cash retained'
$collectId=($s.events|Where-Object kind -EQ 'Collect').id
$remitId=($s.events|Where-Object kind -EQ 'Remit').id
$null=ShippingAction 'Reverse' @{reversesEventId=$collectId} 409
$s=ShippingAction 'Direct' @{amount=40}
ExpectEqual $s.customerOutstanding 0 'Partial direct collection completes customer total'
ExpectEqual $s.netReceived 85 'Direct receipt recorded without new carrier balance'
ExpectEqual $s.carrierOutstanding 10 'Direct receipt leaves existing carrier balance unchanged'
$s=ShippingAction 'Reverse' @{reversesEventId=$remitId;notes='Incorrect transfer corrected'}
ExpectEqual $s.fees 0 'Reversal corrects fee totals'
ExpectEqual $s.netReceived 40 'Reversal keeps direct cash'
$null=ShippingAction 'Reverse' @{reversesEventId=$remitId} 409
$s=ShippingAction 'Reverse' @{reversesEventId=$collectId}
ExpectEqual $s.customerOutstanding 60 'Collection reversal reopens appropriate balance'
ExpectEqual $s.carrierOutstanding 0 'Carrier balance reconciled after reversal'
$page=JsonRequest GET '/api/merchant/collections?currency=EGP&carrier=Test%20Express&pageSize=100'
$row=$page.items|Where-Object id -EQ $shippingId
ExpectEqual $row.netReceived 40 'Collection follow-up uses ledger balances'
ExpectEqual $row.currencyCode 'EGP' 'Collection currency preserved'
ExpectStatus (Request GET $path $customerToken) 403 'Customer cannot read carrier ledger'
ExpectStatus (Request POST $path $customerToken $collect) 403 'Customer cannot write carrier ledger'
ExpectStatus (Request GET '/api/merchant/orders/2147483647/shipping' $adminToken) 404 'Missing shipment order'
ExpectEqual (Stock $product.id) 49 'Financial entries never modify stock'
Write-Output 'Shipping, delivery failures, partial COD, remittance, direct receipts, idempotency and corrections passed.'
