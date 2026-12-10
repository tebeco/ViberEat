using System.Text.Json;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Microsoft.Extensions.Configuration;
using ViberEat.Keycloak.Configuration;
using ViberEat.Keycloak.Setup;

// Run mode only. A parent relationship is for display; WaitForCompletion is the startup gate.
internal sealed class LocalAuthorities(IDistributedApplicationBuilder builder, IResourceBuilder<PostgresServerResource> postgres)
{
    internal sealed record Server(IResourceBuilder<ContainerResource> Resource, IResourceBuilder<ParameterResource> Credential, string Origin);
    private const string SetupClient = "vibereat-local-provisioner";
    private readonly Dictionary<string, string> origins = [];
    private readonly Dictionary<string, string> callbacks = [];
    private readonly HashSet<int> ports = [];
    private readonly DirectoryInfo scratch = Directory.CreateTempSubdirectory("vibereat-realms-");
    private string Imports => Path.Combine(scratch.FullName, "imports");

    private int Port(string name, int fallback)
    {
        var port = builder.Configuration.GetValue($"Ports:{name}", fallback);
        return port is > 0 and <= 65535 && ports.Add(port) ? port : throw new InvalidOperationException($"Invalid or duplicate port for {name}.");
    }

    internal Server AddServer(string name, string databaseName, int port)
    {
        port = Port(name, port);
        var origin = $"http://localhost:{port}";
        origins.Add(name, origin);
        var db = postgres.AddDatabase(name + "-db", databaseName);
        var secret = builder.AddParameter(name + "-setup-secret", new GenerateParameterDefault { MinLength = 40 }, secret: true, persist: true);
        var server = builder.AddContainer(name, "quay.io/keycloak/keycloak", "26.8.2")
            .WithArgs("start-dev").WithEnvironment("KC_HOSTNAME", origin)
            .WithEnvironment("KC_BOOTSTRAP_ADMIN_CLIENT_ID", SetupClient).WithEnvironment("KC_BOOTSTRAP_ADMIN_CLIENT_SECRET", secret)
            .WithEnvironment("KC_DB", "postgres").WithEnvironment("KC_DB_URL", db.Resource.JdbcConnectionString)
            .WithEnvironment("KC_DB_USERNAME", postgres.Resource.UserNameReference).WithEnvironment("KC_DB_PASSWORD", postgres.Resource.PasswordParameter)
            .WaitFor(db).WithHttpEndpoint(port: port, targetPort: 8080, name: "http")
            .WithHttpHealthCheck("/realms/master/.well-known/openid-configuration", endpointName: "http");
        return new(server, secret, origin);
    }

    internal IResourceBuilder<ExecutableResource> AddRealm<T>(Server server, string realm, string client, string audience,
        IResourceBuilder<DotnetProjectResource> api, IResourceBuilder<T> frontend, int port,
        params IResourceBuilder<ExecutableResource>[] upstreams) where T : ExecutableResource
    {
        port = Port(frontend.Resource.Name, port);
        var issuer = $"{server.Origin}/realms/{realm}";
        callbacks.Add(client, $"http://localhost:{port}/callback");
        // The referenced executable is built with AppHost. Six bootstrap jobs do not race six dotnet builds.
        var job = builder.AddExecutable("setup-" + realm.ToLowerInvariant(), "dotnet", builder.AppHostDirectory)
            .WithArgs(typeof(RealmInstaller).Assembly.Location, Path.Combine(Imports, server.Resource.Resource.Name, realm + "-realm.json"))
            .WithEnvironment("SETUP_ORIGIN", server.Origin).WithEnvironment("SETUP_CLIENT_ID", SetupClient)
            .WithEnvironment("SETUP_CLIENT_SECRET", server.Credential)
            .WithParentRelationship(server.Resource.Resource).WaitFor(server.Resource).ExcludeFromManifest();
        foreach (var upstream in upstreams) job.WaitForCompletion(upstream);
        var prefix = frontend.Resource is Aspire.Hosting.JavaScript.NextJsAppResource ? "" : "VITE_";
        frontend.WithEndpoint("http", ep => ep.Port = port)
            .WithEnvironment(prefix + "OIDC_ISSUER", issuer).WithEnvironment(prefix + "OIDC_CLIENT_ID", client).WaitForCompletion(job);
        api.WithEnvironment("Oidc__Authority", issuer).WithEnvironment("Oidc__Audience", audience)
            .WithEnvironment("Oidc__ClientId", client).WaitForCompletion(job);
        return job;
    }

    internal void Render()
    {
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { scratch.Delete(recursive: true); } catch (IOException) { } };
        using var settings = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new
        {
            origins, callbacks, barfoodInstances = builder.Configuration.GetSection("BarFood:Instances").GetChildren()
                .ToDictionary(section => section.Key, section => section.Value)
        }));
        RealmRenderer.Render(settings, Imports, local: true, centralBackchannelOrigin: "http://127.0.0.1:8080");
    }
}
