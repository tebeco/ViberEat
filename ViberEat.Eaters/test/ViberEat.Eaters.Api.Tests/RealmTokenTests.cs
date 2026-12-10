using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace ViberEat.Eaters.Api.Tests;

public sealed class RealmTokenTests
{
    [Theory]
    [InlineData("valid", HttpStatusCode.NoContent)]
    [InlineData("issuer", HttpStatusCode.Unauthorized)]
    [InlineData("audience", HttpStatusCode.Unauthorized)]
    [InlineData("client", HttpStatusCode.Unauthorized)]
    [InlineData("expired", HttpStatusCode.Unauthorized)]
    [InlineData("signature", HttpStatusCode.Unauthorized)]
    public async Task ValidatesTheSignedAccessTokenNotJustThePresenceOfABearerHeader(string variant, HttpStatusCode expected)
    {
        const string issuer = "https://identity.example.test/realms/consumers", audience = "viber-consumer";
        using var key = RSA.Create(2048); using var other = RSA.Create(2048);
        var signingKey = new RsaSecurityKey(key) { KeyId = "test" };
        var discovery = new OpenIdConnectConfiguration { Issuer = issuer };
        discovery.SigningKeys.Add(signingKey);
        await using var baseline = new WebApplicationFactory<Program>();
        await using var factory = baseline.WithWebHostBuilder(builder => builder
            .UseSetting("Oidc:Authority", issuer).UseSetting("Oidc:Audience", audience).UseSetting("Oidc:ClientId", audience)
            .ConfigureTestServices(services => services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme,
                options => options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(discovery))));
        using var client = factory.CreateClient();
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(variant == "issuer" ? issuer + "-other" : issuer,
            variant == "audience" ? "another-api" : audience, [new Claim("azp", variant == "client" ? "other-client" : audience)],
            notBefore: now.AddHours(-2), expires: variant == "expired" ? now.AddHours(-1) : now.AddMinutes(5),
            signingCredentials: new SigningCredentials(variant == "signature" ? new RsaSecurityKey(other) { KeyId = "other" } : signingKey, SecurityAlgorithms.RsaSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        using var response = await client.GetAsync("/api/session", TestContext.Current.CancellationToken);
        Assert.Equal(expected, response.StatusCode);
    }
}
