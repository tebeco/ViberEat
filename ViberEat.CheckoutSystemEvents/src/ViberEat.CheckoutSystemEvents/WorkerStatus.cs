using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace ViberEat.CheckoutSystemEvents;

public sealed class WorkerStatus
{
    [Function(nameof(WorkerStatus))]
    public IActionResult Run([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequest request)
    {
        return new OkResult();
    }
}
