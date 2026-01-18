# DotNextClusterApp

A distributed order management system demonstrating **Raft consensus** using the [DotNext](https://dotnet.github.io/dotNext/) library, orchestrated with [.NET Aspire](https://aspire.dev/).

## Overview

This project implements a 3-node Raft cluster that provides:
- **Leader election** with automatic failover
- **Log replication** across all nodes
- **Persistent state machine** with snapshot support
- **Linearizable reads** using read barriers

The application manages orders through a distributed state machine where write operations are replicated via the Raft consensus protocol.

## Architecture

```
┌─────────────────┐     ┌─────────────────┐     ┌─────────────────┐
│  cluster-node1  │────▶│  cluster-node2  │────▶│  cluster-node3  │
│   (port 3262)   │◀────│   (port 3263)   │◀────│   (port 3264)   │
│                 │     │                 │     │                 │
│  StateMachine   │     │  StateMachine   │     │  StateMachine   │
│  (WAL + State)  │     │  (WAL + State)  │     │  (WAL + State)  │
└─────────────────┘     └─────────────────┘     └─────────────────┘
         │                       │                       │
         └───────────────────────┼───────────────────────┘
                                 │
                        Raft Consensus (HTTPS)
```

## Tech Stack

| Component | Technology | Version |
|-----------|------------|---------|
| Runtime | .NET | 10.0 |
| Consensus | DotNext.AspNetCore.Cluster | 5.26.1 |
| Orchestration | .NET Aspire | 13.1.0 |
| Serialization | protobuf-net | 3.2.56 |
| Testing | xUnit + FluentAssertions | 2.9.3 / 8.8.0 |

## Project Structure

```
DotNextClusterApp/
├── DotNextClusterApp/              # Main cluster node application
│   ├── Commands/                   # Raft commands (UpsetOrder, WithdrawOrder)
│   ├── Model/                      # Domain models (Order)
│   ├── StateMachine.cs             # Raft state machine with snapshot support
│   ├── ClusterConfigurator.cs      # Cluster lifecycle hooks
│   ├── DataModifier.cs             # Background service for demo data
│   └── Program.cs                  # Application entry point
├── DotNextClusterApp.AppHost/      # Aspire orchestration
├── DotNextClusterApp.ServiceDefaults/  # Shared service configuration
└── DotNextClusterApp.Tests/        # Unit tests
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [.NET Aspire workload](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/setup-tooling)

## Getting Started

### Using .NET Aspire (Recommended)

1. Clone the repository
2. Run the AppHost project:
   ```bash
   dotnet run --project DotNextClusterApp.AppHost
   ```
3. Open the Aspire Dashboard (URL shown in console output)
4. All 3 cluster nodes will start automatically

### Manual Startup

Run each node in a separate terminal:

```bash
# Terminal 1
dotnet run --project DotNextClusterApp -- 3262 node1

# Terminal 2
dotnet run --project DotNextClusterApp -- 3263 node2

# Terminal 3
dotnet run --project DotNextClusterApp -- 3264 node3
```

## API Endpoints

Each node exposes the following HTTP endpoints:

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/orders` | Get current order count (linearizable read) |
| GET | `/leader` | Get current leader information |
| PUT | `/orders/{id}` | Create/update an order (redirects to leader) |
| DELETE | `/orders/{id}` | Delete an order (redirects to leader) |

### Example

```bash
# Check leader status
curl https://localhost:3262/leader --insecure

# Get orders (from any node)
curl https://localhost:3263/orders --insecure

# Create an order (will redirect to leader if needed)
curl -X PUT https://localhost:3264/orders/1 --insecure
```

## Key Concepts

### Raft Consensus
- **Leader Election**: Nodes elect a leader using randomized election timeouts (150-1000ms)
- **Log Replication**: The leader replicates commands to followers before committing
- **Safety**: Only committed entries are applied to the state machine

### State Machine
- Stores orders in an in-memory dictionary
- Persists state using DotNext's Write-Ahead Log (WAL)
- Supports incremental snapshots using Protobuf serialization

### Commands
- `UpsetOrderCommand`: Creates or updates an order
- `WithdrawOrderCommand`: Removes an order

## Configuration

Raft configuration parameters (in `Program.cs`):

| Parameter | Value | Description |
|-----------|-------|-------------|
| lowerElectionTimeout | 150ms | Minimum election timeout |
| upperElectionTimeout | 1000ms | Maximum election timeout |
| requestTimeout | 10 min | HTTP request timeout |
| coldStart | false | Nodes wait for cluster formation |

## Testing

Run the unit tests:

```bash
dotnet test
```

Tests cover command serialization round-trips using DotNext's binary reader/writer interfaces.

## Cleanup

To reset the persistent state:

```powershell
# From DotNextClusterApp directory
./cleanup-nodes.ps1
```

Or manually delete the `node1`, `node2`, `node3` directories.

## References

- [DotNext Raft Documentation](https://dotnet.github.io/dotNext/features/cluster/raft.html)
- [.NET Aspire Documentation](https://learn.microsoft.com/en-us/dotnet/aspire/)
- [Raft Consensus Algorithm](https://raft.github.io/)

## License

[Add your license here]
