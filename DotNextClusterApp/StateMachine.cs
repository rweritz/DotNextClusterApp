using DotNext.IO;
using DotNext.Net.Cluster.Consensus.Raft;
using DotNext.Net.Cluster.Consensus.Raft.Commands;
using DotNextClusterApp.Commands;
using DotNextClusterApp.Model;
using Microsoft.Extensions.Configuration;
using ProtoBuf;
using Serilog;

namespace DotNextClusterApp;

internal sealed class StateMachine : MemoryBasedStateMachine
{
    internal const string LogLocation = "logLocation";
    
    private readonly CommandInterpreter _interpreter;
    private Dictionary<long, Order> _orders = new();

    public StateMachine(string path)
        : base(path, 50, new Options 
        { 
            InitialPartitionSize = 50 * 8, 
            UseCaching = true,
            CompactionMode = CompactionMode.Foreground  // Run compaction in parallel with commit process
        }) 
    {
        _interpreter = new CommandInterpreter.Builder()
            .Add<UpsetOrderCommand>(HandleUpsertOrderAsync)
            .Add<WithdrawOrderCommand>(HandleWithdrawOrderAsync)
            .Build();
    }
    
    public StateMachine(IConfiguration config)
        : this(config[LogLocation] ?? string.Empty)
    {
    }

    /// <summary>
    /// Gets the current orders dictionary (read-only access for queries).
    /// </summary>
    public IReadOnlyDictionary<long, Order> Orders => _orders;

    #region Command Handlers

    private ValueTask HandleUpsertOrderAsync(UpsetOrderCommand command, CancellationToken token)
    {
        var order = new Order
        {
            Id = command.OrderId,
            ProductId = command.ProductId,
            Quantity = command.Quantity,
            Price = command.Price
        };
        
        _orders[order.Id] = order;
        Log.Information("Order applied: {Order}", order);
        return ValueTask.CompletedTask;
    }

    private ValueTask HandleWithdrawOrderAsync(WithdrawOrderCommand command, CancellationToken token)
    {
        _orders.Remove(command.OrderId);
        Log.Information("Order withdrawn: {OrderId}", command.OrderId);
        return ValueTask.CompletedTask;
    }

    #endregion

    #region State Machine Overrides

    protected override async ValueTask ApplyAsync(LogEntry entry)
    {
        // Check if this is a snapshot entry
        if (entry.IsSnapshot)
        {
            await using var stream = new MemoryStream();
            await entry.WriteToAsync(stream);
            stream.Position = 0;
            
            var snapshotData = Serializer.Deserialize<OrdersSnapshot>(stream);
            _orders = snapshotData?.Orders ?? new Dictionary<long, Order>();
        }
        else if (entry.Length > 0)
        {
            await _interpreter.InterpretAsync(entry);
        }
    }

    protected override SnapshotBuilder CreateSnapshotBuilder(in SnapshotBuilderContext context)
        => new SimpleSnapshotBuilder(context);

    #endregion

    #region Snapshot Builder

    private sealed class SimpleSnapshotBuilder : IncrementalSnapshotBuilder
    {
        private readonly CommandInterpreter _interpreter;
        private readonly Dictionary<long, Order> _snapshotOrders = new();

        internal SimpleSnapshotBuilder(in SnapshotBuilderContext context)
            : base(context)
        {
            // Create a separate interpreter for snapshot building
            _interpreter = new CommandInterpreter.Builder()
                .Add<UpsetOrderCommand>(HandleUpsertAsync)
                .Add<WithdrawOrderCommand>(HandleWithdrawAsync)
                .Build();
        }

        private ValueTask HandleUpsertAsync(UpsetOrderCommand command, CancellationToken token)
        {
            _snapshotOrders[command.OrderId] = new Order
            {
                Id = command.OrderId,
                ProductId = command.ProductId,
                Quantity = command.Quantity,
                Price = command.Price
            };
            return ValueTask.CompletedTask;
        }

        private ValueTask HandleWithdrawAsync(WithdrawOrderCommand command, CancellationToken token)
        {
            _snapshotOrders.Remove(command.OrderId);
            return ValueTask.CompletedTask;
        }

        protected override async ValueTask ApplyAsync(LogEntry entry)
        {
            if (entry.Length > 0)
            {
                await _interpreter.InterpretAsync(entry);
            }
        }

        public override async ValueTask WriteToAsync<TWriter>(TWriter writer, CancellationToken token)
        {
            var snapshot = new OrdersSnapshot { Orders = _snapshotOrders };
            await using var stream = new MemoryStream();
            Serializer.Serialize(stream, snapshot);
            stream.Position = 0;
            await writer.CopyFromAsync(stream, token: token);
        }
    }

    #endregion
}

/// <summary>
/// Wrapper class for serializing the orders dictionary to a snapshot.
/// </summary>
[ProtoContract]
internal sealed class OrdersSnapshot
{
    [ProtoMember(1)]
    public Dictionary<long, Order>? Orders { get; set; }
}