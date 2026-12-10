using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace ViberEat.Keycloak.Setup;

/// <summary>Local, create-once realm bootstrap. Never replaces a realm, its users, or client secrets.</summary>
public sealed class RealmInstaller(HttpClient http)
{
    private const string Stamp = "vibereat.setup.sha256";

    public static Uri LoopbackOrigin(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || !uri.IsLoopback ||
            uri.Scheme is not ("http" or "https") || uri.UserInfo != "" || uri.AbsolutePath != "/" || uri.Query != "" || uri.Fragment != "")
            throw new InvalidDataException("Realm setup accepts only a local Keycloak origin.");
        return uri;
    }

    public async Task ApplyAsync(string source, string clientId, string secret, CancellationToken ct)
    {
        var desired = JsonNode.Parse(source)?.AsObject() ?? throw new InvalidDataException("Missing realm configuration.");
        var realm = (string?)desired["realm"];
        if (string.IsNullOrEmpty(realm) || realm.Equals("master", StringComparison.OrdinalIgnoreCase) || !realm.All(char.IsAsciiLetterOrDigit))
            throw new InvalidDataException("Invalid application realm name.");
        var stamp = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(desired.ToJsonString())));
        desired["attributes"]![Stamp] = stamp;
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials", ["client_id"] = clientId, ["client_secret"] = secret
        });
        using var login = await http.PostAsync("realms/master/protocol/openid-connect/token", form, ct);
        login.EnsureSuccessStatusCode();
        var token = (string?)(await ObjectAsync(login, ct))["access_token"] ?? throw new InvalidDataException("Missing Keycloak access token.");
        var path = $"admin/realms/{realm}";
        using (var probe = await Admin(HttpMethod.Get, path))
        {
            if (probe.StatusCode == HttpStatusCode.NotFound)
            {
                using var create = await Admin(HttpMethod.Post, "admin/realms", desired);
                // A concurrent first start may create it between GET and POST. Verify its identity below.
                if (create.StatusCode != HttpStatusCode.Conflict) create.EnsureSuccessStatusCode();
            }
            else probe.EnsureSuccessStatusCode();
        }
        using var check = await Admin(HttpMethod.Get, path);
        check.EnsureSuccessStatusCode();
        var actual = await ObjectAsync(check, ct);
        if ((string?)actual["attributes"]?[Stamp] != stamp || (string?)actual["realm"] != realm ||
            new[] { "enabled", "registrationAllowed", "duplicateEmailsAllowed", "loginWithEmailAllowed" }
                .Any(key => !JsonNode.DeepEquals(actual[key], desired[key])))
            throw new InvalidDataException($"{realm}: unmanaged realm, changed inputs or different login policy. Apply an explicit migration; refusing to overwrite the realm.");

        foreach (var client in desired["clients"]!.AsArray())
        {
            var id = (string)client!["clientId"]!;
            using var response = await Admin(HttpMethod.Get, $"{path}/clients?clientId={Uri.EscapeDataString(id)}");
            response.EnsureSuccessStatusCode();
            var matches = await response.Content.ReadFromJsonAsync<JsonArray>(ct);
            var live = matches?.SingleOrDefault(item => (string?)item?["clientId"] == id);
            static HashSet<string> Strings(JsonNode? n) => n?.AsArray().Select(x => (string)x!).ToHashSet(StringComparer.Ordinal) ?? [];
            if (live is null || (bool?)live["enabled"] != true || (bool?)live["publicClient"] != (bool?)client["publicClient"] ||
                !Strings(live["redirectUris"]).SetEquals(Strings(client["redirectUris"])) ||
                !Strings(live["webOrigins"]).SetEquals(Strings(client["webOrigins"])))
                throw new InvalidDataException($"{realm}: expected client {id} or its callback/origin policy is missing or changed.");
        }
        // No admin token is sent to the public OIDC endpoint, and redirects are disabled on the transport.
        using var discovery = await http.GetAsync($"realms/{realm}/.well-known/openid-configuration", ct);
        discovery.EnsureSuccessStatusCode();
        if ((string?)(await ObjectAsync(discovery, ct))["issuer"] != $"{http.BaseAddress!.GetLeftPart(UriPartial.Authority)}/realms/{realm}")
            throw new InvalidDataException($"{realm}: discovery published an unexpected issuer.");

        async Task<HttpResponseMessage> Admin(HttpMethod method, string uri, JsonNode? body = null)
        {
            using var req = new HttpRequestMessage(method, uri);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body is not null) req.Content = JsonContent.Create(body);
            return await http.SendAsync(req, ct);
        }
    }

    private static async Task<JsonObject> ObjectAsync(HttpResponseMessage response, CancellationToken ct) =>
        await response.Content.ReadFromJsonAsync<JsonObject>(ct) ?? throw new InvalidDataException("Empty Keycloak response.");
}
