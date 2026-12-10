using System.Text.Json;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;
using ViberEat.Keycloak.Configuration;

internal static class LocalAuthorities
{
    // Stable loopback addresses keep the issuer and exact PKCE callbacks identical for the browser and Keycloak.
    // Ports can be overridden with Ports__<resource> in local configuration.
    internal static void Add(IDistributedApplicationBuilder builder, IResourceBuilder<PostgresServerResource> postgres, params IResourceBuilder<ExecutableResource>[] frontends)
    {
        if (!builder.ExecutionContext.IsRunMode)
            return; // Local start-dev containers are not a production deployment configuration.

        const string central = "ViberEatAuthority", vendors = "CheckoutSystemAuthority";
        var defaults = new Dictionary<string, int>
        {
            [central] = 8511, [vendors] = 8513,
            ["vibereat-app"] = 5173, ["vibereat-emails-app"] = 5174, ["vibereat-admin-app"] = 5175,
            ["foo-food-app"] = 5176, ["kix-food-app"] = 5177, ["bar-food-app"] = 5178
        };
        var ports = defaults.ToDictionary(p => p.Key, p => builder.Configuration.GetValue($"Ports:{p.Key}", p.Value));
        if (ports.Values.Any(p => p is < 1 or > 65535) || ports.Values.Distinct().Count() != ports.Count)
            throw new InvalidOperationException("Configure distinct valid ports for the six frontends and two authorities.");
        string Origin(string name) => $"http://localhost:{ports[name]}";
        string[] names = [central, vendors];
        var callbacks = new Dictionary<string, string>
        {
            ["viber-consumer"] = Origin("vibereat-app") + "/callback",
            ["viber-admin"] = Origin("vibereat-admin-app") + "/callback",
            ["vibereat-emails-web"] = Origin("vibereat-emails-app") + "/callback",
            ["foofood-spa"] = Origin("foo-food-app") + "/callback",
            ["kixfood-spa"] = Origin("kix-food-app") + "/callback",
            ["barfood-spa"] = Origin("bar-food-app") + "/callback"
        };
        using var settings = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new
        {
            origins = names.ToDictionary(n => n, Origin), callbacks,
            barfoodInstances = new Dictionary<string, string>()
        }));
        var root = Directory.CreateTempSubdirectory("vibereat-keycloak-");
        var imports = Path.Combine(root.FullName, "imports");
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { root.Delete(true); } catch (IOException) { } };
        RealmRenderer.Render(settings, imports, local: true, centralBackchannelOrigin: "http://127.0.0.1:8080");

        foreach (var name in names)
        {
            var database = postgres.AddDatabase(name + "-db", name == central ? "vibereat_authority" : "checkout_authority");
            builder.AddContainer(name, "quay.io/keycloak/keycloak", "26.8.2")
                .WithArgs("start-dev", "--import-realm")
                .WithEnvironment("KC_DB", "postgres")
                .WithEnvironment("KC_DB_URL", database.Resource.JdbcConnectionString)
                .WithEnvironment("KC_DB_USERNAME", postgres.Resource.UserNameReference)
                .WithEnvironment("KC_DB_PASSWORD", postgres.Resource.PasswordParameter)
                .WaitFor(database)
                .WithHttpEndpoint(port: ports[name], targetPort: 8080, name: "http")
                .WithEnvironment("KC_HOSTNAME", Origin(name))
                .WithBindMount(Path.Combine(imports, name), "/opt/keycloak/data/import", isReadOnly: true);
        }

        string Issuer(string service, string realm) => $"{Origin(service)}/realms/{realm}";
        foreach (var app in frontends)
        {
            var name = app.Resource.Name;
            app.WithEndpoint("http", endpoint => endpoint.Port = ports[name]);
            switch (name)
            {
                case "vibereat-admin-app":
                    app.WithEnvironment("OIDC_ISSUER", Issuer(central, "admins")).WithEnvironment("OIDC_CLIENT_ID", "viber-admin");
                    break;
                default:
                    var (service, realm, client) = name switch
                    {
                        "vibereat-app" => (central, "consumers", "viber-consumer"),
                        "vibereat-emails-app" => (central, "emails", "vibereat-emails-web"),
                        "foo-food-app" => (vendors, "FooFood", "foofood-spa"),
                        "kix-food-app" => (vendors, "KixFood", "kixfood-spa"),
                        "bar-food-app" => (vendors, "BarFood", "barfood-spa"),
                        _ => throw new InvalidOperationException($"Unknown frontend: {name}")
                    };
                    app.WithEnvironment("VITE_OIDC_ISSUER", Issuer(service, realm)).WithEnvironment("VITE_OIDC_CLIENT_ID", client);
                    break;
            }
        }
    }
}
