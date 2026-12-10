using System.Text.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;

namespace ViberEat.AppHost.Tests;

public sealed class FrontendTopologyTests
{
    [Fact]
    public void ModelsSixFrontendsAndTwoDedicatedKeycloaksWithIsolatedImports()
    {
        var builder = DistributedApplication.CreateBuilder([]);
        var postgres = ApiTopology.AddDatabaseServer(builder);
        var apis = ApiTopology.Add(builder, postgres);
        Frontends.Add(builder, apis, postgres);
        var apps = builder.Resources.Where(r => r is ViteAppResource or NextJsAppResource).Select(r => r.Name).ToHashSet();
        Assert.True(apps.SetEquals(["vibereat-app", "vibereat-emails-app", "foo-food-app", "bar-food-app", "kix-food-app", "vibereat-admin-app"]));
        Assert.Equal(5, builder.Resources.OfType<ViteAppResource>().Count());
        Assert.Equal("vibereat-admin-app", Assert.Single(builder.Resources.OfType<NextJsAppResource>()).Name);

        var realms = new Dictionary<string, string[]>
        {
            ["ViberEatAuthority"] = ["consumers", "admins", "emails"],
            ["CheckoutSystemAuthority"] = ["FooFood", "KixFood", "BarFood"]
        };
        var containers = builder.Resources.OfType<ContainerResource>().Where(c => realms.ContainsKey(c.Name)).ToArray();
        Assert.Equal(2, containers.Length);
        var ports = new HashSet<int>();
        foreach (var container in containers)
        {
            var wait = Assert.Single(container.Annotations.OfType<WaitAnnotation>(), a => a.Resource is PostgresDatabaseResource);
            Assert.Equal(container.Name + "-db", wait.Resource.Name);
            var endpoint = Assert.Single(container.Annotations.OfType<EndpointAnnotation>());
            Assert.Equal(8080, endpoint.TargetPort);
            Assert.True(ports.Add(endpoint.Port!.Value));
            var mount = Assert.Single(container.Annotations.OfType<ContainerMountAnnotation>());
            Assert.True(mount.IsReadOnly);
            Assert.Equal("/opt/keycloak/data/import", mount.Target);
            var actual = Directory.GetFiles(mount.Source!, "*-realm.json").Select(file =>
            {
                using var json = JsonDocument.Parse(File.ReadAllText(file));
                return json.RootElement.GetProperty("realm").GetString();
            });
            Assert.Equal(realms[container.Name].Order(), actual.Order());
        }
    }

    [Theory]
    [InlineData("vibereat-app", "consumers", "viber-consumer")]
    [InlineData("vibereat-admin-app", "admins", "viber-admin")]
    [InlineData("vibereat-emails-app", "emails", "vibereat-emails-web")]
    public async Task EachCentralAppGetsOneExactIssuerOnTheSameConfigurableHost(string app, string realm, string client)
    {
        var builder = DistributedApplication.CreateBuilder(["--Ports:ViberEatAuthority=18511", "--ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL=http://localhost:14318"]);
        var postgres = ApiTopology.AddDatabaseServer(builder);
        var apis = ApiTopology.Add(builder, postgres);
        Frontends.Add(builder, apis, postgres);
        using var model = builder.Build();
        foreach (var api in apis.Values)
            foreach (var e in api.Resource.Annotations.OfType<EndpointAnnotation>())
                e.AllocatedEndpoint = new AllocatedEndpoint(e, "localhost", 18590, targetPortExpression: "18590");
        var resource = Assert.IsAssignableFrom<IResourceWithEnvironment>(Assert.Single(builder.Resources, r => r.Name == app));
        var endpoint = Assert.Single(resource.Annotations.OfType<EndpointAnnotation>());
        endpoint.AllocatedEndpoint = new AllocatedEndpoint(endpoint, "localhost", endpoint.Port!.Value, targetPortExpression: endpoint.Port.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var config = await ExecutionConfigurationBuilder.Create(resource).WithEnvironmentVariablesConfig()
            .BuildAsync(builder.ExecutionContext, cancellationToken: timeout.Token);
        Assert.Null(config.Exception);
        var environment = config.EnvironmentVariables.ToDictionary();
        var prefix = app == "vibereat-admin-app" ? "" : "VITE_";
        Assert.Equal($"http://localhost:18511/realms/{realm}", environment[prefix + "OIDC_ISSUER"]);
        Assert.Equal(client, environment[prefix + "OIDC_CLIENT_ID"]);
        Assert.Single(environment.Keys, key => key.EndsWith("OIDC_ISSUER", StringComparison.Ordinal));
    }
}
