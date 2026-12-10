using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

internal static class ApiTopology
{
    internal static IResourceBuilder<DotnetProjectResource> AddApi(this IDistributedApplicationBuilder builder,
        IResourceBuilder<PostgresServerResource> postgres, string name, string component, string databaseName)
    {
        var database = postgres.AddDatabase(name + "-db", databaseName);
        var project = $"{component}.Api";
        return builder.AddDotnetProject(name, $"../../../{component}/src/{project}/{project}.csproj")
            .WithReference(database, "appdb").WaitFor(database).WithHttpHealthCheck("/health");
    }
}
