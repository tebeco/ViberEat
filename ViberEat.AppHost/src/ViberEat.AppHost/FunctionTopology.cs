using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

internal static class FunctionTopology
{
    internal static void Add(IDistributedApplicationBuilder builder,
        IReadOnlyDictionary<string, IResourceBuilder<DotnetProjectResource>> apis)
    {
        if (!builder.ExecutionContext.IsRunMode) return;

        // For scaffold-only workers, starting the full host/runtime is opt-in in the Aspire dashboard.
        // Offline mode must not silently download workloads. Binding implementations belong to their feature issues.
        AddWorker("orchestrator", "ViberEaters.Orchestrator", "referential-api", "checkout-gateways-api", "communications-api");
        AddWorker("checkout-events", "ViberEat.CheckoutSystemEvents", "referential-api");

        void AddWorker(string resource, string project, params string[] services)
        {
            var worker = builder.AddExecutable(resource, "func5", $"../../../{project}/src/{project}")
                .WithHttpEndpoint(name: "http")
                .WithEnvironment("FUNCTIONS_WORKER_RUNTIME", "dotnet-isolated")
                .WithExplicitStart();
            worker.WithArgs(context =>
            {
                context.Args.Add("run"); context.Args.Add("--format"); context.Args.Add("plain");
                context.Args.Add("--offline"); context.Args.Add("--no-azurite");
                context.Args.Add("--port"); context.Args.Add(worker.GetEndpoint("http").Property(EndpointProperty.TargetPort));
            });
            foreach (var service in services) worker.WithReference(apis[service]).WaitFor(apis[service]);
        }
    }
}
