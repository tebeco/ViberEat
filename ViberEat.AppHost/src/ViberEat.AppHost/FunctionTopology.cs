using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

internal static class FunctionTopology
{
    internal static void AddWorker(this IDistributedApplicationBuilder builder, string name, string project,
        params IResourceBuilder<DotnetProjectResource>[] services)
    {
        if (!builder.ExecutionContext.IsRunMode) return;
        var worker = builder.AddExecutable(name, "func5", $"../../../{project}/src/{project}")
            .WithHttpEndpoint(name: "http").WithEnvironment("FUNCTIONS_WORKER_RUNTIME", "dotnet-isolated").WithExplicitStart();
        worker.WithArgs(context =>
        {
            context.Args.Add("run"); context.Args.Add("--format"); context.Args.Add("plain");
            context.Args.Add("--offline"); context.Args.Add("--no-azurite");
            context.Args.Add("--port"); context.Args.Add(worker.GetEndpoint("http").Property(EndpointProperty.TargetPort));
        });
        foreach (var service in services) worker.WithReference(service).WaitFor(service);
    }
}
