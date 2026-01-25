using DotNext.Net.Cluster.Consensus.Raft;
using DotNext.Net.Cluster.Consensus.Raft.Commands;
using DotNextClusterApp.Commands;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace DotNextClusterApp;

internal sealed class DataModifier(IRaftCluster cluster) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextOrderId = 1L;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            // Skip if not the leader
            if (cluster.LeadershipToken.IsCancellationRequested) continue;
            
            try
            {
                var command = new UpsetOrderCommand() { OrderId = nextOrderId, ProductId = 1, Quantity = 10 * nextOrderId, Price = 100  * nextOrderId };
                var logEntry = new LogEntry<UpsetOrderCommand>() { Term = cluster.Term, Command = command };
                await cluster.ReplicateAsync(logEntry, cluster.LeadershipToken);
                
                nextOrderId++;
            }
            catch (NotLeaderException)
            {
                // Leadership lost during replication - this is expected, just continue
                Log.Warning("Leadership lost during replication, will retry when leader again");
            }
            catch (OperationCanceledException) when (cluster.LeadershipToken.IsCancellationRequested)
            {
                // Leadership token cancelled - this is expected, just continue
                Log.Warning("Leadership lost during replication, will retry when leader again");
            }
            catch (Exception e)
            {
                Log.Error(e, "Unexpected error during replication");
            }
        }
    }
}
