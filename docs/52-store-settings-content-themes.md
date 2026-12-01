# Store settings, content and themes — 2026-11-17

Pre-phase: extend the existing managed StorefrontContent JSON document and optimistic
version; preserve /merchant/storefront API/routes and classic/kids styles. No schema
migration, product/stock/order/account changes or theme-triggered demo seeding.

Files: StorefrontContent document/validation/public projection/translation sources,
merchant storefront controller no-store; merchant-storefront editor template/styles/
component with settings/content/themes query tabs, logo uploader, page editor and
local draft preview; shell navigation/query links, service public model/theme helpers,
classic and managed storefront shells/home routing, public pages component/route,
scoped theme stylesheet, Arabic and tests. Existing currency/delivery/email/language
management stays linked via original permissions/routes.

Add boutique theme using the existing managed product/card/cart components with a
distinct scoped visual treatment. Optional custom colors/default-off for classic
backward compatibility, deterministic button foreground contrast. Logo must be an
image uploaded to the same store. HTTPS social links and international WhatsApp
number validated; address and SEO text bounded. Plain-text About/Shipping/Returns/
Privacy/Terms pages have explicit publication state; public API and translation
dictionary must exclude unpublished pages. No HTML scripts/CSS URLs/user templates.

All document writes keep design.manage + existing StorefrontDesign feature gate;
no new permission grants. CAS conflict preserves draft, reload is explicit; no
automatic overwrite of translations or hidden sections. Navigation tabs preserve
draft in the same component. Theme applies only to public storefront, never platform,
merchant, carrier or account-access management branding. Preview is local, saving
publishes appearance; new pages remain drafts until explicitly published.

Acceptance: old documents/clients, custom colors/logo, three themes, public page
publication/privacy, malformed URL/color/page and cross-store references rejected,
CAS conflict, authorization/feature/tenant boundaries, actual storefront behavior,
EN/AR/mobile editor and public pages. Tests isolated SQLite/SQLServer, no production
DB writes/commit/push/deploy. Rollback disables added UI/theme and retains JSON fields;
review downgrades to avoid older writers dropping newly saved JSON properties.

## Delivered usage

The Store settings navigation now has three links to the existing editor:
`/merchant/storefront?tab=settings`, `?tab=content` and `?tab=themes`. Changing tabs
retains the same draft; Save applies all three tabs together. Reload saved version
requires explicitly confirming discarding the draft. A CAS conflict preserves local
content/version and never silently overwrites another editor's save.

- Settings: brand/name/subtitle/logo, support email/phone/address, international
  WhatsApp digits, HTTPS Facebook/Instagram, marketplace/activity settings, browser
  title and meta description. Existing currency/delivery/email/language links retain
  their separate permission gates. Installation-locked business mode remains locked.
- Content: announcement/shipping and homepage copy, collection/age cards, banners,
  curated product selections, merchandising labels, highlights and newsletter controls,
  plus five optional plain-text About/Shipping/Returns/Privacy/Terms pages. Pages
  default to draft; explicit publication adds public footer links and `/pages/{slug}`.
  Published page text also participates in the existing translation editor. No policy
  boilerplate or fabricated legal content is installed.
- Themes: Classic, Kids and Boutique/homewear cards, optional primary/accent/background/
  text colors, corner styles and palettes, local draft preview and contrast-derived
  primary/accent foregrounds. Selecting a theme changes presentation only. Public
  managed shell/home/catalog reuse existing product/size/cart components; classic
  keeps its catalog/grid and now honors saved homepage copy/cards/selections/banners.

Logo upload reuses the existing validated same-store image endpoint. No external
images/fonts are downloaded or theme packages installed. Public appearance tokens
are scoped away from platform/merchant/carrier/access management surfaces. Classic
custom-color defaults are off to preserve the legacy palette; existing Kids brand
primary and red promotion strip remain defaults. Boutique has a distinct quiet
serif/editorial treatment. SEO metadata is client-rendered, not an SSR/SEO overhaul.

New editor-options API returns only category/product IDs and names to design.manage
staff, allowing a designer to populate selectors without granting catalog/stock/cost
access. Internal document/options responses use no-store. All existing document
fields/translations and optimistic versioning remain; public JSON, direct pages and
public translation sources exclude unpublished policy pages. No schema change.

## Verification

API/Angular production builds pass.57 SQLite infrastructure checks,7 focused real
SQLServer presentation checks and40 regression checks pass. Full frontend run:52
checks, then6 focused editor/theme checks including the added explicit-reload case.
665 real HTTP checks each on isolated SQLite and shared MAXSYSTEM SQLServer pass:
draft privacy, published/unpublished endpoints, CAS, logo/social/color/page validation,
design-only metadata/no financial data, tenant isolation and backup/verified restore,
plus previous customer/import/catalog/cost/order/stock/staff regressions.

Mocked Chrome EN/AR1440/390 verifies draft tabs/theme selection/palette, CAS retention,
saved Boutique and Classic rendering, actual white-primary/black-button foreground,
public policy pages/404 drafts, no public skin on merchant management and no overflow.
Arabic editor/public screenshots inspected. PostgreSQL JSON storage is unchanged;
no live PostgreSQL run. No original live database/public demo write or deployment,
commit or push. Existing .NET7/JWT/AutoMapper and unrelated platform/carrier CSS
warnings remain; no new stylesheet budget limit was raised.

Limitations: appearance/content publish together on Save, not a persistent multi-user
draft/publish workflow or theme version history. Unpublished pages are private drafts,
not password-protected public pages. No custom CSS/JavaScript/template code, rich HTML
editor, domain/DNS provisioning or automatic translations. Deploy frontend/backend
together; an older writer can discard JSON fields it does not understand.
