using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.JavaScript;

internal static class Frontends
{
    internal static IResourceBuilder<ViteAppResource> AddVite(this IDistributedApplicationBuilder builder,
        string name, IResourceBuilder<DotnetProjectResource> api, string proxy = "API_PROXY_TARGET") =>
        builder.AddViteApp(name, "../../../" + name).WithReference(api).WaitFor(api)
            .WithEnvironment(proxy, api.GetEndpoint("http"));
}
