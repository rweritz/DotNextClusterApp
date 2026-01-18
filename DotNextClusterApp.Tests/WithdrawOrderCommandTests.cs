using DotNext.Buffers;
using DotNext.IO;
using DotNextClusterApp.Commands;
using FluentAssertions;

namespace DotNextClusterApp.Tests;

public class WithdrawOrderCommandTests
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
        var originalCommand = new WithdrawOrderCommand
        {
            OrderId = 123
        };

        // Act
        var deserializedCommand = await RoundTripAsync(
            originalCommand,
            static (cmd, writer, token) => cmd.WriteToAsync(writer, token),
            WithdrawOrderCommand.ReadFromAsync);

        // Assert
        deserializedCommand.OrderId.Should().Be(originalCommand.OrderId);
    }

    [Fact]
    public async Task WriteToAsync_And_ReadFromAsync_ShouldHandleZeroValue()
    {
        // Arrange
        var originalCommand = new WithdrawOrderCommand
        {
            OrderId = 0
        };

        // Act
        var deserializedCommand = await RoundTripAsync(
            originalCommand,
            static (cmd, writer, token) => cmd.WriteToAsync(writer, token),
            WithdrawOrderCommand.ReadFromAsync);

        // Assert
        deserializedCommand.OrderId.Should().Be(0);
    }

    [Fact]
    public async Task WriteToAsync_And_ReadFromAsync_ShouldHandleLargeValue()
    {
        // Arrange
        var originalCommand = new WithdrawOrderCommand
        {
            OrderId = long.MaxValue
        };

        // Act
        var deserializedCommand = await RoundTripAsync(
            originalCommand,
            static (cmd, writer, token) => cmd.WriteToAsync(writer, token),
            WithdrawOrderCommand.ReadFromAsync);

        // Assert
        deserializedCommand.OrderId.Should().Be(long.MaxValue);
    }

    [Fact]
    public async Task WriteToAsync_And_ReadFromAsync_ShouldHandleNegativeValue()
    {
        // Arrange
        var originalCommand = new WithdrawOrderCommand
        {
            OrderId = -999
        };

        // Act
        var deserializedCommand = await RoundTripAsync(
            originalCommand,
            static (cmd, writer, token) => cmd.WriteToAsync(writer, token),
            WithdrawOrderCommand.ReadFromAsync);

        // Assert
        deserializedCommand.OrderId.Should().Be(-999);
    }

    [Fact]
    public async Task WriteToAsync_And_ReadFromAsync_ShouldHandleMinValue()
    {
        // Arrange
        var originalCommand = new WithdrawOrderCommand
        {
            OrderId = long.MinValue
        };

        // Act
        var deserializedCommand = await RoundTripAsync(
            originalCommand,
            static (cmd, writer, token) => cmd.WriteToAsync(writer, token),
            WithdrawOrderCommand.ReadFromAsync);

        // Assert
        deserializedCommand.OrderId.Should().Be(long.MinValue);
    }
}

