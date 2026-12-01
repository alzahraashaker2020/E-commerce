. (Join-Path $PSScriptRoot 'platform-users-checks.ps1')
$gHost='alpha.localhost';$gOwner=$mOwner
$gProduct=StoreJson $gHost POST '/api/merchant/products' $gOwner @{name='Promotion fixture';categoryId=$ledgerCategory.id;basePrice=100;stockQuantity=30;isActive=$true;hasVariants=$false}
$gDiscount=StoreJson $gHost POST '/api/merchant/discounts' $gOwner @{code='GROWTH50';type='Percentage';value=50;isActive=$true}
$gRule=@{id=$gDiscount.id;version=0;automatic=$true;minimumSubtotal=100;maximumDiscount=20;totalLimit=2;perCustomerLimit=1}
$null=StoreJson $gHost PUT '/api/merchant/discounts/promotions/rules' $ledgerStaff $gRule 403
$null=StoreJson $gHost PUT '/api/merchant/discounts/promotions/rules' $ledgerCustomer $gRule 403
$ruleSaved=StoreJson $gHost PUT '/api/merchant/discounts/promotions/rules' $gOwner $gRule
$null=StoreJson $gHost PUT '/api/merchant/discounts/promotions/rules' $gOwner $gRule 409
$gQuote=@{areaId=$ledgerArea.id;lines=@(@{productId=$gProduct.id;quantity=1})}
$quoted=StoreJson $gHost POST '/api/checkout/quote' $ledgerCustomer $gQuote
AssertValue ($quoted.discountTotal -eq 20) 'Best automatic discount respects maximum amount'
$guestQuote=StoreJson $gHost POST '/api/checkout/quote' '' $gQuote
AssertValue ($guestQuote.discountTotal -eq 0) 'Customer-limited discounts require authenticated customer'
$gOrder=@{idempotencyKey=[guid]::NewGuid().ToString();areaId=$ledgerArea.id;guestName='Promotion buyer';guestEmail='promotion-buyer@example.invalid';addressLine1='Test street';city='Cairo';stateRegion='Cairo';postalCode='11511';country='Egypt';contactPhone='01000000000';paymentMethod='Cash';expectedTotal=$quoted.total;expectedCurrencyCode=$quoted.currencyCode;lines=$gQuote.lines}
$sale=StoreJson $gHost POST '/api/checkout' $ledgerCustomer $gOrder
$replay=StoreJson $gHost POST '/api/checkout' $ledgerCustomer $gOrder
AssertValue ($sale.orderNumber -eq $replay.orderNumber -and $sale.discountTotal -eq 20) 'Order replay preserves discount without consuming twice'
$again=StoreJson $gHost POST '/api/checkout/quote' $ledgerCustomer $gQuote
AssertValue ($again.discountTotal -eq 0) 'Per-customer usage is enforced after successful placement'
$hub=StoreJson $gHost GET '/api/merchant/discounts/promotions' $gOwner
AssertValue ($hub.rules[0].usedCount -eq 1) 'Quotes and idempotency replay consume no extra quota'
$null=StoreJson 'beta.localhost' GET '/api/merchant/discounts/promotions' $gOwner $null 401
$betaHub=StoreJson 'beta.localhost' GET '/api/merchant/discounts/promotions' $tokens.Beta
AssertValue ($betaHub.rules.Count -eq 0 -and $betaHub.offers.offers.Count -eq 0) 'Promotion settings and usage remain tenant isolated'
# One remaining redemption raced by independent guest orders; exact discounted total prevents silent full-price orders.
$gRule.version=$ruleSaved.version;$gRule.perCustomerLimit=$null;$ruleSaved=StoreJson $gHost PUT '/api/merchant/discounts/promotions/rules' $gOwner $gRule
$raceOrder=@{}+$gOrder;$raceOrder.expectedTotal=$sale.total;$raceOrder.guestEmail='race-promotion@example.invalid';$raceJson=$raceOrder|ConvertTo-Json -Depth 10 -Compress
$race=1..3|ForEach-Object -Parallel {$b=$using:raceJson|ConvertFrom-Json;$b.idempotencyKey=[guid]::NewGuid().ToString();$r=Invoke-WebRequest -Uri ($using:base+'/api/checkout') -Headers @{Host='alpha.localhost'} -Method POST -ContentType application/json -Body ($b|ConvertTo-Json -Depth 10 -Compress) -SkipHttpErrorCheck -TimeoutSec 45;[pscustomobject]@{Status=[int]$r.StatusCode;Body=$r.Content}} -ThrottleLimit 3
AssertValue (@($race|Where-Object Status -eq 200).Count -eq 1 -and @($race|Where-Object Status -notin @(200,409)).Count -eq 0) 'Concurrent orders cannot exceed final coupon redemption'
$hub=StoreJson $gHost GET '/api/merchant/discounts/promotions' $gOwner
AssertValue ($hub.rules[0].usedCount -eq 2) 'Usage remains exactly at configured cap'
# Popup event collection accepts only public active offers and never exposes rule/customer details.
$offerId=[guid]::NewGuid().ToString('N');$offers=@{version=0;offers=@(@{id=$offerId;title='Demo offer';body='Test popup';titleAr='عرض تجريبي';bodyAr='وصف العرض';discountId=$gDiscount.id;active=$true})}
$null=StoreJson $gHost PUT '/api/merchant/discounts/promotions/offers' $gOwner $offers
$public=StoreJson $gHost GET '/api/offers' ''
AssertValue ($public[0].code -eq 'GROWTH50' -and ($public|ConvertTo-Json -Depth 10) -notmatch 'totalLimit|perCustomerLimit|customerKey|usedCount') 'Public offers only expose approved display text and code'
$visitor=[guid]::NewGuid().ToString('N');$eventHeaders=@{Host=$gHost;'X-Offer-Visitor'=$visitor}
foreach($kind in @('view','view','click')){ExpectStatus (Invoke-WebRequest -Uri ($base+'/api/offers/events') -Headers $eventHeaders -Method POST -ContentType application/json -Body (@{id=$offerId;kind=$kind}|ConvertTo-Json) -SkipHttpErrorCheck) 200 'Record deduplicated anonymous event'}
$null=StoreJson $gHost POST '/api/offers/events' '' @{id=$offerId;kind='order'} 400
$hub=StoreJson $gHost GET '/api/merchant/discounts/promotions' $gOwner
AssertValue ($hub.analytics.offers[0].views -eq 1 -and $hub.analytics.offers[0].clicks -eq 1 -and $hub.analytics.offers[0].placedOrders -eq 0) 'Views dedupe and client cannot fabricate conversion'
$gRule.version=$ruleSaved.version;$gRule.totalLimit=3;$null=StoreJson $gHost PUT '/api/merchant/discounts/promotions/rules' $gOwner $gRule
$attributedOrder=@{}+$gOrder;$attributedOrder.idempotencyKey=[guid]::NewGuid().ToString();$attributedOrder.discountCode='GROWTH50'
$response=Invoke-WebRequest -Uri ($base+'/api/checkout') -Headers $eventHeaders -Method POST -ContentType application/json -Body ($attributedOrder|ConvertTo-Json -Depth 10 -Compress) -SkipHttpErrorCheck
ExpectStatus $response 200 'Server attributes order after recorded popup click'
$hub=StoreJson $gHost GET '/api/merchant/discounts/promotions' $gOwner
AssertValue ($hub.analytics.offers[0].placedOrders -eq 1 -and $hub.analytics.offers[0].conversionRate -eq 100 -and $hub.analytics.offers[0].deliveredOrders -eq 0) 'Attribution separates placed orders from delivered revenue'
# Invitations queue through the real encrypted outbox and are accepted only on the originating store.
$team=StoreJson $gHost GET '/api/merchant/staff' $gOwner;$inviteRole=@($team.roles|Where-Object name -eq 'Marketing team')[0]
$inviteBody=@{email='invited-growth@example.invalid';roleId=$inviteRole.id;days=3}
$null=StoreJson $gHost POST '/api/merchant/staff/invitations' $mStaff $inviteBody 403
$null=StoreJson $gHost POST '/api/merchant/staff/invitations' $gOwner $inviteBody
$list=StoreJson $gHost GET '/api/merchant/staff/invitations' $gOwner
AssertValue ($list[0].state -eq 'Pending' -and ($list|ConvertTo-Json -Depth 10) -notmatch 'tokenHash|#token=') 'Owner invitation list has state and expiry but no secret token'
$inviteToken='';$deadline=[DateTime]::UtcNow.AddSeconds(15)
do{foreach($file in Get-ChildItem (Join-Path $runDir "store-data/$($stores.Alpha.id)/sent-emails") -Filter 'message-*.txt'){$text=[IO.File]::ReadAllText($file.FullName);if($text.Contains('invited-growth@example.invalid')){$inviteToken=[regex]::Match($text,'#token=([A-Za-z0-9_-]{43})').Groups[1].Value}};if(!$inviteToken){Start-Sleep -Milliseconds 200}}while(!$inviteToken -and [DateTime]::UtcNow -lt $deadline)
AssertValue ($inviteToken.Length -eq 43) 'Invitation delivered only to private development email sink'
$accept=@{token=$inviteToken;username='invited-growth';password='Invitation-Password-12345'}
$null=StoreJson 'beta.localhost' POST '/api/staff-invitations/accept' '' $accept 400
$null=StoreJson $gHost POST '/api/staff-invitations/accept' '' $accept
$null=StoreJson $gHost POST '/api/staff-invitations/accept' '' $accept 400
$invited=(StoreJson $gHost POST '/api/merchant/auth/login' '' @{username='invited-growth';password='Invitation-Password-12345'}).token
$access=StoreJson $gHost GET '/api/merchant/session' $invited
AssertValue (!$access.isOwner -and 'marketing.manage' -in $access.permissions -and 'catalog.manage' -notin $access.permissions) 'Accepted employee only receives selected role'
$null=StoreJson $gHost GET '/api/merchant/staff' $invited $null 403
$null=StoreJson $gHost POST '/api/merchant/staff/invitations' $gOwner @{email='revoked-growth@example.invalid';roleId=$inviteRole.id;days=3}
$list=StoreJson $gHost GET '/api/merchant/staff/invitations' $gOwner;$pending=@($list|Where-Object email -eq 'revoked-growth@example.invalid')[0]
$null=StoreJson $gHost DELETE ("/api/merchant/staff/invitations/"+$pending.id) $gOwner
$list=StoreJson $gHost GET '/api/merchant/staff/invitations' $gOwner
AssertValue (@($list|Where-Object id -eq $pending.id)[0].state -eq 'Revoked') 'Owner can revoke outstanding invitation'
$backup=Request POST ("/api/platform/operations/backups/"+$stores.Alpha.id) $platformToken;ExpectStatus $backup 200 'Growth usage and invitations back up';$backupId=($backup.Content|ConvertFrom-Json).data.id
ExpectStatus (Request POST ("/api/platform/operations/backups/"+$backupId+'/verify') $platformToken) 200 'Growth backup restores and verifies'
Write-Host 'Growth: automatic/manual selection, caps, concurrent/replayed checkout, public events, tenant privacy, invitation outbox/acceptance/roles and backup passed.'
