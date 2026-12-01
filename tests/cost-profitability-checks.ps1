# Uses only the isolated fixtures provisioned by security-smoke.ps1.
. (Join-Path $PSScriptRoot 'inventory-movement-checks.ps1')
$costHost='alpha.localhost';$costOwner=$ledgerOwner
$body=@{name='Private cost test product';categoryId=$ledgerCategory.id;basePrice=100;stockQuantity=10;isActive=$true;hasVariants=$false}
$product=StoreJson $costHost POST '/api/merchant/products' $costOwner $body
$costPath="/api/merchant/product-costs/$($product.id)"
$null=StoreJson $costHost PUT $costPath $costOwner @{unitCost=30;currencyCode='EGP';version=0}
$costs=StoreJson $costHost GET "/api/merchant/product-costs?productId=$($product.id)" $costOwner
AssertValue ($costs.items[0].unitCost -eq 30 -and $costs.items[0].version -eq 1) 'Private unit cost saved separately from public product'
$null=StoreJson $costHost PUT $costPath $costOwner @{unitCost=40;currencyCode='EGP';version=0} 409
$null=StoreJson $costHost PUT $costPath $costOwner @{unitCost=-1;currencyCode='EGP';version=1} 400
$null=StoreJson $costHost PUT $costPath $costOwner @{unitCost=1.001;currencyCode='EGP';version=1} 400
$null=StoreJson $costHost PUT $costPath $costOwner @{unitCost=30;currencyCode='USD';version=1} 409
$null=StoreJson $costHost GET '/api/merchant/profitability?fromDate=2026-11-17&toDate=2026-11-01' $costOwner $null 400
$null=StoreJson $costHost GET '/api/merchant/profitability?toDate=9999-12-31' $costOwner $null 400
# Catalog employees cannot read or write cost or profitability, even by calling APIs directly.
$null=StoreJson $costHost GET '/api/merchant/product-costs' $ledgerStaff $null 403
$null=StoreJson $costHost PUT $costPath $ledgerStaff @{unitCost=1;currencyCode='EGP';version=1} 403
$null=StoreJson $costHost GET '/api/merchant/profitability' $ledgerStaff $null 403
$null=StoreJson $costHost GET '/api/merchant/product-costs' $ledgerCustomer $null 403
$public=StoreJson $costHost GET "/api/catalog/$($product.id)" ''
$catalog=StoreJson $costHost GET "/api/merchant/products/$($product.id)" $ledgerStaff
AssertValue (($public|ConvertTo-Json -Depth 15) -notmatch 'unitCost|costCurrency|costVersion' -and ($catalog|ConvertTo-Json -Depth 15) -notmatch 'unitCost|costCurrency|costVersion') 'Public and catalog-only contracts never leak cost'
# A public/catalog editor cannot overwrite private cost via extra JSON fields.
$body.unitCost=999;$body.costCurrencyCode='USD';$body.costVersion=123
$null=StoreJson $costHost PUT "/api/merchant/products/$($product.id)" $costOwner $body
$costs=StoreJson $costHost GET "/api/merchant/product-costs?productId=$($product.id)" $costOwner
AssertValue ($costs.items[0].unitCost -eq 30 -and $costs.items[0].version -eq 1) 'Generic product updates preserve private cost'
$checkout.idempotencyKey=[guid]::NewGuid().ToString();$checkout.lines=@(@{productId=$product.id;quantity=2})
$sale=StoreJson $costHost POST '/api/checkout' $ledgerCustomer $checkout
$order=(StoreJson $costHost GET "/api/merchant/orders?search=$($sale.orderNumber)" $costOwner).items[0]
$null=StoreJson $costHost PUT "/api/merchant/orders/$($order.id)/status" $costOwner @{status='Confirmed'}
$null=StoreJson $costHost PUT $costPath $costOwner @{unitCost=80;currencyCode='EGP';version=1}
foreach($state in @('Confirmed','Delivered','Delivered')){$null=StoreJson $costHost PUT "/api/merchant/orders/$($order.id)/status" $costOwner @{status=$state}}
$profit=StoreJson $costHost GET "/api/merchant/profitability?search=$($sale.orderNumber)&currency=EGP" $costOwner
AssertValue ($profit.totalCount -eq 1 -and $profit.summary.grossProfit -eq 140 -and $profit.items[0].items[0].unitCost -eq 30 -and $profit.items[0].items[0].costOfGoods -eq 60) 'Confirmed cost is frozen; delivered replay and later cost changes do not revalue order'
$details=StoreJson $costHost GET "/api/merchant/orders/$($order.id)" $costOwner
AssertValue (($details|ConvertTo-Json -Depth 15) -notmatch 'unitCost|costCurrency|costCaptured') 'Existing order detail contract does not expose financial snapshots'
# Dedicated finance staff see the report without receiving cost editing or customer endpoints.
$null=StoreJson $costHost POST '/api/merchant/staff/roles' $costOwner @{name='Profit analysts';permissions=@('profitability.view')}
$team=StoreJson $costHost GET '/api/merchant/staff' $costOwner;$costRole=@($team.roles|Where-Object name -eq 'Profit analysts')[0]
$null=StoreJson $costHost POST '/api/merchant/staff/members' $costOwner @{username='profit-reader';email='profit@example.invalid';password='Profit-Employee-Password-123';roleId=$costRole.id}
$profitToken=(StoreJson $costHost POST '/api/merchant/auth/login' '' @{username='profit-reader';password='Profit-Employee-Password-123'}).token
$null=StoreJson $costHost GET '/api/merchant/profitability' $profitToken
$null=StoreJson $costHost GET '/api/merchant/product-costs' $profitToken $null 403
$null=StoreJson $costHost GET '/api/merchant/orders' $profitToken $null 403
$null=StoreJson $costHost POST '/api/merchant/staff/roles' $costOwner @{name='Cost readers';permissions=@('costs.view')}
$team=StoreJson $costHost GET '/api/merchant/staff' $costOwner;$readerRole=@($team.roles|Where-Object name -eq 'Cost readers')[0]
$null=StoreJson $costHost POST '/api/merchant/staff/members' $costOwner @{username='cost-reader';email='cost-reader@example.invalid';password='Cost-Reader-Password-123';roleId=$readerRole.id}
$readerToken=(StoreJson $costHost POST '/api/merchant/auth/login' '' @{username='cost-reader';password='Cost-Reader-Password-123'}).token
$null=StoreJson $costHost GET '/api/merchant/product-costs' $readerToken
$null=StoreJson $costHost PUT $costPath $readerToken @{unitCost=1;currencyCode='EGP';version=2} 403
$null=StoreJson $costHost GET '/api/merchant/profitability' $readerToken $null 403
# Received return blocks margin; completed refund adjusts it and only actual restock removes cost.
$eligible=StoreJson $costHost GET "/api/returns/$($sale.orderNumber)" $ledgerCustomer
$ret=StoreJson $costHost POST "/api/returns/$($sale.orderNumber)" $ledgerCustomer @{requestKey=[guid]::NewGuid().ToString();orderItemId=$eligible.items[0].id;quantity=1;reason='Wrong size'}
$ret=StoreJson $costHost POST "/api/merchant/returns/$($ret.id)/actions" $costOwner @{version=$ret.version;action='Approve';notes='Approved'}
$ret=StoreJson $costHost POST "/api/merchant/returns/$($ret.id)/actions" $costOwner @{version=$ret.version;action='Receive';restock=$true;notes='Inspected'}
$profit=StoreJson $costHost GET "/api/merchant/profitability?search=$($sale.orderNumber)" $costOwner
AssertValue ($null -eq $profit.summary.grossProfit -and 'return-settlement-pending' -in $profit.items[0].reasons -and $profit.items[0].costOfGoods -eq 30) 'Unsettled return is incomplete; restock is counted once'
$ret=StoreJson $costHost POST "/api/merchant/returns/$($ret.id)/actions" $costOwner @{version=$ret.version;action='RecordRefund';refundAmount=100;refundReference='TEST-REFUND';notes='Refund recorded'}
$profit=StoreJson $costHost GET "/api/merchant/profitability?search=$($sale.orderNumber)" $costOwner
AssertValue ($profit.summary.grossProfit -eq 70 -and $profit.summary.netSales -eq 100 -and $profit.summary.costOfGoods -eq 30) 'Completed refund and restock produce correct remaining merchandise profit'
$foreign=StoreJson 'beta.localhost' GET '/api/merchant/product-costs?search=Private%20cost%20test%20product' $tokens.Beta
AssertValue ($foreign.totalCount -eq 0) 'Private costs remain tenant-isolated'
$foreign=StoreJson 'beta.localhost' GET "/api/merchant/profitability?search=$($sale.orderNumber)" $tokens.Beta
AssertValue ($foreign.totalCount -eq 0) 'Profitability remains tenant-isolated'
$null=StoreJson 'beta.localhost' GET '/api/merchant/profitability' $profitToken $null 401
$backup=Request POST ("/api/platform/operations/backups/"+$stores.Alpha.id) $platformToken
ExpectStatus $backup 200 'Cost and historical snapshots backed up';$id=($backup.Content|ConvertFrom-Json).data.id
ExpectStatus (Request POST ("/api/platform/operations/backups/"+$id+'/verify') $platformToken) 200 'Cost and historical snapshots restore and verify'
Write-Host 'Costs/profitability: cost privacy, revisions, currency validation, frozen cost, delivery, refund/restock, staff permissions, isolation and verified backup passed.'


