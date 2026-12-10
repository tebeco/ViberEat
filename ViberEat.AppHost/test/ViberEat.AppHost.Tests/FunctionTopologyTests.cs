using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

namespace ViberEat.AppHost.Tests;

public sealed class FunctionTopologyTests
{
    [Theory]
    [InlineData("orchestrator", new[] { "checkout-gateways-api", "communications-api", "referential-api" })]
    [InlineData("checkout-events", new[] { "referential-api" })]
    public void WorkerStartsAutomaticallyAfterItsApisAreHealthy(string name, string[] expectedApis)
    {
        var builder = DistributedApplication.CreateBuilder([]);
        ApplicationTopology.Configure(builder);

        var worker = Assert.Single(builder.Resources.OfType<ExecutableResource>(), resource => resource.Name == name);
        Assert.DoesNotContain(worker.Annotations, annotation => annotation is ExplicitStartupAnnotation);
        var waits = worker.Annotations.OfType<WaitAnnotation>().ToArray();
        Assert.Equal(expectedApis, waits.Select(wait => wait.Resource.Name).Order(StringComparer.Ordinal));
        Assert.All(waits, wait => Assert.Equal(WaitType.WaitUntilHealthy, wait.WaitType));
    }
}
