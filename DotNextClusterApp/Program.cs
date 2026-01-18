using System.Globalization;
using System.Net;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using DotNext;
using DotNext.Net.Cluster.Consensus.Raft;
using DotNext.Net.Cluster.Consensus.Raft.Http;
using DotNext.Net.Cluster.Consensus.Raft.Membership;
using DotNextClusterApp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SslOptions = DotNext.Net.Security.SslOptions;

switch (args.LongLength)
{
    case 0:
        Console.WriteLine("Port number and protocol are not specified");
        break;
    case 1:
        await UseAspNetCoreHost(int.Parse(args[0]));
        break;
    case 2:
        await UseAspNetCoreHost(int.Parse(args[0]), args[1]);
        break;
}

return;

static async Task UseAspNetCoreHost(int port, string? persistentStorage = null)
{
    var configuration = new Dictionary<string, string?>
    {
        { "partitioning", "false" },
        { "lowerElectionTimeout", "150" },
        { "upperElectionTimeout", "1000" },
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
    
    ConfigureLogging(builder.Logging);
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
        Console.WriteLine("Order {0} is created", id);
        return Task.CompletedTask;
    }
    
    static Task DeleteOrder(long id)
    {
        Console.WriteLine("Order {0} is created", id);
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

static void ConfigureLogging(ILoggingBuilder builder)
    => builder.AddConsole().SetMinimumLevel(LogLevel.Error);
    
static X509Certificate2 LoadCertificate()
{
    var certPath = Path.Combine(AppContext.BaseDirectory, "node.pfx");
    return X509CertificateLoader.LoadPkcs12FromFile(certPath, "1234");
}