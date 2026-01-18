using DotNext.IO;
using DotNext.Net.Cluster.Consensus.Raft.Commands;
using DotNext.Runtime.Serialization;
using ProtoBuf;

namespace DotNextClusterApp.Commands;

[ProtoContract]
public struct WithdrawOrderCommand : ICommand<WithdrawOrderCommand>
{
    public static int Id => 1;
    
    [ProtoMember(1)]
    public long OrderId { get; init; }

    public long? Length { get; }

    public async ValueTask WriteToAsync<TWriter>(TWriter writer, CancellationToken token)
        where TWriter : notnull, IAsyncBinaryWriter
    {
        using var stream = new MemoryStream();
        Serializer.Serialize(stream, this);
        stream.Position = 0;
        await writer.CopyFromAsync(stream, token: token);
    }

    public static async ValueTask<WithdrawOrderCommand> ReadFromAsync<TReader>(TReader reader, CancellationToken token)
        where TReader : notnull, IAsyncBinaryReader
    {
        using var stream = new MemoryStream();
        await reader.CopyToAsync(stream, token: token);
        stream.Position = 0;
        return Serializer.Deserialize<WithdrawOrderCommand>(stream);
    }
}