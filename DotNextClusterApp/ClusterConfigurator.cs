using DotNext.Net.Cluster;
using DotNext.Net.Cluster.Consensus.Raft;
using Serilog;
using System.Diagnostics;

namespace DotNextClusterApp;

internal sealed class ClusterConfigurator : IClusterMemberLifetime
{
    internal static void LeaderChanged(ICluster cluster, IClusterMember? leader)
    {
        Debug.Assert(cluster is IRaftCluster);
        var term = ((IRaftCluster)cluster).Term;
        var timeout = ((IRaftCluster)cluster).ElectionTimeout;
        
        if (leader is null)
            Log.Warning("Consensus cannot be reached");
        else
            Log.Information("New cluster leader is elected. Leader address is {LeaderEndPoint}", leader.EndPoint);
        
        Log.Information("Term of local cluster member is {Term}. Election timeout {ElectionTimeout}", term, timeout);
    }

    public void OnStart(IRaftCluster cluster, IDictionary<string, string> metadata)
    {
        cluster.LeaderChanged += LeaderChanged;
    }

    public void OnStop(IRaftCluster cluster)
    {
        cluster.LeaderChanged -= LeaderChanged;
    }
}