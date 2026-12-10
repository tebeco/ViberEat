using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ViberEat.Keycloak.Configuration;

public static class RealmRenderer
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static string UserProfile(bool brokered) => JsonSerializer.Serialize(new
    {
        attributes = new[]
        {
            ProfileField("username", brokered, new()
            {
                ["length"] = new { min = 3, max = 255 },
                ["username-prohibited-characters"] = new { },
                ["up-username-not-idn-homograph"] = new { }
            }),
            ProfileField("email", brokered, new() { ["email"] = new { }, ["length"] = new { max = 255 } }),
            ProfileField("firstName", brokered, PersonNameRules()),
            ProfileField("lastName", brokered, PersonNameRules())
        },
    });

    public static void Render(Stream input, string outputDirectory, bool local = false, string? centralBackchannelOrigin = null)
    {
        using var config = typeof(RealmRenderer).Assembly
            .GetManifestResourceStream("ViberEat.Keycloak.Configuration.realm-imports.json")!;
        var templates = JsonSerializer.Deserialize<Dictionary<string, RealmTemplate[]>>(config, Json)!;
        var settings = RealmSettings.Parse(input);
        RealmSettings.RequireKeys(settings.Origins, templates.Keys, "origins");
        RealmSettings.RequireKeys(settings.Callbacks,
            templates.Values.SelectMany(group => group).Select(realm => realm.Browser.ClientId), "callbacks");

        var origins = settings.Origins.Values.Select(value => RealmSettings.ValidateUrl(value, local, origin: true))
            .Select(uri => (uri.Scheme, Host: uri.IdnHost.TrimEnd('.'), uri.Port));
        if (origins.Distinct().Count() != templates.Count)
            throw new InvalidDataException("Provide two distinct public Keycloak origins.");

        if (centralBackchannelOrigin is not null)
            RealmSettings.ValidateUrl(centralBackchannelOrigin, local, origin: true);

        foreach (var (instance, vendorId) in settings.BarFoodInstances)
        {
            if (!Regex.IsMatch(instance, @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.CultureInvariant))
                throw new InvalidDataException("Invalid BarFood instance name.");
            if (string.IsNullOrWhiteSpace(vendorId) || vendorId != vendorId.Trim() || vendorId.Any(char.IsControl))
                throw new InvalidDataException("CheckoutSystemVendorId must be a nonempty string without surrounding whitespace or control characters.");
        }

        var realms = new Dictionary<string, object>();
        var trust = new List<TrustEntry>();
        foreach (var (service, group) in templates)
        {
            foreach (var template in group)
            {
                var origin = settings.Origins[service];
                var realm = BuildRealm(template, origin, centralBackchannelOrigin ?? origin, settings, local, trust);
                realms.Add(Path.Combine(service, $"{template.Realm}-realm.json"), realm);
            }
        }

        var output = Path.TrimEndingDirectorySeparator(Path.GetFullPath(outputDirectory));
        if (Path.Exists(output))
            throw new IOException("The output directory must be new.");
        var parent = Path.GetDirectoryName(output)!;
        if (!Directory.Exists(parent))
            throw new DirectoryNotFoundException("The output parent directory must exist.");

        var staging = Directory.CreateDirectory(Path.Combine(parent, $".render-realms-{Guid.NewGuid():N}"));
        try
        {
            foreach (var (path, realm) in realms)
                WriteJson(Path.Combine(staging.FullName, path), realm);
            WriteJson(Path.Combine(staging.FullName, "token-trust.json"), trust);
            Directory.Move(staging.FullName, output);
        }
        finally
        {
            if (staging.Exists)
                staging.Delete(recursive: true);
        }
    }

    private static void WriteJson(string path, object value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(value, Json) + "\n");
    }

    private static object BuildRealm(RealmTemplate template, string origin, string backchannel, RealmSettings settings,
        bool local, List<TrustEntry> trust)
    {
        var issuer = $"{origin}/realms/{template.Realm}";
        var browserId = template.Browser.ClientId;
        var audience = template.Browser.Audience ?? browserId;
        var isMailbox = template.Realm == EmailBroker.Realm;
        var callback = settings.Callbacks[browserId];
        var callbackUri = RealmSettings.ValidateUrl(callback, local, origin: false);
        var browser = new Client(browserId)
        {
            PublicClient = template.Browser.PublicClient,
            ClientAuthenticatorType = template.Browser.PublicClient ? null : "client-secret",
            StandardFlowEnabled = true,
            RedirectUris = [callback],
            WebOrigins = template.Browser.PublicClient ? [callbackUri.GetLeftPart(UriPartial.Authority)] : [],
            DefaultClientScopes = ["basic", "profile", "email"],
            Attributes = new() { ["pkce.code.challenge.method"] = "S256" },
            ProtocolMappers = [Audience(audience)]
        };
        var clients = new List<Client> { browser };
        trust.Add(new(issuer, audience, [browserId]));
        if (audience != browserId)
            clients.Add(new(audience) { BearerOnly = true });

        // Broker callbacks return to Keycloak itself, not to the mailbox SPA. These clients get no app API audience.
        if (EmailBroker.Sources.Contains(template.Realm))
            clients.Add(new(EmailBroker.UpstreamClient)
            {
                PublicClient = true, StandardFlowEnabled = true,
                RedirectUris = [$"{origin}/realms/{EmailBroker.Realm}/broker/{template.Realm}/endpoint"],
                DefaultClientScopes = ["basic", "profile", "email"],
                Attributes = new() { ["pkce.code.challenge.method"] = "S256" }
            });

        if (template.AdminRole)
        {
            browser.ProtocolMappers.Add(new("Application realm roles", "oidc-usermodel-realm-role-mapper", new()
            {
                ["claim.name"] = "realm_access.roles",
                ["multivalued"] = "true",
                ["jsonType.label"] = "String",
                ["access.token.claim"] = "true",
                ["id.token.claim"] = "false"
            }));
        }

        if (template.Realm == "BarFood")
            AddCheckoutClients(settings.BarFoodInstances, issuer, clients, trust);

        return new
        {
            realm = template.Realm,
            enabled = true,
            sslRequired = local ? "external" : "all",
            template.RegistrationAllowed,
            duplicateEmailsAllowed = isMailbox, // Distinct upstream subjects may legitimately have the same inbox address.
            loginWithEmailAllowed = !isMailbox,
            resetPasswordAllowed = false,
            identityProviders = isMailbox ? EmailBroker.Providers(origin, backchannel) : null,
            identityProviderMappers = isMailbox ? EmailBroker.Mappers() : null,
            browserFlow = isMailbox ? EmailBroker.BrowserFlow : null,
            authenticationFlows = isMailbox ? EmailBroker.Flows() : null,
            authenticatorConfig = isMailbox ? EmailBroker.RedirectConfig() : null,
            attributes = new { frontendUrl = origin },
            components = new Dictionary<string, object>
            {
                ["org.keycloak.userprofile.UserProfileProvider"] = new[]
                {
                    new
                    {
                        name = "declarative-user-profile",
                        providerId = "declarative-user-profile",
                        config = new Dictionary<string, string[]> { ["kc.user.profile.config"] = [UserProfile(isMailbox)] }
                    }
                }
            },
            requiredActions = new[]
            {
                new { alias = "UPDATE_PASSWORD", name = "Update Password", providerId = "UPDATE_PASSWORD",
                    enabled = true, defaultAction = false, priority = 30 }
            },
            clients,
            roles = template.AdminRole ? new { realm = new[] { new { name = "Admin", composite = false } } } : null,
            scopeMappings = template.AdminRole ? new[] { new { client = browserId, roles = new[] { "Admin" } } } : null
        };
    }

    private static void AddCheckoutClients(Dictionary<string, string> instances, string issuer,
        List<Client> clients, List<TrustEntry> trust)
    {
        const string audience = "barfood-checkout";
        const string claim = "CheckoutSystemVendorId";
        clients.Add(new(audience) { BearerOnly = true });
        foreach (var (instance, vendorId) in instances)
        {
            var clientId = $"barfood-instance-{instance}";
            clients.Add(new(clientId)
            {
                ServiceAccountsEnabled = true,
                ClientAuthenticatorType = "client-secret",
                ProtocolMappers = [Audience(audience), new("Checkout system vendor ID", "oidc-hardcoded-claim-mapper", new()
                {
                    ["claim.name"] = claim,
                    ["claim.value"] = vendorId,
                    ["jsonType.label"] = "String",
                    ["access.token.claim"] = "true",
                    ["id.token.claim"] = "false"
                })]
            });
            trust.Add(new(issuer, audience, [clientId], new() { [claim] = vendorId }));
        }
    }

    private static Mapper Audience(string audience) => new($"Audience {audience}", "oidc-audience-mapper", new()
    {
        ["included.client.audience"] = audience,
        ["access.token.claim"] = "true",
        ["id.token.claim"] = "false"
    });

    private static object ProfileField(string name, bool brokered, Dictionary<string, object> validations) => new
    {
        name,
        required = name == "username" ? (object)new { } : new { roles = new[] { "user" } },
        permissions = new { view = new[] { "admin", "user" }, edit = brokered ? new[] { "admin" } : ["admin", "user"] },
        validations
    };

    private static Dictionary<string, object> PersonNameRules() => new()
    {
        ["length"] = new { max = 255 },
        ["person-name-prohibited-characters"] = new { }
    };

    private sealed record RealmTemplate(string Realm, bool RegistrationAllowed, BrowserTemplate Browser,
        bool AdminRole);
    private sealed record BrowserTemplate(string ClientId, bool PublicClient, string? Audience);
    private sealed record TrustEntry(string Issuer, string Audience, string[] AuthorizedParties,
        Dictionary<string, string>? RequiredClaims = null);
    private sealed record Mapper(string Name, string ProtocolMapper, Dictionary<string, string> Config)
    {
        public string Protocol => "openid-connect";
    }

    private sealed record Client(string ClientId)
    {
        public bool Enabled => true;
        public string Protocol => "openid-connect";
        public bool ImplicitFlowEnabled => false;
        public bool DirectAccessGrantsEnabled => false;
        public bool FullScopeAllowed => false;
        public bool PublicClient { get; init; }
        public bool StandardFlowEnabled { get; init; }
        public bool ServiceAccountsEnabled { get; init; }
        public bool? BearerOnly { get; init; }
        public string? ClientAuthenticatorType { get; init; }
        public string[] RedirectUris { get; init; } = [];
        public string[] WebOrigins { get; init; } = [];
        public string[] DefaultClientScopes { get; init; } = [];
        public string[] OptionalClientScopes => [];
        public Dictionary<string, string>? Attributes { get; init; }
        public List<Mapper> ProtocolMappers { get; init; } = [];
    }
}
