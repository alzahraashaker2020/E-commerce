# Platform identity and access UI — 2026-11-18

Delivered:
- Fixed landing-page invisible CTA text by excluding `.button` from the general
  `.home-page a` color rule. Dark/lime/outline buttons retain their explicit contrast.
  No increase to CSS budgets or use of !important to hide the underlying collision.
- Added scoped access.css identity tokens: deep green, cream, consistent marks,
  navigation/language placement, form controls, focus, cards, primary/disabled actions.
  Public storefront product/theme colors and management permissions remain independent.
- Rebuilt merchant onboarding into a responsive intro plus clearly grouped personal,
  business and plan sections; native form names, validators, approval/terms and request
  payload including planVersion remain. Existing application-status lookup retained.
- Plans now have a separate recoverable load error and retry without clearing typed
  business data. Loading/missing plans still prevent submission through the form.
- Unified account selection, customer login/registration, merchant login, recovery,
  staff invitation acceptance and carrier login presentation. Carrier login/recovery
  use the access shell rather than an unrelated dashboard/store shell; route guards
  and API authentication semantics are unchanged. Recovery title/button translations
  are now applied consistently.

Files:
client/src/access.css; styles.css; app.component.ts/html;
features/account/merchant-registration.component.ts/html/css/spec.ts;
features/account/account-recovery.component.ts;
features/platform/platform-home.component.css; core/i18n/ar.ts.

Verification:
- Production Angular build succeeds with original budgets. Existing carrier/home CSS
  warning thresholds remain; hard limits were not raised.
- 70 headless Angular tests pass, including retry retaining draft fields and unchanged
  registration request contracts after redesign.
- Built-UI browser checks in EN/AR: landing CTA computed foregrounds, merchant retry,
  complete mocked application submission, nine access flows, desktop/mobile including
  320px checks; screenshots visually inspected. Mock API checks never created accounts.
- Real local API was stopped at first inspection; restarted Shop Full UI through
  Visual Studio. Real onboarding plans returned HTTP200 with one published plan.
  Existing Chrome registration page showed updated styling without load error.
- Native API/business/database code and dependencies unchanged. No commit/push/deploy.
  Rollback restores the scoped access styles/templates and old shell classification;
  no database rollback or data edits are needed.
