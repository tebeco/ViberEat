using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.JavaScript;

internal static class Frontends
{
    internal static IResourceBuilder<ViteAppResource> Add(IDistributedApplicationBuilder builder,
        IReadOnlyDictionary<string, IResourceBuilder<DotnetProjectResource>> apis, IResourceBuilder<PostgresServerResource> postgres)
    {
        IResourceBuilder<ViteAppResource> Vite(string app, string api, string proxy = "API_PROXY_TARGET") =>
            builder.AddViteApp(app, "../../../" + app).WithReference(apis[api]).WaitFor(apis[api])
                .WithEnvironment(proxy, apis[api].GetEndpoint("http"));

        var eaters = Vite("vibereat-app", "viber-eaters-api", "VIBER_EATERS_API_PROXY_TARGET");
        var inbox = Vite("vibereat-emails-app", "emails-api");
        var foo = Vite("foo-food-app", "foo-food-api");
        var bar = Vite("bar-food-app", "bar-food-api");
        var kix = Vite("kix-food-app", "kix-food-api");
        var admin = builder.AddNextJsApp("vibereat-admin-app", "../../../vibereat-admin-app")
            .WithReference(apis["admin-api"]).WaitFor(apis["admin-api"])
            .WithEnvironment("ADMIN_API_URL", apis["admin-api"].GetEndpoint("http"))
            .WithOtlpExporter(OtlpProtocol.HttpProtobuf);
        LocalAuthorities.Add(builder, postgres, eaters, inbox, foo, kix, bar, admin);
        return eaters;
    }
}
