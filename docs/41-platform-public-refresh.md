# Platform public experience — first iteration

The user provided Matgarak's platform and Layan merchant store as references, then
selected **platform first, merchant storefront second**. This iteration changes
the public platform home/pricing presentation; merchant registration, dashboards,
standalone stores, APIs and database contracts retain their existing behavior.

## Reference evidence and limits

Read https://matgarak.com/en: platform proposition, capabilities, merchant
onboarding calls to action and subscription presentation. Advertised third-party
capabilities are marketing claims, not verified backend behavior or features we
can promise in our product. No competitor prices, copy or brand assets imported.

Layan https://layan-store.matgarak.com/ar was unavailable to the web reader.
Visual browsing timed out; Windows browser control was then stopped because the
current browser URL could not be verified. No subsequent browser automation or
visual-parity claim is made for this iteration. Screenshots/interactive visual QA
of the new interface remain outstanding.

## Implemented experience

- Existing dark green/lime identity, new page-specific layout and storefront
  illustration with actual published marketplace products, neutral placeholders
  when a product image cannot be resolved, and a deliberate empty state.
- Merchant capability overview and three real onboarding steps. No fabricated
  revenue, merchant counts, reviews or instant activation/payment promises.
- Site brand/headline/introduction/about/mission remain sourced from platform
  content. Pricing, currencies, periods, product limits and feature lists remain
  sourced from published plans; chosen planId still reaches merchant registration.
- Pricing loading, retry and empty states; accurate approval/payment explanation.
- FAQs, marketplace call to action and merchant/customer/carrier/admin login links.
- Arabic/English labels, RTL logical properties, keyboard focus, semantic headings,
  native accessible FAQ details and responsive navigation with aria-expanded.
- PlatformOverviewComponent owns the benefits/onboarding section independently
  of plan API loading. Home styles do not modify the shared platform-public.css
  used by other pages. No dependencies or build budget changes.

## Verification and outstanding work

Angular production build passes; all 103 statically identifiable home/overview
English labels have Arabic entries. Existing carrier CSS warning remains; new
home CSS is 10.13kB, above the 6kB warning threshold, below the unchanged 10kB
error threshold. Reduce page styling further when refining the next iteration.
Local launcher restarted only after finding ports5000/4300 unused; no browser
opened automatically. HTTP/API checks verify availability and real data sources;
they do **not** substitute for rendered visual or interaction tests.

Before calling the visual refresh final: inspect actual Arabic/English layouts at
360/390/768/1440, keyboard navigation, menu open/close, FAQs, content/plan empty
and failure states, and plan selection into registration. Then align merchant
registration and plan detail presentation with this design; storefront redesign
follows separately. No paid plan settings or content records changed.

Rollback: restore the previous platform-home template/component and remove its
new page styles/overview component plus unused translation keys. Public URLs,
API contracts and persisted data require no rollback.
