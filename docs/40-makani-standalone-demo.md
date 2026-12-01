# Makani standalone demo

Two independent delivery options use the same standalone application: a temporary
Cloudflare URL on a separate local process, and an IIS package for SmarterASP.NET.
Neither requires changes to the production SQL Server database or SaaS registry.

## Data boundary

`tools/Shop.DemoPack` reads only the DefaultStore catalog and public design, exports
them into a **new SQLite demo database**, and checks foreign keys. This provider is
for the portable demo only; the original system continues using SQL Server.
It exports categories, sizes, colors, currencies, status definitions, delivery
regions, products, variants, galleries and store currency. It clears deterministic
seeds from the new database before importing. It never copies customers, orders,
tracking proofs, outboxes, reviews, subscribers, discounts, operators, companies,
subscriptions, merchant passwords, recovery data, journals or another store.

Only referenced `/uploads` images belonging to DefaultStore are copied. Public
Angular assets ship with the production frontend. Contact email is replaced with
`demo@example.invalid`; support phone and newsletter are disabled. Email sending
is disabled. A fresh merchant password and signing key are generated for each
package. `access.private.json` is outside the deployable directory and zip.
Anyone given the merchant credentials can alter the isolated demo, including its
catalog and new demo orders. It is not a read-only presentation.

## Build a new hosting package

Run `scripts/build-makani-demo.ps1 -HostName your-actual-site.example` from PowerShell.
It builds the API and Angular, exports a fresh catalog, and writes an ignored
`src/Shop.Api/obj/makani-demo/package-*/makani-smarterasp.zip`.
No original secrets or store-data directories are copied. The package includes
private configuration and a demo DB: give it only to the hosting account owner,
never publish the zip as a downloadable website file.

The default hostname is a local placeholder. Obtain the actual hostname before
deployment and set `Platform:DefaultStoreHost` in runtime/appsettings.json **before
first startup**. Once started, the isolated registry records the host and database
identity. Do not move an already-started runtime and its registry between machines;
use the unopened hosting archive instead. Local and hosted packages have separate
credentials and signing keys.

## SmarterASP.NET setup

1. Create a **new website**, separate from any existing live site, in the hosting
   dashboard; obtain its temporary domain or assign the intended domain.
2. Select an ASP.NET Core hosting configuration compatible with this framework
   dependent .NET 7 app. Verify installed runtime, process architecture and SQLite
   native library support with the account; support on a particular site must not
   be inferred solely from the provider's general marketing page.
3. Upload/extract only the contents of `makani-smarterasp.zip` into the application
   root. `Shop.Api.dll`, web.config, appsettings.json and shop_demo.db sit together;
   Angular and uploaded images sit in `wwwroot`. Do not place configuration/DB in
   wwwroot. Do not upload access.private.json, logs, obj, the source checkout or the
   archive itself as a publicly downloadable file.
4. Set the real hostname before first launch. Allow the app pool to write its
   private database/registry and store-data folders plus wwwroot/uploads. Keep
   directory listing disabled and use HTTPS for the site and merchant login.
5. Test `/`, `/merchant/login`, `/merchant/products`, an image and a new demo order.
   Confirm `/appsettings.json`, `/shop_demo.db`, `/api/platform/stores` and unknown
   `/api/*` URLs return 404. Login uses that package's private access file.

Actual deployment remains pending the user creating a hosting website and making
the hosting dashboard available. No hosting credentials are required in chat.
No publish, purchase, DNS change or original-site replacement is performed by
the packaging script.

## Temporary local demo

Run the isolated runtime from its own working directory, Production environment,
loopback port 4971. Use `makani-demo.localhost` as the configured store hostname.
Cloudflare Quick Tunnel forwards only this port with
`--http-host-header makani-demo.localhost`. It does not expose ports 5000/4300 or SQL
Server. The URL changes on restart and requires the device/network/processes to
remain running. Stop only PIDs recorded for this demo, verifying their start times;
do not use the original site's stop script. Never share the original accounts.

## Routing, verification and rollback

`Deployment:ServeSpa=true` opts standalone installs into same-origin Angular
fallback. SaaS and ordinary API installs retain existing routing. Only extensionless
GET routes receive index.html; unknown API/upload paths, file names and other verbs
remain 404. Store resolution, authentication and authorization still run first.

Verified on the initial demo: merchant sign-in, 15 products, no preexisting
customers/orders, no broken homepage images, desktop/mobile widths 1440/390,
create/update/delete of a temporary demo product, public HTTPS sign-in, and private
configuration URLs inaccessible. Original SQL data is never a write destination.

Rollback: stop the two isolated processes, remove the new hosting site if deployed,
and retain/archive the demo package. The original application remains running.
Disable ServeSpa to revert opt-in fallback; remove the exporter/scripts independently.

Existing .NET 7 EOL and AutoMapper/JWT dependency advisories remain unresolved.
This is an evaluation demo, not approval to launch a production sales service.
