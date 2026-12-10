# Repository layout

Each .NET component owns its source and test projects. For an API or Azure Function:

```text
Foo/
├── src/
│   ├── Foo.Api/Foo.Api.csproj
│   └── Foo.Api.Dtos/Foo.Api.Dtos.csproj
└── test/
    └── Foo.Api.Tests/Foo.Api.Tests.csproj
```

AppHost, configuration and tooling projects follow the same layout without an artificial `.Dtos` project. Add tests as behavior is implemented, not as empty placeholders. Put contract tests and their canonical JSON fixtures in the owning test project (`Contracts/` and `Fixtures/`). Other suites may link a fixture rather than duplicating it. .NET consumers use `ProjectReference` to the owning `.Dtos.csproj`, not the service or its fixtures. ASP.NET Core generates the HTTP OpenAPI document from the mapped endpoints and their DTOs. Service Bus and Event Hubs producers and consumers share the message DTOs directly. Test representative JSON against those types; do not keep a parallel schema or endpoint catalog. There is no repository-wide `contracts/`, `src/` or `test/` directory.

Each Vite frontend is a top-level npm app with the standard `create-vite --template react-ts` inner layout, including `src/`, `public/`, TypeScript configs and `vite.config.ts`; no `.esproj` wrapper. `vibereat-admin-app` is a separate Next.js app. The Aspire config and `ViberEat.slnx` stay at the root, along with the shared .NET SDK, packages, test configuration and tool manifest.

## Frontends and identity

| Top-level npm app | Framework | Sign-in authority (realm) |
| --- | --- | --- |
| `vibereat-app` | Vite React/TS | `ViberEatAuthority` (`consumers`) |
| `vibereat-emails-app` | Vite React/TS | `ViberEatAuthority` (`emails`; inbox audience only) |
| `vibereat-admin-app` | Next.js | `ViberEatAuthority` (`admins`) |
| `foo-food-app` | Vite React/TS | `CheckoutSystemAuthority` (`FooFood`) |
| `bar-food-app` | Vite React/TS | `CheckoutSystemAuthority` (`BarFood`) |
| `kix-food-app` | Vite React/TS | `CheckoutSystemAuthority` (`KixFood`) |

All six shells are solution folders and Aspire resources; the dedicated UI issues implement sign-in and protected features. The three vendor apps share one Keycloak process, never an issuer. Vendor admin usernames are distinct from npm app names.

## API hosts and databases

Each API is an ASP.NET Core `dotnet new web` project targeting `net11.0`. Its component owns `<Name>.Api`, `<Name>.Api.Dtos`, and `<Name>.Api.Tests`. All nine web hosts and their tests are in `ViberEat.slnx`. `ViberEat.ServiceDefaults` contains the shared health, persistence, OpenAPI and Aspire telemetry wiring. See the [startup guide](../README.md) for running them locally.
