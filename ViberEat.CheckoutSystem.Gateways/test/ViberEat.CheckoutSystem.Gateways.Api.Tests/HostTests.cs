using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ViberEat.CheckoutSystem.Gateways.Api.Tests;

public sealed class HostTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ServesLivenessWithoutConnectingToTheDatabase()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/alive", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public void UsesTheAssignedPostgresConnection()
    {
        const string connection = "Host=localhost;Database=scaffold_test";
        using var configured = factory.WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:appdb", connection));
        using var scope = configured.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database;
        Assert.True(database.IsNpgsql());
        Assert.Equal(connection, database.GetDbConnection().ConnectionString);
    }
}
