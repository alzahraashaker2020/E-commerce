# Actual Angular + API journey, restricted to the security harness's fresh fixture.
. (Join-Path $PSScriptRoot 'product-order-checks.ps1')
$auditCategory=JsonRequest POST '/api/merchant/categories' @{name='Journey clothing';isActive=$true}
$auditSize=JsonRequest POST '/api/merchant/sizes' @{name='Journey M';isActive=$true}
$auditOtherSize=JsonRequest POST '/api/merchant/sizes' @{name='Journey L';isActive=$true}
$auditColor=JsonRequest POST '/api/merchant/colors' @{name='Journey Rose';hexCode='#b67676';isActive=$true}
$auditOtherColor=JsonRequest POST '/api/merchant/colors' @{name='Journey Black';hexCode='#222222';isActive=$true}
$auditCurrency=(JsonRequest GET '/api/settings').currencyCode
$auditGov=JsonRequest POST '/api/merchant/delivery/governorates' @{name='Journey governorate';isActive=$true}
$auditArea=JsonRequest POST '/api/merchant/delivery/areas' @{name='Journey district';governorateId=$auditGov.id;shippingFee=17;currencyCode=$auditCurrency;isActive=$true}
$auditProduct=JsonRequest POST '/api/merchant/products' @{name='Journey clothing item';categoryId=$auditCategory.id;basePrice=125;imageUrl=$image;isActive=$true;showStockQuantity=$true;hasVariants=$true;variants=@(@{sizeId=$auditSize.id;colorId=$auditColor.id;price=125;stockQuantity=10;isActive=$true;imageUrl=$image},@{sizeId=$auditOtherSize.id;colorId=$auditOtherColor.id;price=140;stockQuantity=7;isActive=$true;imageUrl=$image})}
$auditDocument=JsonRequest GET '/api/merchant/storefront'
$auditDocument.theme='atelier';$auditDocument.brandName='Journey fixture';$auditDocument.businessMode='Commerce'
$null=JsonRequest PUT '/api/merchant/storefront' $auditDocument
$browserConfig=@{base=$base;productId=$auditProduct.id;variantId=$auditProduct.variants[0].id;otherVariantId=$auditProduct.variants[1].id;governorateId=$auditGov.id;areaId=$auditArea.id;adminToken=$adminToken;output=$runDir}
$configPath=Join-Path $runDir 'browser-fixture.json'
$browserConfig|ConvertTo-Json -Depth 10|Set-Content -LiteralPath $configPath
& 'C:\Program Files\nodejs\node.exe' (Join-Path $repoRoot 'tests/sale-browser-checks.cjs') $configPath
if($LASTEXITCODE -ne 0){throw 'Real browser sale journey failed; see browser evidence in the isolated fixture directory.'}
Write-Host 'Real browser sale journey passed in Arabic and English.'
