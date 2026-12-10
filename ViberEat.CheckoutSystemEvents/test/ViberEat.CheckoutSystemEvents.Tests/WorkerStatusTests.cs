using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace ViberEat.CheckoutSystemEvents.Tests;

public sealed class WorkerStatusTests
{
    [Fact]
    public void ReportsLivenessWithoutConsumingAnyBusinessMessages()
    {
        Assert.IsType<OkResult>(new WorkerStatus().Run(new DefaultHttpContext().Request));
        var method = typeof(WorkerStatus).GetMethod(nameof(WorkerStatus.Run))!;
        var binding = Assert.Single(method.GetParameters()[0].GetCustomAttributes(typeof(HttpTriggerAttribute), false).Cast<HttpTriggerAttribute>());
        Assert.Equal(AuthorizationLevel.Function, binding.AuthLevel);
        Assert.Equal(["get"], Assert.IsType<string[]>(binding.Methods));
    }
}
