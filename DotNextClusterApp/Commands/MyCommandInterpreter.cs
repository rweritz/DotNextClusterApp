using DotNext.Net.Cluster.Consensus.Raft.Commands;
using DotNextClusterApp.Model;

namespace DotNextClusterApp.Commands;

public class MyCommandInterpreter : CommandInterpreter
{
    [CommandHandler]
    public ValueTask UpsertOrderAsync(UpsetOrderCommand command, IDictionary<long, Order> orders, CancellationToken token)
    {
        var order = new Order
        {
            Id = command.OrderId,
            ProductId = command.ProductId,
            Quantity = command.Quantity,
            Price = command.Price
        };
        
        orders.Add(order.Id, order);

        return ValueTask.CompletedTask;
    }

    [CommandHandler]
    public ValueTask WithdrawOrderAsync(WithdrawOrderCommand command, IDictionary<long, Order> orders, CancellationToken token)
    {
        orders.Remove(command.OrderId);
        
        return ValueTask.CompletedTask;
    }
}