namespace ViberEat.Keycloak.Configuration;

// Only the emails realm federates human logins. Its issuer, signing keys and API audience remain its own.
internal static class EmailBroker
{
    internal const string Realm = "emails", UpstreamClient = "vibereat-emails-broker", BrowserFlow = "Mailbox broker login";
    private const string FirstLogin = "Create isolated mailbox identity", Redirect = "Choose mailbox identity source";
    internal static readonly string[] Sources = ["consumers", "admins"];

    internal static object[] Providers(string origin, string backchannel) => Sources.Select(source =>
    {
        var issuer = $"{origin}/realms/{source}";
        var protocol = $"{backchannel}/realms/{source}/protocol/openid-connect";
        return new
        {
            alias = source, displayName = source == "admins" ? "Administrator" : "Consumer",
            providerId = "oidc", enabled = true, trustEmail = true, storeToken = false,
            firstBrokerLoginFlowAlias = FirstLogin,
            config = new Dictionary<string, string>
            {
                ["issuer"] = issuer, ["authorizationUrl"] = issuer + "/protocol/openid-connect/auth",
                ["tokenUrl"] = protocol + "/token", ["userInfoUrl"] = protocol + "/userinfo", ["jwksUrl"] = protocol + "/certs",
                ["clientId"] = UpstreamClient, ["pkceEnabled"] = "true", ["pkceMethod"] = "S256",
                ["validateSignature"] = "true", ["useJwksUrl"] = "true", ["defaultScope"] = "openid profile email",
                ["filteredByClaim"] = "true", ["claimFilterName"] = "email_verified", ["claimFilterValue"] = "true",
                ["syncMode"] = "FORCE"
            }
        };
    }).ToArray();

    internal static object[] Mappers() => Sources.Select(source => new
    {
        name = source + " subject", identityProviderAlias = source, identityProviderMapper = "oidc-username-idp-mapper",
        config = new { template = "${ALIAS}.${CLAIM.sub}", target = "LOCAL", syncMode = "INHERIT" }
    }).ToArray();

    internal static object[] RedirectConfig() => [new { alias = Redirect, config = new { defaultProvider = "consumers" } }];

    internal static object[] Flows() =>
    [
        Flow(BrowserFlow, Execution("auth-cookie", "ALTERNATIVE", 10), Execution("identity-provider-redirector", "ALTERNATIVE", 20, Redirect)),
        Flow(FirstLogin, Execution("idp-create-user-if-unique", "REQUIRED", 10))
    ];

    private static object Flow(string alias, params object[] executions) => new
    {
        alias, providerId = "basic-flow", topLevel = true, builtIn = false, authenticationExecutions = executions
    };

    private static object Execution(string authenticator, string requirement, int priority, string? config = null) => new
    {
        authenticator, requirement, priority, authenticatorFlow = false, userSetupAllowed = false, authenticatorConfig = config
    };
}
