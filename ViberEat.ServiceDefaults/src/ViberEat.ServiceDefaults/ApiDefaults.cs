using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ViberEat.ServiceDefaults;

public static class ApiDefaults
{
    public static void AddApiDefaults<TContext>(this WebApplicationBuilder builder) where TContext : DbContext
    {
        builder.AddServiceDefaults();
        builder.Services.AddProblemDetails();
        builder.Services.AddOpenApi();
        // Aspire supplies only this API's database under ConnectionStrings:appdb.
        builder.Services.AddDbContext<TContext>(options => options.UseNpgsql(
            builder.Configuration.GetConnectionString("appdb")
                ?? throw new InvalidOperationException("Configure ConnectionStrings:appdb or run through Aspire.")));
        builder.Services.AddHealthChecks().AddDbContextCheck<TContext>("postgres");
    }

    public static void MapApiDefaults(this WebApplication app)
    {
        app.UseExceptionHandler();
        if (app.Environment.IsDevelopment())
            app.MapOpenApi().AllowAnonymous();
        app.MapDefaultEndpoints();
    }
}
