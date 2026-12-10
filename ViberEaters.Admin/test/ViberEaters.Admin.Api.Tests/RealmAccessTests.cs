using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ViberEaters.Admin.Api.Tests;

public sealed class RealmAccessTests
{
    [Fact]
    public async Task SessionRequiresARealmAccessToken()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/session", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
