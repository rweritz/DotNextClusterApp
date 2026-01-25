using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using DotNext;
using DotNext.Net.Cluster.Consensus.Raft;
using DotNext.Net.Cluster.Consensus.Raft.Http;
using DotNextClusterApp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    switch (args.LongLength)
    {
        case 0:
            Log.Warning("Port number and protocol are not specified");
            break;
        case 1:
            await UseAspNetCoreHost(int.Parse(args[0]));
            break;
        case 2:
            await UseAspNetCoreHost(int.Parse(args[0]), args[1]);
            break;
    }
}
finally
{
    await Log.CloseAndFlushAsync();
}

return;

static async Task UseAspNetCoreHost(int port, string? persistentStorage = null)
{
    var configuration = new Dictionary<string, string?>
    {
        { "partitioning", "false" },
        { "lowerElectionTimeout", "1000" },
        { "upperElectionTimeout", "5000" },
        { "heartbeatThreshold", "0.25" },  // Heartbeat at 25% of election timeout (more frequent)
        { "requestTimeout", "00:10:00" },
        { "publicEndPoint", $"https://localhost:{port}" },
        { "coldStart", "false" },
        { "requestJournal:memoryLimit", "25" },
        { "requestJournal:expiration", "00:01:00" },
        { StateMachine.LogLocation, persistentStorage },
    };

    var builder = WebApplication.CreateSlimBuilder();
    builder.Configuration.AddInMemoryCollection(configuration);
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.ListenLocalhost(port, static listener => listener.UseHttps(LoadCertificate()));
    });

    builder.Services
        .UseInMemoryConfigurationStorage(AddClusterMembers)
        .ConfigureCluster<ClusterConfigurator>()
        .AddSingleton<IHttpMessageHandlerFactory, RaftClientHandlerFactory>()
        .AddOptions()
        .AddRouting();
    
    if (!string.IsNullOrWhiteSpace(persistentStorage))
    {
        builder.Services.UsePersistenceEngine<StateMachine>()
            .AddSingleton<IHostedService, DataModifier>();
    }
    
    builder.Host.UseSerilog(Log.Logger, dispose: true);
    builder.JoinCluster();
    
    await using var app = builder.Build();

    const string leaderResource = "/leader";
    
    app.UseConsensusProtocolHandler()
        .MapWhen(context => context.Request.Method != "GET",
            appBuilder => appBuilder
                .RedirectToLeader(leaderResource)
                .UseRouting()
                .UseEndpoints(static endpoints =>
                {
                    endpoints.MapPut("orders/{id:long}", (long id) => PutOrder(id));
                    endpoints.MapDelete("orders/{id:long}", (long id) => DeleteOrder(id));
                })
                .UseRouting()
                .UseEndpoints(static endpoints =>
                {
                    endpoints.MapGet(leaderResource, RedirectToLeaderAsync);
                    endpoints.MapGet("orders", GetValueAsync);
                }));
    await app.RunAsync();
    return;

    static Task RedirectToLeaderAsync(HttpContext context)
    {
        var cluster = context.RequestServices.GetRequiredService<IRaftCluster>();
        return context.Response.WriteAsync($"Leader address is {cluster.Leader?.EndPoint}. Current address is {context.Connection.LocalIpAddress}:{context.Connection.LocalPort}", context.RequestAborted);
    }
    
    static Task PutOrder(long id)
    {
        Log.Information("Order {OrderId} is created", id);
        return Task.CompletedTask;
    }
    
    static Task DeleteOrder(long id)
    {
        Log.Information("Order {OrderId} is deleted", id);
        return Task.CompletedTask;
    }
    
    static async Task GetValueAsync(HttpContext context)
    {
        var cluster = context.RequestServices.GetRequiredService<IRaftCluster>();
        var provider = context.RequestServices.GetRequiredService<ISupplier<long>>();

        await cluster.ApplyReadBarrierAsync(context.RequestAborted);
        await context.Response.WriteAsync(provider.Invoke().ToString(CultureInfo.InvariantCulture), context.RequestAborted);
    }
    
    // NOTE: this way of adding members to the cluster is not recommended in production code
    static void AddClusterMembers(ICollection<UriEndPoint> members)
    {
        members.Add(new UriEndPoint(new("https://localhost:3262", UriKind.Absolute)));
        members.Add(new UriEndPoint(new("https://localhost:3263", UriKind.Absolute)));
        members.Add(new UriEndPoint(new("https://localhost:3264", UriKind.Absolute)));
    }
}

static X509Certificate2 LoadCertificate()
{
    var certPath = Path.Combine(AppContext.BaseDirectory, "node.pfx");
    return X509CertificateLoader.LoadPkcs12FromFile(certPath, "1234");
}