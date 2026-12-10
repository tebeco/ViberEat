using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

namespace ViberEat.AppHost.Tests;

public sealed class ApiTopologyTests
{
    [Fact]
    public void EachApiReferencesAndWaitsForItsOwnDatabaseOnPostgres18()
    {
        var hostDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/ViberEat.AppHost"));
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions { ProjectDirectory = hostDirectory });
        var postgres = ApiTopology.AddDatabaseServer(builder);
        var apis = ApiTopology.Add(builder, postgres);
        var image = Assert.Single(postgres.Resource.Annotations.OfType<ContainerImageAnnotation>());
        Assert.Equal("postgres", image.Image);
        Assert.Equal("18", image.Tag);
        Assert.Equal("/var/lib/postgresql", Assert.Single(postgres.Resource.Annotations.OfType<ContainerMountAnnotation>()).Target);
        Assert.Equal(9, apis.Count);
        Assert.Equal(9, builder.Resources.OfType<PostgresDatabaseResource>().Select(db => db.DatabaseName).Distinct().Count());
        foreach (var (name, api) in apis)
        {
            Assert.True(File.Exists(api.Resource.GetProjectMetadata().ProjectPath));
            var db = Assert.IsType<PostgresDatabaseResource>(Assert.Single(api.Resource.Annotations.OfType<WaitAnnotation>(), a => a.Resource is PostgresDatabaseResource).Resource);
            Assert.Equal(name + "-db", db.Name);
            Assert.Same(postgres.Resource, db.Parent);
            Assert.Contains(api.Resource.Annotations.OfType<ResourceRelationshipAnnotation>(), r => r.Resource == db && r.Type == "Reference");
        }
    }
}
