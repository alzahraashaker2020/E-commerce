# Brand-guided template setup and page navigation

## Behavior
Before building the template preview, merchants can supply or reuse a logo/header image and select preferred primary/accent/background/text colors. Image uploads use the existing authenticated, tenant-scoped 5 MB endpoint. A local 32px canvas samples image colors to offer an optional starting palette; merchants explicitly apply/adjust it. Existing asset colors can also be suggested without re-upload. No AI or external image service is called.

The preview renders the chosen logo/header and palette. Explicit identity choices are applied even in fill-missing mode; a newly chosen header replaces only the existing first banner image in that mode, preserving its copy. Version, activity mode and policy-page protections remain unchanged. Preferences stay in the editor draft until Save.

Page-link placement is configurable during setup and later under Content & pages: header, footer or both. The additive JSON `pageLinksPlacement` defaults to footer for older documents, preserving current navigation. Both managed and classic public shells honor it. Only published pages are considered; draft pages remain absent from both locations. Mobile navigation retains the existing menu behavior. Logo/name/subtitle wrapping is constrained to the viewport.

## Files and persistence
Starter component handles upload/sampling/preview controls; the existing allowlisted draft mapper handles identity changes. StorefrontContent validates the new placement enum, without migration or catalog writes. StorefrontService provides published header/footer projections consumed by both public shells. Arabic labels cover the new controls. No user API keys, external dependencies or provider accounts are involved.

## Verification
100 Angular tests passed, including explicit identity merging and all placement/private-page combinations. Ten presentation persistence tests passed. 435 isolated HTTP checks passed, including public placement round-trip and invalid-value rejection. EN/AR browser fixtures cover simulated upload, image palette suggestion, manual colors, draft/undo/save, published links in both locations and mobile layout. Builds passed. No live merchant content or images were changed by tests.

## Limits and rollback
Color sampling is a heuristic starting suggestion, not an inferred brand specification; transparency/light backgrounds and monochrome art can yield limited palettes. Manual selection stays available. Uploading a file stores an asset even if the draft is later discarded, matching existing upload behavior. Reverting public placement support falls back to existing footer links; retain enum/JSON support for saved preferences. No destructive database operation is required.
