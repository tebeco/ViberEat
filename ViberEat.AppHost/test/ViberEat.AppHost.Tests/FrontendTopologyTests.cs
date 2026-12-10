using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;

namespace ViberEat.AppHost.Tests;

public sealed class FrontendTopologyTests
{
    public static TheoryData<string, string, string, string, string> Realms => new()
    {
        { "ViberEatAuthority", "consumers", "vibereat-app", "viber-eaters-api", "viber-consumer" },
        { "ViberEatAuthority", "admins", "vibereat-admin-app", "admin-api", "viber-admin" },
        { "ViberEatAuthority", "emails", "vibereat-emails-app", "emails-api", "vibereat-emails" },
        { "CheckoutSystemAuthority", "FooFood", "foo-food-app", "foo-food-api", "foofood-spa" },
        { "CheckoutSystemAuthority", "KixFood", "kix-food-app", "kix-food-api", "kixfood-spa" },
        { "CheckoutSystemAuthority", "BarFood", "bar-food-app", "bar-food-api", "barfood-spa" }
    };

    [Theory, MemberData(nameof(Realms))]
    public async Task RealmSetupIsAChildAndSuccessfulExitIsRequiredForBothApplications(string authority, string realm, string frontend, string api, string audience)
    {
        var builder = DistributedApplication.CreateBuilder(["--Ports:ViberEatAuthority=18511", "--ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL=http://localhost:14318"]);
        ApplicationTopology.Configure(builder);
        using var model = builder.Build();
        IResource Find(string name) => Assert.Single(builder.Resources, r => r.Name == name);
        var server = Assert.IsType<ContainerResource>(Find(authority));
        var job = Assert.IsType<ExecutableResource>(Find("setup-" + realm.ToLowerInvariant()));
        Assert.Contains(job.Annotations.OfType<ResourceRelationshipAnnotation>(), a => a.Type == "Parent" && a.Resource == server);
        Assert.Contains(job.Annotations.OfType<WaitAnnotation>(), w => w.Resource == server && w.WaitType == WaitType.WaitUntilHealthy);
        Assert.Contains(server.Annotations.OfType<WaitAnnotation>(), w => w.Resource.Name == authority + "-db");
        Assert.DoesNotContain(server.Annotations.OfType<WaitAnnotation>(), w => w.Resource == job); // no dependency cycle
        Assert.Empty(server.Annotations.OfType<ContainerMountAnnotation>()); // setup, not --import-realm, is authoritative
        Assert.Equal("dotnet", job.Command);
        var ui = Find(frontend); var backend = Find(api);
        foreach (var resource in new[] { ui, backend })
        {
            var gate = Assert.Single(resource.Annotations.OfType<WaitAnnotation>(), w => w.Resource.Name.StartsWith("setup-", StringComparison.Ordinal));
            Assert.Same(job, gate.Resource); Assert.Equal(WaitType.WaitForCompletion, gate.WaitType); Assert.Equal(0, gate.ExitCode);
        }
        Assert.Contains(ui.Annotations.OfType<WaitAnnotation>(), w => w.Resource is JavaScriptInstallerResource && w.WaitType == WaitType.WaitForCompletion);
        var upstreams = job.Annotations.OfType<WaitAnnotation>().Where(w => w.WaitType == WaitType.WaitForCompletion).Select(w => w.Resource.Name).Order().ToArray();
        Assert.Equal(realm == "emails" ? new[] { "setup-admins", "setup-consumers" } : [], upstreams);
        foreach (var resource in builder.Resources) foreach (var ep in resource.Annotations.OfType<EndpointAnnotation>())
            ep.AllocatedEndpoint = new AllocatedEndpoint(ep, "localhost", ep.Port ?? 18590, targetPortExpression: "18590");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        async Task<Dictionary<string, string>> EnvironmentFor(IResource resource)
        {
            var config = await ExecutionConfigurationBuilder.Create(Assert.IsAssignableFrom<IResourceWithEnvironment>(resource))
                .WithEnvironmentVariablesConfig().BuildAsync(builder.ExecutionContext, cancellationToken: timeout.Token);
            Assert.Null(config.Exception); return config.EnvironmentVariables.ToDictionary(k => k.Key, k => k.Value!);
        }
        var clientEnv = await EnvironmentFor(ui); var apiEnv = await EnvironmentFor(backend);
        var issuer = $"http://localhost:{(authority == "ViberEatAuthority" ? 18511 : 8513)}/realms/{realm}";
        Assert.Equal(issuer, clientEnv[(ui is NextJsAppResource ? "" : "VITE_") + "OIDC_ISSUER"]);
        Assert.Equal(issuer, apiEnv["Oidc__Authority"]); Assert.Equal(audience, apiEnv["Oidc__Audience"]);
        Assert.DoesNotContain("SETUP_CLIENT_SECRET", clientEnv.Keys); Assert.DoesNotContain("SETUP_CLIENT_SECRET", apiEnv.Keys);
    }
}
