# Template-based store setup assistant

## Scope and decision
The user chose prepared activity templates and editable previews now, with AI integration deferred. This implementation performs no AI/network generation and requires no API account. The UI explicitly calls it template setup rather than AI generation.

An editor-local assistant accepts store activity (fashion, kids, beauty, home or general), brand and optional description. It prepares an interactive preview: merchant clicks brand/banner/category/section text or a page to edit it. Five standard pages start as unpublished editing drafts. Illustrations and product card shapes are explicitly temporary examples; no products, prices, categories in the catalog, stock or orders are invented.

## Draft safety
Generating/rebuilding changes only assistant-local preview state. Applying copies the proposal into the editor draft, without an API save. Default application fills only empty fields/arrays and missing pages. Replacing homepage/theme/sections requires checking an explicit option. Existing policy pages and publication states are always preserved. The mapper allows only presentation keys; document version, business mode, contacts, translations and catalog/inventory state are retained. Undo restores the pre-application local draft; successful save/reload clears undo state. Regular editor controls are hidden while the assistant is open to keep the workflow focused.

## Temporary visuals
Banner and Tile gain additive `usePlaceholder` booleans in the existing JSON document, default false. Only explicitly flagged items may omit an uploaded image. Any nonempty image still undergoes tenant ownership/path validation even when flagged. Merchant uploads clear the placeholder flag. Public rendering uses local CSS illustrations and never requests an empty image URL. No new files, migrations, external images or dependencies are needed for temporary visuals. Existing upload-required behavior stays unchanged for ordinary items.

## Files and extensibility
- `storefront-starter.ts`: pure activity templates and allowlisted draft merge.
- `storefront-starter.component.ts/html/css`: input, interactive preview and explicit apply.
- Merchant storefront component: launch/apply/undo, placeholder control and validation.
- StorefrontContent: bounded existing document contract with explicit placeholder flags.
- Storefront service / KidsHome / store-theme CSS: typed flag and safe public placeholder rendering.
- Arabic dictionary: assistant guidance.

A future AI provider should return a bounded presentation proposal through a separate authenticated server endpoint, with server-side key storage, quotas/timeouts and validation. It should reuse the same preview/apply/review workflow. No AI adapter or keys are falsely represented as active in this version.

## Verification and rollout
95 Angular checks passed, including five activities, preservation-by-default and sensitive-field/policy protection. Nine infrastructure presentation checks passed, including explicit placeholder persistence and rejection of foreign images. 430 isolated HTTP regression checks passed, including the public JSON contract, optimistic concurrency and tenant image protection. Browser fixtures in Arabic/English verified inline editing, no save before explicit action, apply/undo/save, policy preservation and mobile/public layout without overflow. API and UI builds passed. No real merchant content was changed to exercise the assistant.

Rollback should retain placeholder flag/rendering support for stores already saved with temporary illustrations; replace those illustrations before removing support. Existing schemas and data need no destructive conversion. No commit/push/deployment was performed.
