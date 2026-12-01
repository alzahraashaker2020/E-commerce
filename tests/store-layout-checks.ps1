. (Join-Path $PSScriptRoot 'merchant-entry-checks.ps1')
$tokens.Alpha=(StoreJson 'alpha.localhost' POST '/api/merchant/auth/login' '' @{username='merchant';password='Merchant-Isolation-12345'}).token
$doc=StoreJson 'alpha.localhost' GET '/api/merchant/storefront' $tokens.Alpha
$old=($doc|ConvertTo-Json -Depth 25)|ConvertFrom-Json
$doc.homeLayout=@(@{key='benefits';visible=$false},@{key='categories';visible=$true},@{key='banner0';visible=$true})
$saved=StoreJson 'alpha.localhost' PUT '/api/merchant/storefront' $tokens.Alpha $doc
$public=StoreJson 'alpha.localhost' GET '/api/storefront' ''
AssertValue (($public.homeLayout.key -join ',') -eq 'benefits,categories,banner0' -and !$public.homeLayout[0].visible) 'Public storefront retains exact merchant section order and visibility'
$other=StoreJson 'beta.localhost' GET '/api/storefront' ''
AssertValue (@($other.homeLayout).Count -eq 0) 'Layout changes never cross merchant boundaries'
$null=StoreJson 'alpha.localhost' PUT '/api/merchant/storefront' $tokens.Alpha $old 409
$bad=($saved|ConvertTo-Json -Depth 25)|ConvertFrom-Json
$bad.homeLayout=@(@{key='categories';visible=$true},@{key='categories';visible=$false})
$null=StoreJson 'alpha.localhost' PUT '/api/merchant/storefront' $tokens.Alpha $bad 400
$bad.homeLayout=@(@{key='unknown';visible=$true})
$null=StoreJson 'alpha.localhost' PUT '/api/merchant/storefront' $tokens.Alpha $bad 400
Write-Host 'Store layout persistence, public order/visibility, tenant isolation, concurrency and invalid-key checks passed.'
$starter=StoreJson 'alpha.localhost' GET '/api/merchant/storefront' $tokens.Alpha
$starter.theme='atelier';$starter.categories=@(@{label='Example collection';imageUrl='';categoryId=$null;usePlaceholder=$true});$starter.banners=@(@{title='Example campaign';subtitle='Editable example';eyebrow='Example';buttonLabel='Explore';categoryId=$null;imageUrl='';usePlaceholder=$true;backgroundColor='#eee8df';textColor='#242321'})
$starterSaved=StoreJson 'alpha.localhost' PUT '/api/merchant/storefront' $tokens.Alpha $starter
$publicStarter=StoreJson 'alpha.localhost' GET '/api/storefront' ''
AssertValue ($publicStarter.categories[0].usePlaceholder -and $publicStarter.banners[0].usePlaceholder) 'Explicit temporary illustrations persist through merchant and public contracts'
$starterSaved.categories[0].imageUrl='/uploads/stores/other/photo.webp'
$null=StoreJson 'alpha.localhost' PUT '/api/merchant/storefront' $tokens.Alpha $starterSaved 400
$starterSaved.categories[0].imageUrl='';$starterSaved.categories[0].usePlaceholder=$false
$null=StoreJson 'alpha.localhost' PUT '/api/merchant/storefront' $tokens.Alpha $starterSaved 400
Write-Host 'Starter placeholders are explicit and never bypass tenant image ownership.'
$placement=StoreJson 'alpha.localhost' GET '/api/merchant/storefront' $tokens.Alpha
$placement.pageLinksPlacement='both'
$placed=StoreJson 'alpha.localhost' PUT '/api/merchant/storefront' $tokens.Alpha $placement
$publicPlaced=StoreJson 'alpha.localhost' GET '/api/storefront' ''
AssertValue ($publicPlaced.pageLinksPlacement -eq 'both') 'Page navigation preference persists through public contract'
$placed.pageLinksPlacement='unknown'
$null=StoreJson 'alpha.localhost' PUT '/api/merchant/storefront' $tokens.Alpha $placed 400
