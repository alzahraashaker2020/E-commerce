# Real HTTP checks on the isolated fixture created by security-smoke.ps1.
. (Join-Path $PSScriptRoot 'merchant-staff-checks.ps1')
$ledgerHost='alpha.localhost';$ledgerOwner=$owner
# Earlier quota tests deliberately leave Alpha on a one-product plan. Assign a
# larger isolated test plan through the real API before creating ledger fixtures.
$ledgerPlanResponse=Request POST '/api/platform/plans' $platformToken @{name='Inventory ledger test plan';priceMinor=10000;currency='EGP';periodMonths=1;maxProducts=50;isActive=$true;features=@('StorefrontDesign','Discounts','Newsletter')}
ExpectStatus $ledgerPlanResponse 200 'Create test-only ledger plan'
$ledgerPlan=($ledgerPlanResponse.Content|ConvertFrom-Json).data
$ledgerSubscription=StoreJson $ledgerHost GET '/api/merchant/subscription' $ledgerOwner
ExpectStatus (Request POST ("/api/platform/stores/"+$stores.Alpha.id+'/subscription') $platformToken @{action='Assign';planId=$ledgerPlan.id;version=$ledgerSubscription.subscription.version}) 200 'Assign sufficient quota for isolated ledger fixtures'
$ledgerCategory=StoreJson $ledgerHost POST '/api/merchant/categories' $ledgerOwner @{name='Ledger category'}
$ledgerBody=@{name='Ledger simple';categoryId=$ledgerCategory.id;basePrice=10;stockQuantity=10;isActive=$true;hasVariants=$false;stockChangeReason='New delivery'}
$ledgerProduct=StoreJson $ledgerHost POST '/api/merchant/products' $ledgerOwner $ledgerBody
$log=StoreJson $ledgerHost GET "/api/merchant/inventory/movements?productId=$($ledgerProduct.id)" $ledgerOwner
AssertValue ($log.totalCount -eq 1 -and $log.items[0].kind -eq 'Opening' -and $log.items[0].quantityBefore -eq 0 -and $log.items[0].quantityAfter -eq 10 -and $log.items[0].actorName -eq 'merchant') 'Opening stock records real generated ID and server actor'
$ledgerBody.stockQuantity=13;$ledgerBody.stockChangeReason='Count correction'
$null=StoreJson $ledgerHost PUT "/api/merchant/products/$($ledgerProduct.id)" $ledgerOwner $ledgerBody
$null=StoreJson $ledgerHost PUT "/api/merchant/products/$($ledgerProduct.id)" $ledgerOwner $ledgerBody
$ledgerBody.basePrice=25;$null=StoreJson $ledgerHost PUT "/api/merchant/products/$($ledgerProduct.id)" $ledgerOwner $ledgerBody
$log=StoreJson $ledgerHost GET "/api/merchant/inventory/movements?productId=$($ledgerProduct.id)" $ledgerOwner
AssertValue ($log.totalCount -eq 2) 'Same stock or price-only updates add no false movements'
$adjust=@($log.items|Where-Object kind -eq 'CatalogAdjustment')[0]
AssertValue ($adjust.quantityBefore -eq 10 -and $adjust.change -eq 3 -and $adjust.quantityAfter -eq 13 -and $adjust.reason -eq 'Count correction') 'Catalog adjustment retains reason and exact balances'
$null=StoreJson $ledgerHost POST '/api/merchant/staff/roles' $ledgerOwner @{name='Inventory readers';permissions=@('catalog.view')}
$ledgerTeam=StoreJson $ledgerHost GET '/api/merchant/staff' $ledgerOwner;$ledgerRole=@($ledgerTeam.roles|Where-Object name -eq 'Inventory readers')[0]
$null=StoreJson $ledgerHost POST '/api/merchant/staff/members' $ledgerOwner @{username='ledger-employee';email='ledger-employee@example.invalid';password='Ledger-Employee-Password-123';roleId=$ledgerRole.id}
$ledgerLogin=StoreJson $ledgerHost POST '/api/merchant/auth/login' '' @{username='ledger-employee';password='Ledger-Employee-Password-123'};$ledgerStaff=$ledgerLogin.token
$null=StoreJson $ledgerHost GET '/api/merchant/inventory/movements' $ledgerStaff
$null=StoreJson $ledgerHost PUT "/api/merchant/products/$($ledgerProduct.id)" $ledgerStaff $ledgerBody 403
$null=StoreJson $ledgerHost PUT "/api/merchant/staff/roles/$($ledgerRole.id)" $ledgerOwner @{name='Inventory readers';permissions=@('catalog.manage');version=$ledgerRole.version}
$ledgerLogin=StoreJson $ledgerHost POST '/api/merchant/auth/login' '' @{username='ledger-employee';password='Ledger-Employee-Password-123'};$ledgerStaff=$ledgerLogin.token
$ledgerBody.stockQuantity=16;$ledgerBody.stockChangeReason='Employee count'
$null=StoreJson $ledgerHost PUT "/api/merchant/products/$($ledgerProduct.id)" $ledgerStaff $ledgerBody
$log=StoreJson $ledgerHost GET "/api/merchant/inventory/movements?productId=$($ledgerProduct.id)&search=Employee%20count" $ledgerOwner
AssertValue ($log.totalCount -eq 1 -and $log.items[0].actorName -eq 'ledger-employee' -and $log.items[0].change -eq 3) 'Employee attribution comes from signed session'
$null=StoreJson $ledgerHost DELETE "/api/merchant/products/$($ledgerProduct.id)" $ledgerOwner
$log=StoreJson $ledgerHost GET "/api/merchant/inventory/movements?productId=$($ledgerProduct.id)" $ledgerOwner
AssertValue ($log.totalCount -eq 4 -and @($log.items|Where-Object kind -eq 'CatalogRemoval')[0].change -eq -16) 'History remains readable after product deletion'
$null=StoreJson $ledgerHost DELETE '/api/merchant/inventory/movements' $ledgerOwner $null 405
$null=StoreJson $ledgerHost GET '/api/merchant/inventory/movements?kind=Fake' $ledgerOwner $null 400
$size=StoreJson $ledgerHost POST '/api/merchant/sizes' $ledgerOwner @{name='Ledger size';isActive=$true}
$color=StoreJson $ledgerHost POST '/api/merchant/colors' $ledgerOwner @{name='Ledger red';hexCode='#cc3344';isActive=$true}
$variantBody=@{name='Unique ledger variant';categoryId=$ledgerCategory.id;basePrice=10;hasVariants=$true;stockQuantity=0;isActive=$true;variants=@(@{sizeId=$size.id;colorId=$color.id;sku='LEDGER-SKU';price=10;stockQuantity=3;isActive=$true})}
$variantProduct=StoreJson $ledgerHost POST '/api/merchant/products' $ledgerOwner $variantBody;$ledgerVariant=$variantProduct.variants[0]
$ledgerCustomer=(StoreJson $ledgerHost POST '/api/account/login' '' @{email='same-customer@example.invalid';password='Customer-Test-12345'}).token
$ledgerArea=@((StoreJson $ledgerHost GET '/api/merchant/delivery/areas' $ledgerOwner)|Where-Object isActive)[0]
$checkout=@{idempotencyKey=[guid]::NewGuid().ToString();areaId=$ledgerArea.id;guestName='Ledger Buyer';guestEmail='buyer@example.invalid';addressLine1='Test street';city='Cairo';stateRegion='Cairo';postalCode='11511';country='Egypt';contactPhone='01000000000';paymentMethod='Cash';lines=@(@{productId=$variantProduct.id;variantId=$ledgerVariant.id;quantity=2})}
$placedLedger=StoreJson $ledgerHost POST '/api/checkout' $ledgerCustomer $checkout
$orderLedger=(StoreJson $ledgerHost GET "/api/merchant/orders?search=$($placedLedger.orderNumber)" $ledgerOwner).items[0]
foreach($state in @('Confirmed','Confirmed','Cancelled','Cancelled')){$null=StoreJson $ledgerHost PUT "/api/merchant/orders/$($orderLedger.id)/status" $ledgerOwner @{status=$state}}
$log=StoreJson $ledgerHost GET "/api/merchant/inventory/movements?productId=$($variantProduct.id)" $ledgerOwner
AssertValue ($log.totalCount -eq 3) 'Variant opening/confirmation/cancellation recorded exactly once despite replay'
$confirmed=@($log.items|Where-Object kind -eq 'OrderDeducted')[0];$cancelled=@($log.items|Where-Object kind -eq 'OrderCancelled')[0]
AssertValue ($confirmed.quantityBefore -eq 3 -and $confirmed.change -eq -2 -and $confirmed.quantityAfter -eq 1 -and $confirmed.orderNumber -eq $placedLedger.orderNumber -and $confirmed.variantLabel -match 'Ledger red' -and $cancelled.quantityAfter -eq 3) 'Variant ledger holds actual size/color, stock and order reference'
$checkout.idempotencyKey=[guid]::NewGuid().ToString();$checkout.lines[0].quantity=1
$returnOrder=StoreJson $ledgerHost POST '/api/checkout' $ledgerCustomer $checkout
$returnOrderRow=(StoreJson $ledgerHost GET "/api/merchant/orders?search=$($returnOrder.orderNumber)" $ledgerOwner).items[0]
$null=StoreJson $ledgerHost PUT "/api/merchant/orders/$($returnOrderRow.id)/status" $ledgerOwner @{status='Delivered'}
$staleVariantBody=@{}+$variantBody
$staleVariantBody.variants=@(@{id=$ledgerVariant.id;sizeId=$size.id;colorId=$color.id;sku='LEDGER-SKU';price=10;stockQuantity=3;expectedStockQuantity=3;isActive=$true})
$null=StoreJson $ledgerHost PUT "/api/merchant/products/$($variantProduct.id)" $ledgerOwner $staleVariantBody 409
$eligibleLedger=StoreJson $ledgerHost GET "/api/returns/$($returnOrder.orderNumber)" $ledgerCustomer
$returnLedger=StoreJson $ledgerHost POST "/api/returns/$($returnOrder.orderNumber)" $ledgerCustomer @{requestKey=[guid]::NewGuid().ToString();orderItemId=$eligibleLedger.items[0].id;quantity=1;reason='Wrong size'}
$approvedLedger=StoreJson $ledgerHost POST "/api/merchant/returns/$($returnLedger.id)/actions" $ledgerOwner @{version=$returnLedger.version;action='Approve';notes='Approved'}
$receiveBody=@{version=$approvedLedger.version;action='Receive';notes='Inspected';restock=$true}
$null=StoreJson $ledgerHost POST "/api/merchant/returns/$($returnLedger.id)/actions" $ledgerOwner $receiveBody
$null=StoreJson $ledgerHost POST "/api/merchant/returns/$($returnLedger.id)/actions" $ledgerOwner $receiveBody 409
$log=StoreJson $ledgerHost GET "/api/merchant/inventory/movements?productId=$($variantProduct.id)&kind=ReturnRestocked" $ledgerOwner
AssertValue ($log.totalCount -eq 1 -and $log.items[0].reference -eq $returnLedger.id -and $log.items[0].quantityBefore -eq 2 -and $log.items[0].quantityAfter -eq 3) 'Inspected return recorded once with return ID'
$foreignLedger=StoreJson 'beta.localhost' GET '/api/merchant/inventory/movements?search=Unique%20ledger%20variant' $tokens.Beta
AssertValue ($foreignLedger.totalCount -eq 0) 'Inventory history stays in its tenant schema'
$null=StoreJson 'beta.localhost' GET '/api/merchant/inventory/movements' $ledgerStaff $null 401
$ledgerBackup=Request POST ("/api/platform/operations/backups/"+$stores.Alpha.id) $platformToken
ExpectStatus $ledgerBackup 200 'Stock ledger backup succeeds';$ledgerBackupId=($ledgerBackup.Content|ConvertFrom-Json).data.id
ExpectStatus (Request POST ("/api/platform/operations/backups/"+$ledgerBackupId+'/verify') $platformToken) 200 'Stock ledger restores with its tenant data'
Write-Host 'Inventory movements: catalog, deletion, variants, employee attribution, confirmation, cancellation, returns, replay, isolation and backup passed.'
