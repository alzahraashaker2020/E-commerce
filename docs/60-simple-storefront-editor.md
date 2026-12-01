# Guided storefront editor and template layout

## Problem and behavior
One Angular form contains all three editor tabs. Hidden required fields previously disabled Save without identifying them. Save now stays available except during save/upload, validates all tabs before sending, and lists issues with links to the correct tab and field. Field help identifies required versus optional inputs, format examples, character limits and accessible inline errors. Photo cards/banners require their own uploaded image; incomplete unused items can be removed. Existing conflict handling retains the draft.

Content groups are collapsible. Theme selection applies a template palette and section arrangement without removing products, images, translations or curated content. The merchant toggles section visibility and uses move buttons to change order. Optional advanced colors are collapsed. A draft preview follows the template and visible content; publishing still requires Save. Extra empty product selection slots are not added to the layout list. New product selections join an existing configured layout; deleting indexed content adjusts its layout references.

## Files and boundaries
- MerchantStorefront component TS/HTML/CSS: editor validation, explanations, linked issue summary, template controls and preview.
- StorefrontFieldGuideDirective: editor-local input guidance and accessibility, translated at runtime.
- StorefrontService / KidsHome: ordered DOM rendering of saved visible blocks; old documents preserve existing rendering. Classic stores opt into managed layout only after explicitly starting a template arrangement.
- StorefrontContent: additive `homeLayout` inside the existing JSON document. Allowed keys are categories, ages, banner0/1, section0..5 and benefits. Duplicate/unknown keys are rejected. No database migration or data rewrite.
- Arabic dictionary: help text and template controls.

## Preserved behavior and risks
Existing API routes, tenant authorization, optimistic document version, product/stock/order data, uploaded-image ownership, plain-text policies and private-page filtering remain unchanged. Save still publishes the combined draft across the three tabs; errors identify the relevant tab. Empty legacy homeLayout uses the old display order. Hiding a block controls display and does not make its content confidential. Template choice intentionally restores its palette; custom colors remain an optional subsequent adjustment.

Layout references use bounded content positions. Editor removal adjusts following positions so the remaining items keep their references. External clients replacing or reordering raw arrays must update homeLayout consistently. A future block-ID scheme should be separately designed if arbitrary external content editing is introduced.

## Verification
88 Angular tests passed, including cross-tab validation, missing photos and template/content preservation. Eight infrastructure presentation tests passed, including JSON persistence/order/visibility and invalid layout rejection. 424 isolated HTTP regression checks passed, covering public layout round-trip, tenant isolation and stale-version rejection. Browser checks in Arabic/English at desktop and 390px mobile verified field hints, error links, successful save, template choice, hidden-section rendering and no overflow. API and Angular production builds passed. No live merchant content was changed during testing.

## Rollback
Revert the guided UI and renderer together; retain layout deserialization if configured stores already exist. Existing document data needs no destructive migration. Old clients can ignore the additive field but should not overwrite a newer document without its optimistic version. No commit/push/deployment performed.
