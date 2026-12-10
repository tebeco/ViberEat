var builder = DistributedApplication.CreateBuilder(args);
var postgres = ApiTopology.AddDatabaseServer(builder);
var apis = ApiTopology.Add(builder, postgres);
FunctionTopology.Add(builder, apis);
var eaters = Frontends.Add(builder, apis, postgres);
apis["viber-eaters-api"].WithExternalHttpEndpoints().PublishWithContainerFiles(eaters, "wwwroot");

builder.Build().Run();
