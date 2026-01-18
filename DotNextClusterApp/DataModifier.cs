using DotNext;
using DotNext.Net.Cluster.Consensus.Raft;
using DotNext.Net.Cluster.Consensus.Raft.Commands;
using DotNext.Net.Cluster.Consensus.Raft.StateMachine;
using DotNextClusterApp.Commands;
using Microsoft.Extensions.Hosting;

namespace DotNextClusterApp;

internal sealed class DataModifier(IRaftCluster cluster, StateMachine stateMachine) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextOrderId = 1L;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            if (cluster.LeadershipToken.IsCancellationRequested) continue;
            
            try
            {
                if (nextOrderId != 1L)
                    Console.WriteLine($"Last Order: {stateMachine.Orders[nextOrderId - 1]}");
                
                var command = new UpsetOrderCommand() { OrderId = nextOrderId, ProductId = 1, Quantity = 10 * nextOrderId, Price = 100  * nextOrderId };
                var logEntry = new LogEntry<UpsetOrderCommand>() { Term = cluster.Term, Command = command };
                await cluster.ReplicateAsync(logEntry, stoppingToken);
                
                nextOrderId++;
            }
            catch (Exception e)
            {
                Console.WriteLine("Unexpected error {0}", e);
            }
        }
    }
}
