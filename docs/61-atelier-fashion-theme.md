# Atelier fashion template

Added the `atelier` theme to server-side storefront validation, the merchant template picker and public managed storefront rendering. The default layout starts with the main campaign, curated products, collections, the second campaign and benefits; the merchant retains the existing visibility/order controls.

The visual style uses ivory/charcoal tokens, editorial headings, a split image/text campaign, portrait collection/product photos and restrained navigation/buttons. Mobile campaigns stack image and copy, with two product columns. Theme styles are scoped to the public `theme-atelier` shell and do not alter management pages or other themes. Existing uploaded photos, products, stock, translations and content are preserved. Choosing the template selects its palette and square corners; merchant color/corner customization remains available.

No new database schema, dependencies, external fonts or downloaded assets. The active merchant theme was not changed automatically. Existing empty layouts and older theme keys continue working.

Verification: Angular production build and 88 UI tests passed; eight infrastructure presentation tests passed, including saving all four themes and preserving catalog/privacy behavior. Browser fixtures verified Atelier selection, save, responsive editor and public rendering in Arabic/English. Live content was not edited. Rollback requires retaining server support for any atelier documents already saved, or explicitly selecting a previous theme before removing support.
