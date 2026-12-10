using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.JavaScript;

namespace ViberEat.AppHost.Tests;

public sealed class ApiTopologyTests
{
    [Fact]
    public void AllNineApisOwnDistinctDatabasesAndBothAuthoritiesHaveSeparateDatabases()
    {
        var dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/ViberEat.AppHost"));
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions { ProjectDirectory = dir });
        ApplicationTopology.Configure(builder);
        var pg = Assert.Single(builder.Resources.OfType<PostgresServerResource>());
        var image = Assert.Single(pg.Annotations.OfType<ContainerImageAnnotation>());
        Assert.Equal("postgres", image.Image); Assert.Equal("18", image.Tag);
        Assert.Equal("/var/lib/postgresql", Assert.Single(pg.Annotations.OfType<ContainerMountAnnotation>()).Target);
        var apis = builder.Resources.OfType<DotnetProjectResource>().ToArray(); Assert.Equal(9, apis.Length);
        Assert.Equal(11, builder.Resources.OfType<PostgresDatabaseResource>().Select(db => db.DatabaseName).Distinct().Count());
        foreach (var api in apis)
        {
            Assert.True(File.Exists(api.GetProjectMetadata().ProjectPath));
            var db = Assert.IsType<PostgresDatabaseResource>(Assert.Single(api.Annotations.OfType<WaitAnnotation>(), a => a.Resource is PostgresDatabaseResource).Resource);
            Assert.Equal(api.Name + "-db", db.Name); Assert.Same(pg, db.Parent);
            Assert.Contains(api.Annotations.OfType<ResourceRelationshipAnnotation>(), r => r.Resource == db && r.Type == "Reference");
        }
        Assert.Equal(5, builder.Resources.OfType<ViteAppResource>().Count());
        Assert.Equal("vibereat-admin-app", Assert.Single(builder.Resources.OfType<NextJsAppResource>()).Name);
        Assert.Equal(6, builder.Resources.Count(r => r.Name.StartsWith("setup-", StringComparison.Ordinal)));
    }
}
