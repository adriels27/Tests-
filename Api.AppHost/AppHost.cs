var builder = DistributedApplication.CreateBuilder(args);

var bd = builder
    .AddSqlServer("bdserver")
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase("bd");

builder.AddProject<Projects.Api>("api").WithExternalHttpEndpoints().WithReference(bd);

builder.Build().Run();
