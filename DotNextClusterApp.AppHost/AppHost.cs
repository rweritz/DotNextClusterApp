var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.DotNextClusterApp>("cluster-node1").WithArgs(3262, "node1");
builder.AddProject<Projects.DotNextClusterApp>("cluster-node2").WithArgs(3263, "node2");
builder.AddProject<Projects.DotNextClusterApp>("cluster-node3").WithArgs(3264, "node3");

builder.Build().Run();
