using System.Text.Json.Serialization.Metadata;
using DotNext.IO;
using DotNext.Net.Cluster.Consensus.Raft;
using DotNext.Runtime.Serialization;
using DotNext.Text.Json;
using ProtoBuf;

namespace DotNextClusterApp.Model;

[ProtoContract]
public class Order
{
    [ProtoMember(1)]
    public long Id { get; set; }
    
    [ProtoMember(2)]
    public int ProductId { get; set; }
    
    [ProtoMember(3)]
    public long Quantity { get; set; }
    
    [ProtoMember(4)]
    public long Price { get; set; }

    public override string ToString()
    {
        return $"Order(Id={Id}, ProductId={ProductId}, Quantity={Quantity}, Price={Price})";
    }
}