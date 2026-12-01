# Isolated fixtures; preserve the full previous customer/catalog/order checks.
. (Join-Path $PSScriptRoot 'customer-profile-checks.ps1')
$themeHost='alpha.localhost';$themeOwner=$profileOwner
$doc=StoreJson $themeHost GET '/api/merchant/storefront' $themeOwner
$stale=($doc|ConvertTo-Json -Depth 20)|ConvertFrom-Json
$oldSections=($doc.sections|ConvertTo-Json -Depth 10 -Compress)
$doc.theme='boutique';$doc.brandName='Presentation shop';$doc.logoUrl="/uploads/stores/$($stores.Alpha.id)/logo.webp";$doc.useCustomColors=$true;$doc.primaryColor='#173f3f';$doc.accentColor='#a4b678';$doc.backgroundColor='#f6f7f0';$doc.textColor='#183d3d';$doc.cornerStyle='rounded';$doc.supportAddress='Cairo';$doc.whatsAppNumber='201000000000';$doc.instagramUrl='https://www.instagram.com/example';$doc.facebookUrl='https://www.facebook.com/example';$doc.seoTitle='Presentation title';$doc.seoDescription='Presentation description'
$doc.pages=@(@{slug='about';title='About this shop';body='Public about body';isPublished=$true},@{slug='privacy';title='DRAFT-PRIVATE-TITLE';body='DRAFT-PRIVATE-BODY';isPublished=$false})
$doc.translations=@{'Public about body'='نص منشور';'DRAFT-PRIVATE-BODY'='PRIVATE-TRANSLATION'}
$savedDoc=StoreJson $themeHost PUT '/api/merchant/storefront' $themeOwner $doc
AssertValue ($savedDoc.theme -eq 'boutique' -and ($savedDoc.sections|ConvertTo-Json -Depth 10 -Compress) -eq $oldSections) 'Theme switch preserves curated content'
$publicDoc=StoreJson $themeHost GET '/api/storefront' ''
AssertValue ($publicDoc.pages.Count -eq 1 -and ($publicDoc|ConvertTo-Json -Depth 20) -notmatch 'DRAFT-PRIVATE|PRIVATE-TRANSLATION') 'Public JSON/translations do not leak unpublished content'
$page=StoreJson $themeHost GET '/api/storefront/pages/about' ''
AssertValue ($page.body -eq 'Public about body') 'Published pages are publicly readable'
$null=StoreJson $themeHost GET '/api/storefront/pages/privacy' '' $null 404
$null=StoreJson $themeHost GET '/api/storefront/pages/missing' '' $null 404
$null=StoreJson $themeHost PUT '/api/merchant/storefront' $themeOwner $stale 409
$current=StoreJson $themeHost GET '/api/merchant/storefront' $themeOwner
AssertValue ($current.brandName -eq 'Presentation shop') 'CAS conflict does not overwrite current appearance'
foreach($kind in @('logo','social','color','page')){
 $bad=($current|ConvertTo-Json -Depth 20)|ConvertFrom-Json
 switch($kind){'logo'{$bad.logoUrl='/uploads/stores/other/logo.png'}'social'{$bad.instagramUrl='javascript:alert(1)'}'color'{$bad.accentColor='red'}'page'{$bad.pages=@(@{slug='bad';title='Invalid';body='Text';isPublished=$true})}}
 $null=StoreJson $themeHost PUT '/api/merchant/storefront' $themeOwner $bad 400
}
$null=StoreJson $themeHost GET '/api/merchant/storefront/editor-options' $ledgerStaff $null 403
$null=StoreJson $themeHost POST '/api/merchant/staff/roles' $themeOwner @{name='Store designers';permissions=@('design.manage')}
$team=StoreJson $themeHost GET '/api/merchant/staff' $themeOwner;$designRole=@($team.roles|Where-Object name -eq 'Store designers')[0]
$null=StoreJson $themeHost POST '/api/merchant/staff/members' $themeOwner @{username='store-designer';email='designer@example.invalid';password='Designer-Password-123';roleId=$designRole.id}
$designer=(StoreJson $themeHost POST '/api/merchant/auth/login' '' @{username='store-designer';password='Designer-Password-123'}).token
$options=StoreJson $themeHost GET '/api/merchant/storefront/editor-options' $designer
AssertValue ($options.products.Count -gt 0 -and ($options|ConvertTo-Json -Depth 10) -notmatch 'stockQuantity|unitCost|password') 'Designer gets ID/name choices without catalog/financial access'
$null=StoreJson $themeHost GET '/api/merchant/products' $designer $null 403
$null=StoreJson $themeHost PUT '/api/merchant/storefront' $designer $current
$betaPublic=StoreJson 'beta.localhost' GET '/api/storefront' ''
AssertValue (($betaPublic|ConvertTo-Json -Depth 15) -notmatch 'Presentation shop|Public about body') 'Presentation content is store-local'
$null=StoreJson 'beta.localhost' GET '/api/merchant/storefront' $designer $null 401
$current=StoreJson $themeHost GET '/api/merchant/storefront' $themeOwner;$current.pages[0].isPublished=$false
$null=StoreJson $themeHost PUT '/api/merchant/storefront' $themeOwner $current
$null=StoreJson $themeHost GET '/api/storefront/pages/about' '' $null 404
$backup=Request POST ("/api/platform/operations/backups/"+$stores.Alpha.id) $platformToken;ExpectStatus $backup 200 'Appearance and content back up'
$id=($backup.Content|ConvertFrom-Json).data.id
ExpectStatus (Request POST ("/api/platform/operations/backups/"+$id+'/verify') $platformToken) 200 'Appearance and content restore and verify'
Write-Host 'Store presentation: boutique/content preservation, public/draft privacy, publication, validation, CAS, design-only metadata, tenant isolation and backup passed.'
