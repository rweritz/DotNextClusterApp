# AGENT.md - AI Agent Instructions

This document provides guidance for AI agents working on the DotNextClusterApp codebase.

## Project Overview

This is a **distributed Raft consensus cluster** application built with:
- **DotNext.AspNetCore.Cluster** (v5.26.1) - Raft consensus implementation
- **.NET Aspire** (v13.1.0) - Local development orchestration
- **protobuf-net** - Binary serialization for commands and snapshots

## Solution Structure

```
DotNextClusterApp.slnx
├── DotNextClusterApp/              # Main application (net10.0)
├── DotNextClusterApp.AppHost/      # Aspire orchestrator (net10.0)
├── DotNextClusterApp.ServiceDefaults/  # Shared configs (net10.0)
└── DotNextClusterApp.Tests/        # Unit tests (net10.0)
```

## Key Files and Their Purposes

| File | Purpose |
|------|---------|
| `DotNextClusterApp/Program.cs` | Entry point, Raft cluster configuration, HTTP endpoints |
| `DotNextClusterApp/StateMachine.cs` | Raft state machine, command interpretation, snapshots |
| `DotNextClusterApp/Commands/*.cs` | CQRS commands implementing `ICommand<T>` |
| `DotNextClusterApp/ClusterConfigurator.cs` | Cluster lifecycle event handlers |
| `DotNextClusterApp/DataModifier.cs` | Background service that creates test data on leader |
| `DotNextClusterApp.AppHost/AppHost.cs` | Aspire distributed app definition |

## Development Guidelines

### Running the Application
- **Preferred**: Run via Aspire AppHost for automatic orchestration of all 3 nodes
- **Alternative**: Run nodes manually with port and storage directory arguments

### Code Patterns

#### Adding New Commands
1. Create a new command struct in `Commands/` implementing DotNext's command pattern:
   ```csharp
   [Command<StateMachine>(CommandId = N)]
   public readonly struct MyCommand : ICommand<MyCommand>
   {
       // Use Protobuf for serialization
       public static async ValueTask ReadFromAsync<TReader>(TReader reader, ...) { }
       public async ValueTask WriteToAsync<TWriter>(TWriter writer, ...) { }
   }
   ```
2. Register the handler in `StateMachine` constructor using `CommandInterpreter.Builder`
3. Add corresponding handler in the snapshot builder if state needs snapshotting

#### Modifying State Machine
- The `StateMachine` class extends `MemoryBasedStateMachine` from DotNext
- Override `ApplyAsync` to handle log entries
- Override `CreateSnapshotBuilder` for custom snapshot logic
- State is stored in `_orders` dictionary

### Important DotNext Concepts

1. **Commands must have unique IDs** - `UpsetOrderCommand` is ID 0, `WithdrawOrderCommand` is ID 1
2. **Serialization uses protobuf-net** - All commands and models need `[ProtoContract]` and `[ProtoMember]` attributes
3. **Leader redirection** - Write operations automatically redirect to the leader via HTTP 307
4. **Read barriers** - Use `cluster.ApplyReadBarrierAsync()` for linearizable reads

### Cluster Configuration

The cluster is configured with static membership (3 nodes):
- `https://localhost:3262`
- `https://localhost:3263`
- `https://localhost:3264`

Configuration is in-memory (not production-ready). For production, use `UsePersistentConfigurationStorage`.

### Testing

- Tests are in `DotNextClusterApp.Tests/`
- Use `DotNext.IO.PoolingBufferWriter<byte>` for command serialization tests
- Focus on command serialization round-trips

### Build & Run Commands

```bash
# Build all
dotnet build

# Run with Aspire
dotnet run --project DotNextClusterApp.AppHost

# Run tests
dotnet test

# Run single node manually
dotnet run --project DotNextClusterApp -- 3262 node1
```

### Common Issues

1. **Certificate errors**: The app uses a self-signed certificate (`node.pfx` with password "1234"). Use `--insecure` with curl or configure SSL validation bypass.

2. **Port conflicts**: Ensure ports 3262-3264 are available before starting.

3. **Stale state**: Run `cleanup-nodes.ps1` or delete node1/node2/node3 directories to reset WAL.

4. **Election timeouts**: If nodes can't elect a leader, check network connectivity and ensure all 3 nodes are running.

## Dependencies

### NuGet Packages (Main App)
- `DotNext.AspNetCore.Cluster` (5.26.1)
- `DotNext.Net.Cluster` (5.26.1)
- `protobuf-net` (3.2.56)

### NuGet Packages (Tests)
- `xunit` (2.9.3)
- `FluentAssertions` (8.8.0)
- `DotNext.IO` (5.26.1)

## Coding Standards and Conventions

This project follows the standard [.NET coding conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions) and [Framework Design Guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/).

### Naming Conventions

| Element | Convention | Example |
|---------|------------|---------|
| Namespaces | PascalCase | `DotNextClusterApp.Commands` |
| Classes | PascalCase | `StateMachine`, `ClusterConfigurator` |
| Interfaces | IPascalCase | `ICommand<T>`, `IHttpMessageHandlerFactory` |
| Methods | PascalCase | `HandleUpsertOrderAsync`, `ApplyAsync` |
| Properties | PascalCase | `Orders`, `OrderId` |
| Private fields | _camelCase | `_interpreter`, `_orders` |
| Constants | PascalCase | `LogLocation` |
| Parameters | camelCase | `command`, `token` |
| Local variables | camelCase | `order`, `logEntry` |
| Async methods | Suffix with `Async` | `WriteToAsync`, `ReadFromAsync` |

### Code Style

- **Use `var`** when the type is obvious from the right side of the assignment
- **Use explicit types** when clarity is needed
- **Use file-scoped namespaces** (e.g., `namespace DotNextClusterApp;`)
- **Use primary constructors** where appropriate
- **Use expression-bodied members** for single-line methods/properties
- **Use `readonly struct`** for immutable value types (commands)
- **Use `sealed`** on classes not designed for inheritance

### Formatting

- **Indentation**: 4 spaces (no tabs)
- **Braces**: Opening brace on same line (K&R style for simple statements)
- **Line length**: Keep lines under 120 characters when practical
- **Blank lines**: One blank line between methods, two between sections
- **Using directives**: At the top of the file, sorted alphabetically, System namespaces first

### Async/Await Patterns

```csharp
// Prefer ValueTask for high-performance paths
private ValueTask HandleUpsertOrderAsync(UpsetOrderCommand command, CancellationToken token)
{
    // Synchronous work
    _orders[command.OrderId] = order;
    return ValueTask.CompletedTask;
}

// Use Task for actual async operations
public async Task<Result> ProcessAsync(CancellationToken token)
{
    await SomeAsyncOperation(token);
    return result;
}
```

### Null Handling

- Use nullable reference types (`#nullable enable` is default in .NET 6+)
- Use null-conditional operators (`?.`, `??`) appropriately
- Validate arguments at public API boundaries
- Prefer `is null` / `is not null` over `== null` / `!= null`

### XML Documentation

- Document all public APIs with XML comments
- Include `<summary>`, `<param>`, `<returns>`, and `<exception>` where applicable
- Use `<inheritdoc/>` when overriding documented base members

```csharp
/// <summary>
/// Gets the current orders dictionary (read-only access for queries).
/// </summary>
public IReadOnlyDictionary<long, Order> Orders => _orders;
```

### Error Handling

- Use specific exception types
- Include meaningful exception messages
- Use `CancellationToken` for cancellable operations
- Don't catch `Exception` unless re-throwing or logging at top level

### Testing Conventions

- Test class names: `{ClassName}Tests` (e.g., `UpsetOrderCommandTests`)
- Test method names: `{Method}_{Scenario}_{ExpectedResult}` or descriptive names
- Use `[Fact]` for single test cases, `[Theory]` with `[InlineData]` for parameterized tests
- Use FluentAssertions for readable assertions: `result.Should().Be(expected)`

```csharp
[Fact]
public async Task ReadFromAsync_WithValidData_DeserializesCorrectly()
{
    // Arrange
    var command = new UpsetOrderCommand { OrderId = 1, ProductId = 100 };
    
    // Act
    var result = await RoundTripSerialize(command);
    
    // Assert
    result.OrderId.Should().Be(1);
    result.ProductId.Should().Be(100);
}
```

### Project-Specific Conventions

1. **Command IDs must be sequential** - When adding new commands, use the next available ID
2. **Protobuf member numbers must be stable** - Never change `[ProtoMember(N)]` numbers after release
3. **State machine handlers should be idempotent** - Commands may be replayed during recovery
4. **Use `internal` visibility** for types not needed outside the assembly
5. **Prefer `readonly` fields and structs** for immutable data

## External Documentation

- [DotNext Raft](https://dotnet.github.io/dotNext/features/cluster/raft.html)
- [DotNext WAL](https://dotnet.github.io/dotNext/features/cluster/wal.html)
- [.NET Aspire](https://learn.microsoft.com/en-us/dotnet/aspire/)
- [C# Coding Conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- [Framework Design Guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/)
