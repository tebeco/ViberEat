using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ViberEat.Keycloak.Setup;

public sealed class RealmInstallerTests
{
    private const string Source = """{"realm":"consumers","enabled":true,"attributes":{},"registrationAllowed":true,"duplicateEmailsAllowed":false,"loginWithEmailAllowed":true,"clients":[{"clientId":"browser","publicClient":true,"enabled":true,"redirectUris":["http://localhost/cb"],"webOrigins":[]}]}""";

    [Theory]
    [InlineData("https://other.example.test")]
    [InlineData("http://localhost:8211/admin")]
    [InlineData("http://user@localhost")]
    public void RefusesNonLocalOrNonOriginConfiguration(string origin) => Assert.Throws<InvalidDataException>(() => RealmInstaller.LoopbackOrigin(origin));

    [Fact]
    public async Task FirstRunCreatesSecondVerifiesWithoutAnyAdditionalWrite()
    {
        using var fake = new Keycloak(); using var http = Client(fake);
        var installer = new RealmInstaller(http);
        for (var n = 0; n < 2; n++) await installer.ApplyAsync(Source, "setup", "test-only", TestContext.Current.CancellationToken);
        Assert.Equal(1, fake.Writes); Assert.Equal(2, fake.Discoveries);
    }

    [Theory]
    [InlineData("unmanaged")]
    [InlineData("changed-input")]
    [InlineData("policy")]
    [InlineData("redirect")]
    [InlineData("issuer")]
    public async Task NeverOverwritesOrSignalsReadyOnAnUnexpectedRealm(string difference)
    {
        using var fake = new Keycloak(); using var http = Client(fake); var installer = new RealmInstaller(http);
        var ct = TestContext.Current.CancellationToken;
        await installer.ApplyAsync(Source, "setup", "test-only", ct);
        var input = Source;
        switch (difference)
        {
            case "unmanaged": fake.Realm!["attributes"] = new JsonObject(); break;
            case "changed-input": input = input.Replace("localhost/cb", "localhost/new"); break;
            case "policy": fake.Realm!["registrationAllowed"] = false; break;
            case "redirect": fake.Realm!["clients"]![0]!["redirectUris"] = new JsonArray("*"); break;
            case "issuer": fake.Issuer = "https://elsewhere.test/realms/consumers"; break;
        }
        await Assert.ThrowsAsync<InvalidDataException>(() => installer.ApplyAsync(input, "setup", "test-only", ct));
        Assert.Equal(1, fake.Writes);
    }

    [Fact]
    public async Task ConflictingCreationMustStillVerifyTheWinningRealm()
    {
        using var fake = new Keycloak { Conflict = true }; using var http = Client(fake);
        await new RealmInstaller(http).ApplyAsync(Source, "setup", "test-only", TestContext.Current.CancellationToken);
        Assert.Equal(1, fake.Discoveries);
    }

    private static HttpClient Client(HttpMessageHandler handler) => new(handler, false) { BaseAddress = new Uri("http://localhost:8511") };
    private sealed class Keycloak : HttpMessageHandler
    {
        internal JsonObject? Realm { get; set; }
        internal int Writes { get; private set; }
        internal int Discoveries { get; private set; }
        internal bool Conflict { get; init; }
        internal string Issuer { get; set; } = "http://localhost:8511/realms/consumers";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.Contains("openid-connect/token")) return Ok(new { access_token = "fake-token" });
            if (path.Contains(".well-known")) { Assert.Null(req.Headers.Authorization); Discoveries++; return Ok(new { issuer = Issuer }); }
            Assert.Equal("Bearer fake-token", req.Headers.Authorization?.ToString());
            if (req.Method == HttpMethod.Post && path == "/admin/realms")
            {
                Writes++; Realm = await req.Content!.ReadFromJsonAsync<JsonObject>(ct);
                return new HttpResponseMessage(Conflict ? HttpStatusCode.Conflict : HttpStatusCode.Created);
            }
            Assert.Equal(HttpMethod.Get, req.Method);
            if (path.EndsWith("/clients")) return Ok(Realm!["clients"]!);
            Assert.Equal("/admin/realms/consumers", path);
            return Realm is null ? new HttpResponseMessage(HttpStatusCode.NotFound) : Ok(Realm);
        }
        private static HttpResponseMessage Ok<T>(T value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };
    }
}
