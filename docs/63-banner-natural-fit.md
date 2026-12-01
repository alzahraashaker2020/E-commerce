# Natural banner image fitting

The live Layan artwork is a full landscape composition containing text. A legacy RTL rule mirrored campaign images, while Atelier's absolute image sizing/object-fit cover enlarged and cropped it. A fixed-height copy panel then overlapped the image; promotion text also inherited a low-contrast foreground.

Removed campaign image mirroring for all languages. Atelier now uses a natural two-column grid, with image aspect ratio preserved, object-fit contain, no forced height, independent top-aligned copy and unfilled space beneath shorter content. Mobile stacks the full image and copy. Explicit temporary illustrations retain their own responsive panel. Merchant theme previews also show the complete banner image.

The default Atelier palette now uses warm ivory/brown and blush accents. Explicit custom colors remain supported. Promotion foreground/background tokens are paired for readable contrast; header and category text follow the theme palette. Arabic headings use the existing local Arabic font.

No merchant JSON, uploaded artwork, links or products were changed. Verified the actual Layan banner at 1440px/390px in both Arabic and English: original/rendered image ratios match, transform is none, and copy/image rectangles do not overlap. Production build and all 95 Angular checks passed. Rollback is CSS/token changes only; no database migration.
