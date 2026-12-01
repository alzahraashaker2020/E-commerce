# Isolated store fixtures and existing catalog/cost/tenant regression checks.
. (Join-Path $PSScriptRoot 'cost-profitability-checks.ps1')
$importHost='alpha.localhost';$importOwner=$costOwner
$info=StoreJson $importHost GET '/api/merchant/catalog-import' $importOwner
$null=StoreJson $importHost GET '/api/merchant/catalog-import' $profitToken $null 403
$null=StoreJson $importHost GET '/api/merchant/catalog-import' $readerToken $null 403
$null=StoreJson $importHost GET '/api/merchant/catalog-import' $ledgerCustomer $null 403
$csv=($info.headers -join ',')+"`nimport-simple,Http simple,$($ledgerCategory.id),99,3,,,,,,,`nimport-variant,Http variant,$($ledgerCategory.id),100,2,$($size.id),$($color.id),HTTP-IMPORT,110,,,"
$previewBody=@{csv=$csv;currencyCode=$info.currencyCode}
$before=@(StoreJson $importHost GET '/api/merchant/products' $importOwner).Count
$preview=StoreJson $importHost POST '/api/merchant/catalog-import/preview' $importOwner $previewBody
AssertValue ($preview.canImport -and $preview.products.Count -eq 2 -and $preview.rowCount -eq 2) 'Server previews grouped import without writes'
AssertValue (@(StoreJson $importHost GET '/api/merchant/products' $importOwner).Count -eq $before) 'Preview creates no products'
$commit=@{csv=$csv;currencyCode=$info.currencyCode;previewHash=$preview.hash;requestKey=[guid]::NewGuid().ToString()}
$null=StoreJson $importHost POST '/api/merchant/catalog-import/commit' $readerToken $commit 403
$saved=StoreJson $importHost POST '/api/merchant/catalog-import/commit' $importOwner $commit
AssertValue ($saved.createdCount -eq 2) 'Commit creates the full file'
$replay=StoreJson $importHost POST '/api/merchant/catalog-import/commit' $importOwner $commit
AssertValue (($replay.productIds -join ',') -eq ($saved.productIds -join ',') -and @(StoreJson $importHost GET '/api/merchant/products' $importOwner).Count -eq $before+2) 'Durable replay returns original IDs without duplicate stock/products'
foreach($id in $saved.productIds){
    $p=StoreJson $importHost GET "/api/merchant/products/$id" $importOwner
    AssertValue (!$p.isActive) 'Imported products are not published'
    $moves=StoreJson $importHost GET "/api/merchant/inventory/movements?productId=$id" $importOwner
    AssertValue ($moves.totalCount -eq 1 -and $moves.items[0].kind -eq 'Opening' -and $moves.items[0].actorName -eq 'merchant') 'Imported opening stock is attributed once'
    $cost=StoreJson $importHost GET "/api/merchant/product-costs?productId=$id" $importOwner
    AssertValue ($null -eq $cost.items[0].unitCost) 'Import does not fabricate cost'
}
$duplicate=StoreJson $importHost POST '/api/merchant/catalog-import/preview' $importOwner $previewBody
AssertValue (!$duplicate.canImport -and @($duplicate.errors|Where-Object message -Match 'already exists').Count -gt 0) 'Existing slugs/SKUs are errors, never silently overwritten'
$changedCsv=$csv.Replace('import-simple,','import-other,').Replace('import-variant,','import-other-variant,').Replace('HTTP-IMPORT','HTTP-OTHER')
$changed=StoreJson $importHost POST '/api/merchant/catalog-import/preview' $importOwner @{csv=$changedCsv;currencyCode=$info.currencyCode}
$null=StoreJson $importHost POST '/api/merchant/catalog-import/commit' $importOwner @{csv=$changedCsv;currencyCode=$info.currencyCode;previewHash=$changed.hash;requestKey=$commit.requestKey} 409
$bad=StoreJson $importHost POST '/api/merchant/catalog-import/preview' $importOwner @{csv=$changedCsv.Replace(',99,3',',-1,3');currencyCode=$info.currencyCode}
AssertValue (!$bad.canImport -and $bad.errors.Count -gt 0) 'Malformed prices block entire import'
$badCurrency=StoreJson $importHost POST '/api/merchant/catalog-import/preview' $importOwner @{csv=$changedCsv;currencyCode='USD'}
AssertValue (!$badCurrency.canImport) 'Wrong currency is not silently converted'
$null=StoreJson 'beta.localhost' POST '/api/merchant/catalog-import/commit' $importOwner $commit 401
$betaProducts=StoreJson 'beta.localhost' GET '/api/merchant/products' $tokens.Beta
AssertValue (@($betaProducts|Where-Object slug -eq 'import-simple').Count -eq 0) 'Imports and receipts stay in their tenant'
$backup=Request POST ("/api/platform/operations/backups/"+$stores.Alpha.id) $platformToken;ExpectStatus $backup 200 'Imported catalog and receipts back up'
$backupId=($backup.Content|ConvertFrom-Json).data.id
ExpectStatus (Request POST ("/api/platform/operations/backups/"+$backupId+'/verify') $platformToken) 200 'Imported catalog and receipts restore and verify'
Write-Host 'Catalog import: preview/no-write, atomic creation, inactive stock ledger/cost, durable replay, invalid rows/currency, permissions/isolation and backup passed.'
