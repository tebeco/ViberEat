# Local Keycloak startup, one realm at a time

`aspire start` brings up `postgres:18`, creates separate Keycloak databases, then starts the two Keycloak servers **without** `--import-realm`. A successful master-realm OIDC discovery health check releases that server's setup children. Each child posts its rendered realm to the actual Keycloak Admin REST API, checks its login policy, client callbacks and published issuer, then exits. There is one writer per realm; a rendered file by itself is not a readiness signal.

| Parent | One-shot child | Frontend | API |
|---|---|---|---|
| `ViberEatAuthority` | `setup-consumers` | `vibereat-app` | `viber-eaters-api` |
| `ViberEatAuthority` | `setup-admins` | `vibereat-admin-app` | `admin-api` |
| `ViberEatAuthority` | `setup-emails` | `vibereat-emails-app` | `emails-api` |
| `CheckoutSystemAuthority` | `setup-foofood` | `foo-food-app` | `foo-food-api` |
| `CheckoutSystemAuthority` | `setup-kixfood` | `kix-food-app` | `kix-food-api` |
| `CheckoutSystemAuthority` | `setup-barfood` | `bar-food-app` | `bar-food-api` |

See `ApplicationTopology.cs` in `ViberEat.AppHost`: each pair calls `AddRealm` once. The server → child display relationship is **not** a startup dependency. The child `.WaitFor(server)`; both its UI and API `.WaitForCompletion(child)` (exit code **0**). The server must **not** wait for its own child. Email setup also waits for `setup-consumers` and `setup-admins` so both broker clients exist. Apps retain their separate npm-install, API and database dependencies. Internal services and the two workers have no unrelated human realm gates. This mirrors [Aspire's npm installer](https://github.com/microsoft/aspire/blob/81f56a6b6c58135826723e0e84426b2c42efcfe6/src/Aspire.Hosting.JavaScript/JavaScriptHostingExtensions.cs#L3020-L3049).

## Inspect or change the configuration

- Review the realm declaration in `ViberEat.Keycloak.Configuration/src/ViberEat.Keycloak.Configuration/realm-imports.json` and render the full Keycloak representations with `dotnet run eng/render-realms.cs` as described in the configuration project's README. No credentials are embedded there.
- Startup bootstraps a local master-realm **service account** (`vibereat-local-provisioner`) per server. `ViberEatAuthority-setup-secret` and `CheckoutSystemAuthority-setup-secret` are independent secret Aspire parameters, persisted in AppHost user secrets. Keycloak only bootstraps a service account on a fresh master realm. If reusing an existing volume, have its owner create/authorize that service account and configure the corresponding parameter; do not delete the database. Only the server and its short-lived jobs receive the secret. Never grant this account to an application user. Provision outside Aspire with a purpose-scoped administrative identity for real deployments; these children run only in local run mode.
- An existing managed realm with unchanged inputs is verified without writing. An unmanaged realm, changed config fingerprint, incorrect issuer or changed verified settings blocks dependents rather than wiping users, replacing secrets, or silently taking ownership. The fingerprint tracks desired inputs; it is **not** a comprehensive drift reconciler. Use an explicit reviewed migration for configuration changes on a persistent database. Back up persistent data before any manual migration. Realm setup does not seed a login credential or implement a business flow.
- The six protected APIs receive issuer, audience and authorized client ID; `/api/session` requires a valid bearer token. Health probes and development OpenAPI are intentionally anonymous. A frontend startup dependency is **not** a login mechanism: the product sign-in screens remain roadmap work. The admin setup credential never goes to the browser or a business API.
