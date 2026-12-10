# Keycloak realm imports

The .NET 11 renderer produces two import directories, one per Keycloak process, and `token-trust.json` for APIs. Run from the repository root with a **new** output directory under an existing parent:

```console
dotnet run eng/render-realms.cs ViberEat.Keycloak.Configuration/src/ViberEat.Keycloak.Configuration/settings.example.json eng/rendered-realms
dotnet test --project ViberEat.Keycloak.Configuration/test/ViberEat.Keycloak.Configuration.Tests/ViberEat.Keycloak.Configuration.Tests.csproj
```

| Local Keycloak resource | Default public address | Application realms |
| --- | --- | --- |
| `ViberEatAuthority` | `http://localhost:8511` | `consumers`, `admins`, `emails` |
| `CheckoutSystemAuthority` | `http://localhost:8513` | `FooFood`, `KixFood`, `BarFood` |

Every issuer is the exact public origin plus `/realms/{realm}`. Sharing a server is **not** sharing an issuer or signing keys. APIs check signature, lifetime, exact issuer, audience and authorized party. `token-trust.json` is not a global allowlist for every endpoint; select only the entry belonging to that API. The app roles do not grant any Keycloak administration powers.

| App | Realm | OAuth client | Local port |
| --- | --- | --- | ---: |
| `vibereat-app` | `consumers` | `viber-consumer`, public PKCE | 5173 |
| `vibereat-admin-app` (Next.js) | `admins` | `viber-admin`, confidential server-side | 5175 |
| `vibereat-emails-app` | `emails` | `vibereat-emails-web`, public PKCE, audience `vibereat-emails` | 5174 |
| `foo-food-app` | `FooFood` | `foofood-spa` | 5176 |
| `kix-food-app` | `KixFood` | `kixfood-spa` | 5177 |
| `bar-food-app` | `BarFood` | `barfood-spa` | 5178 |

Only `consumers` allows self-registration. User email, first name and last name are required; there is no phone field. Central invitations and `Admin` grants belong in `admins` only and never create a consumer. The six apps are scaffolded; protected UI journeys are separate roadmap issues.

## One email-realm issuer; two upstream sign-in choices

The inbox SPA always starts authorization at `/realms/emails`, with one callback (`/callback`). It can pass `kc_idp_hint=consumers` (default) or `kc_idp_hint=admins`. The realm reuses the upstream session, checks the upstream issuer, signature and `email_verified=true`, and issues **its own** access token for the inbox. The API never accepts consumer, admin or vendor tokens directly. No mailbox password, local registration, SMTP, or vendor login. Do not copy upstream tokens, credentials or admin roles into the mailbox token.

A brokered mailbox profile is keyed by the upstream provider and subject, not a mutable email. Distinct consumer/admin identities may have the same verified email and see mail addressed to it without becoming the same user. The broker controls identity attributes; mailbox users cannot edit their email or grant themselves access to another address. Keycloak’s `basic` client scope supplies the standard `sub` claim in access tokens. Each upstream broker client uses code + S256 PKCE, no API audience, and an exact server callback `/realms/emails/broker/{source}/endpoint`.

## Deployment inputs

`settings.example.json` contains only placeholders. `origins` requires two distinct HTTPS origins without a trailing slash; `callbacks` supplies the exact redirect for each of the six application clients above. `barfoodInstances` maps server-chosen instance names to vendor IDs. `--local` permits loopback HTTP. AppHost uses `Ports:<resource>` overrides, renders configuration for six [one-shot setup children](../../../docs/realm-setup.md), and starts `quay.io/keycloak/keycloak:26.8.2` with `start-dev` only locally. The broker uses public URLs for the browser and canonical issuer; inside the central container its own token, UserInfo and JWKS endpoints use `127.0.0.1:8080`. Outside local mode, both realms must be reachable at their configured origin over HTTPS. Never infer issuers from request headers. Durable storage/readiness is tracked in [#15](https://github.com/tebeco/ViberEat/issues/15).

BarFood machine authentication remains in its vendor realm. Each configured instance has a distinct confidential `barfood-instance-<instance>` client, the `barfood-checkout` audience and a server-mapped `CheckoutSystemVendorId`. Do not trust a caller-supplied vendor ID. Store all confidential client secrets outside settings/imports. `seeds.json` declares one central bootstrap Admin in `admins` and one vendor application Admin in each vendor realm with its existing username and recipient. Provision credentials at runtime, deliver first-use notifications through REST only, and force `UPDATE_PASSWORD` before access. No seed identity belongs in `emails`.
