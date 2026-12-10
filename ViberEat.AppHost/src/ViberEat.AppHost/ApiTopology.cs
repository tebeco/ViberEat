using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

internal static class ApiTopology
{
    internal static IReadOnlyDictionary<string, IResourceBuilder<DotnetProjectResource>> Add(
        IDistributedApplicationBuilder builder, IResourceBuilder<PostgresServerResource> postgres)
    {
        var services = new (string Name, string Component, string Database)[]
        {
            ("viber-eaters-api", "ViberEat.Eaters", "eaters"),
            ("referential-api", "ViberEat.Referential", "referential"),
            ("checkout-gateways-api", "ViberEat.CheckoutSystem.Gateways", "checkout_gateways"),
            ("communications-api", "VibeEat.Communications", "communications"),
            ("emails-api", "ViberEat.Emails", "emails"),
            ("admin-api", "ViberEaters.Admin", "administration"),
            ("foo-food-api", "FooFood", "foo_food"),
            ("kix-food-api", "KixFood", "kix_food"),
            ("bar-food-api", "BarFood", "bar_food")
        };
        var apis = new Dictionary<string, IResourceBuilder<DotnetProjectResource>>();
        foreach (var (name, component, databaseName) in services)
        {
            var database = postgres.AddDatabase(name + "-db", databaseName);
            var project = $"{component}.Api";
            apis.Add(name, builder.AddDotnetProject(name, $"../../../{component}/src/{project}/{project}.csproj")
                .WithReference(database, "appdb").WaitFor(database).WithHttpHealthCheck("/health"));
        }
        return apis;
    }

    internal static IResourceBuilder<PostgresServerResource> AddDatabaseServer(IDistributedApplicationBuilder builder) =>
        builder.AddPostgres("postgres").WithImage("postgres", "18").WithDataVolume();
}
