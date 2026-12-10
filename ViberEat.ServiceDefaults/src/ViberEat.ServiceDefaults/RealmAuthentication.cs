using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace ViberEat.ServiceDefaults;

public static class RealmAuthentication
{
    // Only the six human-facing backends opt in. Internal/machine grants have different contracts.
    public static void AddRealmAuthentication(this WebApplicationBuilder builder)
    {
        var oidc = builder.Configuration.GetSection("Oidc");
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            var issuer = oidc["Authority"];
            options.Authority = issuer;
            options.Audience = oidc["Audience"];
            options.MapInboundClaims = false;
            options.RequireHttpsMetadata = !(builder.Environment.IsDevelopment() &&
                Uri.TryCreate(issuer, UriKind.Absolute, out var address) && address.IsLoopback && address.Scheme == "http");
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = issuer, ValidateAudience = true, ValidAudience = options.Audience,
                ValidateIssuerSigningKey = true, ValidateLifetime = true
            };
            options.Events.OnTokenValidated = context =>
            {
                if (string.IsNullOrEmpty(issuer) || context.SecurityToken.Issuer != issuer ||
                    string.IsNullOrEmpty(oidc["ClientId"]) || context.Principal?.FindFirst("azp")?.Value != oidc["ClientId"])
                    context.Fail("Unexpected issuer or authorized party.");
                return Task.CompletedTask;
            };
        });
        // Unmapped paths must still reach static files or the normal 404. Every mapped endpoint
        // without an explicit anonymous policy requires an authenticated principal.
        builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder()
            .RequireAssertion(ctx => ctx.User.Identity?.IsAuthenticated == true ||
                ctx.Resource is HttpContext http && http.GetEndpoint() is null).Build());
    }

    public static void MapRealmSession(this WebApplication app) =>
        app.MapGet("/api/session", () => Results.NoContent()).RequireAuthorization();
}
