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

# Run with Aspire CLI (preferred)
aspire run

# Run tests
dotnet test

# Run single node manually
dotnet run --project DotNextClusterApp -- 3262 node1
```

## Aspire Orchestration

This repository uses **.NET Aspire** as the orchestrator for the entire application. Aspire handles configuring dependencies, building, and running the application. The resources that make up the application are defined in `AppHost.cs` including application code and external dependencies.

### General Recommendations for Working with Aspire

1. **Before making any changes**, always run the apphost using `aspire run` and inspect the state of resources to make sure you are building from a known state.
2. Changes to the `AppHost.cs` file will require a restart of the application to take effect.
3. Make changes incrementally and run the aspire application using the `aspire run` command to validate changes.
4. Use the Aspire MCP tools to check the status of resources and debug issues.
5. **Avoid persistent containers** early during development to prevent state management issues when restarting the app.

### Running with Aspire

To run the application:

```bash
aspire run
```

If there is already an instance of the application running, it will prompt to stop the existing instance. You only need to restart the application if code in `AppHost.cs` is changed, but if you experience problems it can be useful to reset everything to the starting state.

### Aspire MCP Tools

When using Aspire MCP tools, the following capabilities are available:

| Tool | Purpose |
|------|---------|
| **list resources** | Check the status of resources defined in the app model |
| **execute resource command** | Restart resources or perform other actions |
| **list integrations** | Get available integrations with current versions |
| **get integration docs** | Fetch documentation for specific integrations |
| **list structured logs** | Get details about structured logs for debugging |
| **list console logs** | Get details about console logs for debugging |
| **list traces** | Get details about distributed traces |
| **list trace structured logs** | Get logs related to a specific trace |
| **select apphost** | Switch between multiple app hosts in a workspace |
| **list apphosts** | Get details about active app hosts |

### Debugging with Aspire

Aspire captures rich logs and telemetry for all resources. When debugging issues:

1. Use **list structured logs** to get structured log details
2. Use **list console logs** to get console output
3. Use **list traces** to examine distributed traces
4. Use **list trace structured logs** to correlate logs with traces

### Adding Integrations

When adding a resource to the app model:

1. First use the **list integrations** tool to get current versions of available integrations
2. Try to use integration versions that align with the `Aspire.AppHost.Sdk` version
3. Use the **get integration docs** tool to fetch the latest documentation
4. Follow the documentation links for additional guidance

### Updating Aspire

To update the Aspire apphost:

```bash
aspire update
```

This updates the apphost and some Aspire-specific packages in referenced projects. You may need to manually update other packages for compatibility. Consider using `dotnet-outdated`:

```bash
# Install the tool
dotnet tool install --global dotnet-outdated-tool

# Check for outdated packages
dotnet-outdated
```

### Important Aspire Notes

- **The Aspire workload is obsolete** - Never attempt to install or use the Aspire workload
- **Prefer official documentation** when available:
  - https://aspire.dev
  - https://learn.microsoft.com/dotnet/aspire
  - https://nuget.org (for integration package details)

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
