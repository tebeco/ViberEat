using System.Text.Json;
using System.Text.Json.Nodes;
using ViberEat.Keycloak.Configuration;

namespace ViberEat.Keycloak.Configuration.Tests;

public sealed class RealmRendererTests : IDisposable
{
    private readonly DirectoryInfo temporary = Directory.CreateTempSubdirectory("identity-tests-");
    private readonly JsonObject settings = JsonNode.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "settings.example.json")))!.AsObject();

    private string Output => Path.Combine(temporary.FullName, "rendered");

    [Fact]
    public void RendersTwoServersSixIsolatedRealmsAndOnlyTheIntendedApplicationAudience()
    {
        Render();
        var expected = new[]
        {
            ("ViberEatAuthority", "consumers", "viber-consumer", "viber-consumer"),
            ("ViberEatAuthority", "admins", "viber-admin", "viber-admin"),
            ("ViberEatAuthority", "emails", "vibereat-emails-web", "vibereat-emails"),
            ("CheckoutSystemAuthority", "FooFood", "foofood-spa", "foofood-spa"),
            ("CheckoutSystemAuthority", "KixFood", "kixfood-spa", "kixfood-spa"),
            ("CheckoutSystemAuthority", "BarFood", "barfood-spa", "barfood-spa")
        };
        Assert.Equal(expected.Select(row => Path.Combine(row.Item1, row.Item2 + "-realm.json")).Append("token-trust.json").Order(),
            Directory.GetFiles(Output, "*.json", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(Output, file)).Order());
        var trust = Read("token-trust.json").EnumerateArray().ToArray();
        Assert.Equal(8, trust.Length);
        foreach (var (service, name, id, audience) in expected)
        {
            var realm = Read(service, name + "-realm.json");
            var origin = settings["origins"]![service]!.GetValue<string>();
            Assert.Equal(name, realm.GetProperty("realm").GetString());
            Assert.Equal(origin, realm.GetProperty("attributes").GetProperty("frontendUrl").GetString());
            Assert.Equal("all", realm.GetProperty("sslRequired").GetString());
            Assert.Equal(name == "consumers", realm.GetProperty("registrationAllowed").GetBoolean());
            Assert.Equal(name is not ("consumers" or "emails"), realm.TryGetProperty("roles", out _));
            var clients = realm.GetProperty("clients").EnumerateArray().ToArray();
            var browser = Assert.Single(clients, client => ClientId(client) == id);
            Assert.Equal(name != "admins", browser.GetProperty("publicClient").GetBoolean());
            Assert.True(browser.GetProperty("standardFlowEnabled").GetBoolean());
            Assert.False(browser.GetProperty("serviceAccountsEnabled").GetBoolean());
            Assert.Equal("S256", browser.GetProperty("attributes").GetProperty("pkce.code.challenge.method").GetString());
            Assert.Equal(settings["callbacks"]![id]!.GetValue<string>(), Assert.Single(browser.GetProperty("redirectUris").EnumerateArray()).GetString());
            Assert.Equal(new[] { "basic", "profile", "email" }, browser.GetProperty("defaultClientScopes").EnumerateArray().Select(scope => scope.GetString()));
            foreach (var client in clients)
                foreach (var property in new[] {"directAccessGrantsEnabled", "implicitFlowEnabled", "fullScopeAllowed"})
                    Assert.False(client.GetProperty(property).GetBoolean());
            var rule = Assert.Single(trust, entry => entry.GetProperty("audience").GetString() == audience);
            Assert.Equal(id, AuthorizedParty(rule));
            Assert.Equal($"{origin}/realms/{name}", rule.GetProperty("issuer").GetString());
            Assert.Equal(audience, Assert.Single(browser.GetProperty("protocolMappers").EnumerateArray(), mapper =>
                mapper.GetProperty("protocolMapper").GetString() == "oidc-audience-mapper").GetProperty("config").GetProperty("included.client.audience").GetString());
            if (name == "emails")
                Assert.True(Assert.Single(clients, c => ClientId(c) == audience).GetProperty("bearerOnly").GetBoolean());
            else
                Assert.DoesNotContain(clients, c => ClientId(c) is "vibereat-emails" or "vibereat-emails-web");
        }
        Assert.DoesNotContain(trust, rule => AuthorizedParty(rule) == "vibereat-emails-broker");
    }

    [Theory]
    [InlineData("consumers")]
    [InlineData("admins")]
    public void EmailsBrokersOnlyVerifiedUpstreamSubjectsUsingPkceAndACanonicalIssuer(string source)
    {
        const string internalOrigin = "http://127.0.0.1:8080";
        using var input = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(settings));
        RealmRenderer.Render(input, Output, local: true, centralBackchannelOrigin: internalOrigin);
        var origin = settings["origins"]!["ViberEatAuthority"]!.GetValue<string>();
        var mailbox = Read("ViberEatAuthority", "emails-realm.json");
        Assert.Equal(new[] { "admins", "consumers" }, mailbox.GetProperty("identityProviders").EnumerateArray().Select(x => x.GetProperty("alias").GetString()).Order());
        var provider = Assert.Single(mailbox.GetProperty("identityProviders").EnumerateArray(), idp => idp.GetProperty("alias").GetString() == source);
        var config = provider.GetProperty("config");
        Assert.False(provider.GetProperty("storeToken").GetBoolean());
        Assert.True(provider.GetProperty("trustEmail").GetBoolean());
        Assert.Equal(origin + "/realms/" + source, config.GetProperty("issuer").GetString());
        Assert.Equal(origin + $"/realms/{source}/protocol/openid-connect/auth", config.GetProperty("authorizationUrl").GetString());
        Assert.Equal(internalOrigin + $"/realms/{source}/protocol/openid-connect/token", config.GetProperty("tokenUrl").GetString());
        Assert.Equal(internalOrigin + $"/realms/{source}/protocol/openid-connect/certs", config.GetProperty("jwksUrl").GetString());
        foreach (var flag in new[] { "pkceEnabled", "validateSignature", "useJwksUrl", "filteredByClaim" })
            Assert.Equal("true", config.GetProperty(flag).GetString());
        Assert.Equal("S256", config.GetProperty("pkceMethod").GetString());
        Assert.Equal("email_verified", config.GetProperty("claimFilterName").GetString());
        Assert.Equal("true", config.GetProperty("claimFilterValue").GetString());
        var upstream = Read("ViberEatAuthority", source + "-realm.json");
        var broker = Assert.Single(upstream.GetProperty("clients").EnumerateArray(), c => ClientId(c) == config.GetProperty("clientId").GetString());
        Assert.True(broker.GetProperty("publicClient").GetBoolean());
        Assert.Equal("S256", broker.GetProperty("attributes").GetProperty("pkce.code.challenge.method").GetString());
        Assert.Equal(origin + $"/realms/emails/broker/{source}/endpoint", Assert.Single(broker.GetProperty("redirectUris").EnumerateArray()).GetString());
        Assert.Empty(broker.GetProperty("protocolMappers").EnumerateArray());
        Assert.Contains("basic", broker.GetProperty("defaultClientScopes").EnumerateArray().Select(scope => scope.GetString()));
        Assert.False(upstream.TryGetProperty("identityProviders", out _));
    }

    [Fact]
    public void BrokerDoesNotLinkByEmailOfferALocalPasswordOrAllowUserEditedAddresses()
    {
        Render();
        var realm = Read("ViberEatAuthority", "emails-realm.json");
        Assert.True(realm.GetProperty("duplicateEmailsAllowed").GetBoolean());
        Assert.False(realm.GetProperty("loginWithEmailAllowed").GetBoolean());
        Assert.False(realm.GetProperty("resetPasswordAllowed").GetBoolean());
        var mappers = realm.GetProperty("identityProviderMappers").EnumerateArray().ToArray();
        Assert.Equal(2, mappers.Length);
        Assert.All(mappers, m => Assert.Equal("${ALIAS}.${CLAIM.sub}", m.GetProperty("config").GetProperty("template").GetString()));
        var flows = realm.GetProperty("authenticationFlows").EnumerateArray().ToArray();
        var browser = Assert.Single(flows, f => f.GetProperty("alias").GetString() == realm.GetProperty("browserFlow").GetString());
        Assert.Equal(new[] { "auth-cookie", "identity-provider-redirector" }, browser.GetProperty("authenticationExecutions").EnumerateArray().Select(e => e.GetProperty("authenticator").GetString()));
        var first = realm.GetProperty("identityProviders")[0].GetProperty("firstBrokerLoginFlowAlias").GetString();
        Assert.Equal("idp-create-user-if-unique", Assert.Single(Assert.Single(flows, f => f.GetProperty("alias").GetString() == first).GetProperty("authenticationExecutions").EnumerateArray()).GetProperty("authenticator").GetString());
        var provider = realm.GetProperty("components").GetProperty("org.keycloak.userprofile.UserProfileProvider")[0];
        using var profile = JsonDocument.Parse(provider.GetProperty("config").GetProperty("kc.user.profile.config")[0].GetString()!);
        Assert.All(profile.RootElement.GetProperty("attributes").EnumerateArray(), field =>
            Assert.Equal("admin", Assert.Single(field.GetProperty("permissions").GetProperty("edit").EnumerateArray()).GetString()));
    }

    [Fact]
    public void CheckoutClientsHaveOnlyTheirOwnVendorMappingAndCheckoutAudience()
    {
        Render();
        var issuer = settings["origins"]!["CheckoutSystemAuthority"]!.GetValue<string>() + "/realms/BarFood";
        var clients = Read("CheckoutSystemAuthority", "BarFood-realm.json").GetProperty("clients").EnumerateArray().ToArray();
        Assert.True(Assert.Single(clients, client => ClientId(client) == "barfood-checkout").GetProperty("bearerOnly").GetBoolean());
        var rules = Read("token-trust.json").EnumerateArray().Where(
            rule => rule.GetProperty("audience").GetString() == "barfood-checkout").ToArray();
        Assert.Equal(2, rules.Length);
        foreach (var (instance, vendorId) in settings["barfoodInstances"]!.AsObject())
        {
            var id = $"barfood-instance-{instance}";
            var client = Assert.Single(clients, item => ClientId(item) == id);
            Assert.True(client.GetProperty("serviceAccountsEnabled").GetBoolean());
            Assert.False(client.GetProperty("standardFlowEnabled").GetBoolean());
            Assert.False(client.GetProperty("publicClient").GetBoolean());
            Assert.Empty(client.GetProperty("defaultClientScopes").EnumerateArray());
            Assert.Empty(client.GetProperty("redirectUris").EnumerateArray());
            var mappers = client.GetProperty("protocolMappers").EnumerateArray().Select(item => item.GetProperty("config")).ToArray();
            Assert.Equal(2, mappers.Length);
            Assert.Equal("barfood-checkout", mappers[0].GetProperty("included.client.audience").GetString());
            Assert.Equal("CheckoutSystemVendorId", mappers[1].GetProperty("claim.name").GetString());
            Assert.Equal(vendorId!.GetValue<string>(), mappers[1].GetProperty("claim.value").GetString());
            var rule = Assert.Single(rules, item => AuthorizedParty(item) == id);
            Assert.Equal(issuer, rule.GetProperty("issuer").GetString());
            Assert.Equal(vendorId.GetValue<string>(), rule.GetProperty("requiredClaims")
                .GetProperty("CheckoutSystemVendorId").GetString());
        }
    }

    [Fact]
    public void PreservesForcedFirstUseAndKeepsCredentialsAndSmtpOutOfImports()
    {
        Render();
        using var seeds = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "seeds.json")));
        var entries = seeds.RootElement.EnumerateArray().ToArray();
        Assert.Equal(4, entries.Length);
        Assert.Equal(1, Assert.Single(entries, seed => seed.GetProperty("realm").GetString() == "admins")
            .GetProperty("count").GetInt32());
        foreach (var name in new[] { "FooFood", "KixFood", "BarFood" })
        {
            var seed = Assert.Single(entries, item => item.GetProperty("realm").GetString() == name);
            Assert.Equal(name.ToLowerInvariant() + "-admin", seed.GetProperty("username").GetString());
            Assert.Equal($"admin@{name.ToLowerInvariant()}.com", seed.GetProperty("email").GetString());
        }

        Assert.All(entries, seed =>
        {
            Assert.Equal("Admin", Assert.Single(seed.GetProperty("realmRoles").EnumerateArray()).GetString());
            Assert.Equal("UPDATE_PASSWORD", Assert.Single(seed.GetProperty("requiredActions").EnumerateArray()).GetString());
            AssertNoCredentials(seed);
        });

        foreach (var path in Directory.GetFiles(Output, "*-realm.json", SearchOption.AllDirectories))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var realm = document.RootElement;
            AssertNoCredentials(realm);
            Assert.False(realm.TryGetProperty("users", out _));
            var action = Assert.Single(realm.GetProperty("requiredActions").EnumerateArray());
            Assert.Equal("UPDATE_PASSWORD", action.GetProperty("alias").GetString());
            Assert.True(action.GetProperty("enabled").GetBoolean());
            Assert.False(action.GetProperty("defaultAction").GetBoolean());

            var provider = Assert.Single(realm.GetProperty("components")
                .GetProperty("org.keycloak.userprofile.UserProfileProvider").EnumerateArray());
            using var profile = JsonDocument.Parse(provider.GetProperty("config").GetProperty("kc.user.profile.config")[0].GetString()!);
            Assert.False(profile.RootElement.TryGetProperty("unmanagedAttributePolicy", out _)); // Absent disables unmanaged attributes in Keycloak 26.
            var fields = profile.RootElement.GetProperty("attributes").EnumerateArray().ToArray();
            Assert.Equal(new[] { "username", "email", "firstName", "lastName" },
                fields.Select(field => field.GetProperty("name").GetString()));
            Assert.All(fields.Skip(1), field => Assert.Equal("user",
                Assert.Single(field.GetProperty("required").GetProperty("roles").EnumerateArray()).GetString()));
        }
    }

    [Theory]
    [InlineData("*")]
    [InlineData("https://*.example.test/callback")]
    [InlineData("https://example.test/*")]
    [InlineData("https://example.test/callback?next=/")]
    [InlineData("https://example.test/callback#")]
    [InlineData("https://user@example.test/callback")]
    [InlineData("https://example.test/%2a")]
    [InlineData("https://example.test/../callback")]
    [InlineData("https://example.test")]
    [InlineData("https://example.test:/callback")]
    [InlineData("https://example.test:0/callback")]
    [InlineData("http://example.test/callback")]
    [InlineData("http://localhost:3000/callback")]
    public void RejectsInvalidCallbacks(string callback)
    {
        settings["callbacks"]!["viber-admin"] = callback;
        Assert.Throws<InvalidDataException>(() => Render());
        Assert.False(Path.Exists(Output));
    }

    [Theory]
    [InlineData("extra", "{}")]
    [InlineData("origins", "{}")]
    [InlineData("callbacks", "{}")]
    [InlineData("barfoodInstances", "[]")]
    [InlineData("barfoodInstances", """{"one":42}""")]
    [InlineData("barfoodInstances", """{"one":""}""")]
    [InlineData("barfoodInstances", """{"one":" padded "}""")]
    [InlineData("barfoodInstances", """{"*":"value"}""")]
    public void RejectsInvalidSettings(string property, string json)
    {
        settings[property] = JsonNode.Parse(json);
        Assert.Throws<InvalidDataException>(() => Render());
        Assert.False(Path.Exists(Output));
    }

    [Fact]
    public void RejectsDuplicateSettingsKeys()
    {
        using var input = new MemoryStream("""{"origins":{},"origins":{}}"""u8.ToArray());
        Assert.Throws<InvalidDataException>(() => RealmRenderer.Render(input, Output));
        Assert.False(Path.Exists(Output));
    }

    [Fact]
    public void RejectsEquivalentOrigins()
    {
        settings["origins"]!["CheckoutSystemAuthority"] = "https://VIBEREAT-AUTHORITY.example.test.:443";
        Assert.Throws<InvalidDataException>(() => Render());
    }

    [Fact]
    public void AllowsLocalLoopbackAndEmptyInstancesAndPreservesExistingOutput()
    {
        settings["origins"]!["CheckoutSystemAuthority"] = "http://[::1]:8002";
        settings["callbacks"]!["barfood-spa"] = "http://localhost:3000/callback";
        settings["barfoodInstances"] = new JsonObject();
        Render(local: true);

        var realm = Read("CheckoutSystemAuthority", "BarFood-realm.json");
        Assert.Equal("external", realm.GetProperty("sslRequired").GetString());
        Assert.Equal(2, realm.GetProperty("clients").GetArrayLength());
        Assert.Equal(6, Read("token-trust.json").GetArrayLength());
        Assert.Throws<IOException>(() => Render(local: true));
        Assert.Single(Directory.GetDirectories(temporary.FullName));

        settings["callbacks"]!["barfood-spa"] = "http://example.test/callback";
        Assert.Throws<InvalidDataException>(() => Render(local: true));
    }

    private static void AssertNoCredentials(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                Assert.DoesNotContain(property.Name.ToLowerInvariant(),
                    new[] { "secret", "credentials", "password", "smtpserver", "clientsecret", "clientroles" });
                AssertNoCredentials(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
                AssertNoCredentials(item);
        }
    }

    private static string? ClientId(JsonElement client) => client.GetProperty("clientId").GetString();

    private static string? AuthorizedParty(JsonElement rule) =>
        Assert.Single(rule.GetProperty("authorizedParties").EnumerateArray()).GetString();

    private JsonElement Read(params string[] path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine([Output, .. path])));
        return document.RootElement.Clone();
    }

    private void Render(bool local = false)
    {
        using var input = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(settings));
        RealmRenderer.Render(input, Output, local);
    }

    public void Dispose() => temporary.Delete(recursive: true);
}
