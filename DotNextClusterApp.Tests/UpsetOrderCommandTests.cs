using DotNext.Buffers;
using DotNext.IO;
using DotNextClusterApp.Commands;
using FluentAssertions;

namespace DotNextClusterApp.Tests;

public class UpsetOrderCommandTests
{
    private static async Task<TCommand> RoundTripAsync<TCommand>(TCommand command,
        Func<TCommand, IAsyncBinaryWriter, CancellationToken, ValueTask> writeFunc,
        Func<IAsyncBinaryReader, CancellationToken, ValueTask<TCommand>> readFunc)
    {
        using var buffer = new PoolingBufferWriter<byte>();
        await writeFunc(command, IAsyncBinaryWriter.Create(buffer), CancellationToken.None);

        var reader = IAsyncBinaryReader.Create(buffer.WrittenMemory);
        return await readFunc(reader, CancellationToken.None);
    }

    [Fact]
    public async Task WriteToAsync_And_ReadFromAsync_ShouldRoundTrip()
    {
        // Arrange
        var originalCommand = new UpsetOrderCommand
        {
            OrderId = 123,
            ProductId = 456,
            Quantity = 789,
            Price = 1000
        };

        // Act
        var deserializedCommand = await RoundTripAsync(
            originalCommand,
            static (cmd, writer, token) => cmd.WriteToAsync(writer, token),
            UpsetOrderCommand.ReadFromAsync);

        // Assert
        deserializedCommand.OrderId.Should().Be(originalCommand.OrderId);
        deserializedCommand.ProductId.Should().Be(originalCommand.ProductId);
        deserializedCommand.Quantity.Should().Be(originalCommand.Quantity);
        deserializedCommand.Price.Should().Be(originalCommand.Price);
    }

    [Fact]
    public async Task WriteToAsync_And_ReadFromAsync_ShouldHandleZeroValues()
    {
        // Arrange
        var originalCommand = new UpsetOrderCommand
        {
            OrderId = 0,
            ProductId = 0,
            Quantity = 0,
            Price = 0
        };

        // Act
        var deserializedCommand = await RoundTripAsync(
            originalCommand,
            static (cmd, writer, token) => cmd.WriteToAsync(writer, token),
            UpsetOrderCommand.ReadFromAsync);

        // Assert
        deserializedCommand.OrderId.Should().Be(0);
        deserializedCommand.ProductId.Should().Be(0);
        deserializedCommand.Quantity.Should().Be(0);
        deserializedCommand.Price.Should().Be(0);
    }

    [Fact]
    public async Task WriteToAsync_And_ReadFromAsync_ShouldHandleLargeValues()
    {
        // Arrange
        var originalCommand = new UpsetOrderCommand
        {
            OrderId = long.MaxValue,
            ProductId = int.MaxValue,
            Quantity = long.MaxValue,
            Price = long.MaxValue
        };

        // Act
        var deserializedCommand = await RoundTripAsync(
            originalCommand,
            static (cmd, writer, token) => cmd.WriteToAsync(writer, token),
            UpsetOrderCommand.ReadFromAsync);

        // Assert
        deserializedCommand.OrderId.Should().Be(long.MaxValue);
        deserializedCommand.ProductId.Should().Be(int.MaxValue);
        deserializedCommand.Quantity.Should().Be(long.MaxValue);
        deserializedCommand.Price.Should().Be(long.MaxValue);
    }

    [Fact]
    public async Task WriteToAsync_And_ReadFromAsync_ShouldHandleNegativeValues()
    {
        // Arrange
        var originalCommand = new UpsetOrderCommand
        {
            OrderId = -100,
            ProductId = -200,
            Quantity = -300,
            Price = -400
        };

        // Act
        var deserializedCommand = await RoundTripAsync(
            originalCommand,
            static (cmd, writer, token) => cmd.WriteToAsync(writer, token),
            UpsetOrderCommand.ReadFromAsync);

        // Assert
        deserializedCommand.OrderId.Should().Be(-100);
        deserializedCommand.ProductId.Should().Be(-200);
        deserializedCommand.Quantity.Should().Be(-300);
        deserializedCommand.Price.Should().Be(-400);
    }
}

