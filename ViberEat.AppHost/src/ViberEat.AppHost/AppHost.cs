var builder = DistributedApplication.CreateBuilder(args);
ApplicationTopology.Configure(builder);
builder.Build().Run();
