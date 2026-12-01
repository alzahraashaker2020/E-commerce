# Reuse the isolated checkout/stock/gallery scenarios, then inspect the resulting orders.
. (Join-Path $PSScriptRoot 'product-order-checks.ps1')
$page = JsonRequest GET '/api/merchant/orders?pageSize=100'
$withHistory = 0
foreach ($row in $page.items) {
    $response = Request GET "/api/merchant/orders/$($row.id)" $adminToken
    ExpectStatus $response 200 'Merchant order details'
    ExpectEqual $response.Headers['Cache-Control'] 'no-store' 'Private details are not cached'
    $detail = ($response.Content | ConvertFrom-Json).data
    ExpectEqual $detail.id $row.id 'Details identify selected order'
    ExpectEqual $detail.total $row.total 'Details retain authoritative total'
    ExpectEqual $detail.statusId $row.statusId 'Details retain configured status'
    if (!$detail.items.Count) { throw 'Missing order lines' }
    foreach ($line in $detail.items) {
        ExpectEqual $line.lineTotal ($line.unitPrice * $line.quantity) 'Snapshot line total'
        if ($null -ne $line.passwordHash -or $null -ne $line.trackingToken) { throw 'Private account/proof leaked' }
    }
    if ($detail.history.Count) { $withHistory++ }
    ExpectStatus (Request GET "/api/merchant/orders/$($row.id)" $customerToken) 403 'Customer cannot read merchant details'
}
if (!$withHistory) { throw 'Successful transitions did not produce history' }
ExpectStatus (Request GET '/api/merchant/orders/2147483647' $adminToken) 404 'Missing order details'
Write-Output 'Merchant details, snapshots, status history and access checks passed.'
