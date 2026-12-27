# Aspire Host with OpenTelemetry and Nuru REPL Sample

This sample demonstrates a Nuru CLI/REPL application sending telemetry (traces, metrics, structured logs) to an OpenTelemetry-compatible dashboard.

## File-Based Apps (Runfiles)

Both the AppHost and NuruClient are implemented as **.NET file-based apps** (runfiles) - single `.cs` files that run directly without a `.csproj`:

```bash
cd samples/aspire-otel

# Run the AppHost (discovers apphost.cs in this directory, or use --apphost ./apphost.cs)
aspire run

# Run the NuruClient standalone (in a separate terminal)
./nuru-client.cs --interactive
```

Both runfiles use the same shebang (no launch profile):

```
#!/usr/bin/env -S dotnet --
```

`Properties/launchSettings.json` is an optional helper for standalone OTLP via `dotnet run --launch-profile …` (see Shared Launch Settings).

## IHostApplicationBuilder Integration

**Nuru 3.0**: `NuruAppBuilder` implements `IHostApplicationBuilder`, enabling seamless integration with Aspire and other .NET ecosystem extensions:

```csharp
// NuruAppBuilder implements IHostApplicationBuilder!
NuruAppBuilder builder = NuruApp.CreateBuilder(args, options);

// Aspire-style extension methods work directly.
// You can write your own extensions targeting IHostApplicationBuilder:
builder.AddMyCustomDefaults();  // Uses builder.Logging, builder.Services, etc.
```

This means any extension method targeting `IHostApplicationBuilder` (like Aspire's `AddAppDefaults()`) works with Nuru out of the box.

---

## Architecture

```
┌─────────────────────────────────────────────────┐
│ Aspire AppHost (apphost.cs)                     │
│  └─ Dashboard (http://localhost:15186)          │
│       ├─ OTLP receiver (port 19034)             │
│       └─ Terminal view (WithTerminal PTY)       │
└─────────────────────────────────────────────────┘
          ▲                         ▲
          │ OTLP                    │ PTY attach
          │                         │
┌─────────────────────┐   ┌─────────────────────┐
│ Aspire-launched     │   │ aspire terminal     │
│ nuruclient REPL     │   │ attach nuruclient   │
│ --interactive       │   │ (or dashboard)      │
└─────────────────────┘   └─────────────────────┘
```

---

## Running the Sample

### Prerequisites

- .NET 11 SDK
- Aspire CLI (`dotnet tool install -g aspire`)
- Aspire 13.5+ (SDK + hosting packages on the same train; do not mix 13.4)

### Step 1: Start Aspire Host

```bash
cd samples/aspire-otel
aspire run
# or: ./apphost.cs
```

Output:
```
     AppHost:  apphost.cs
   Dashboard:  http://localhost:15186/login?t=<token>
        Logs:  ~/.aspire/cli/logs/apphost-<pid>-<timestamp>.log

               Press CTRL+C to stop the apphost and exit.
```

This:
- Starts the Aspire Dashboard (URL shown with auth token)
- Launches NuruClient in REPL mode under a PTY (`WithTerminal` + `--interactive`)
- Opens OTLP receiver on port 19034

### Step 2: Attach to the REPL

Dashboard: open `nuruclient` Console Logs and switch to **Terminal** (default while Running). No extra config required.

CLI attach (`aspire terminal attach` / `ps`) needs the feature flag once:

```bash
aspire config set features.terminalCommandsEnabled true
aspire terminal attach nuruclient
```

Standalone (no AppHost) still works:

```bash
cd samples/aspire-otel
./nuru-client.cs --interactive
```

### Step 3: Interact with the REPL

```
otel> greet Alice
otel> work 500
otel> status
otel> config
```

Each command sends telemetry to the AppHost dashboard. Check:
- **Traces**: See command execution spans with timing
- **Structured Logs**: See log entries with semantic properties
- **Resources**: See `nuruclient` (Aspire-launched REPL; OTLP injected by AppHost). A standalone session shows as `nuru-repl-client` only when started with `dotnet run --launch-profile AppHost`.

---

## Key Concepts

### Aspire C# App Registration

The AppHost registers NuruClient as a managed C# file-based app:

```csharp
#!/usr/bin/env -S dotnet --
#:sdk Aspire.AppHost.Sdk@13.6.4
#:property NoWarn=ASPIRE004;ASPIRECSHARPAPPS001;ASPIRETERMINAL001

#pragma warning disable ASPIRECSHARPAPPS001
#pragma warning disable ASPIRETERMINAL001

var builder = DistributedApplication.CreateBuilder();

builder.AddCSharpApp("nuruclient", "./nuru-client.cs")
  .WithArgs("--", "--interactive")
  .WithTerminal();

await builder.Build().RunAsync();
```

Aspire automatically:
- Allocates a PTY (`WithTerminal`) and shows a live **Terminal** view on the Console page
- Injects `OTEL_EXPORTER_OTLP_ENDPOINT` pointing to the dashboard
- Shows the resource in the dashboard

`AddCSharpApp` launches with `dotnet run --file …`. Pass `--` before app flags so `dotnet run` does not swallow `--interactive` (that name is a `dotnet run` option).

On Aspire's Hex1b PTY, Nuru's line redraw calls `Terminal.GetCursorPosition()` (Unix `ESC[6n`). Delayed DSR replies can leak into `ReadKey` as typed text (`[11;10R` then "Unknown command"). Prompt, ANSI colour, and attach still work; command submit is noisier than a local TTY.

### Shared Launch Settings

`Properties/launchSettings.json` is an optional helper for standalone runs. The runfile shebangs do not select a profile; Aspire also launches `nuruclient` with `--no-launch-profile` and injects OTLP itself. Use a profile explicitly when you want those env vars outside AppHost:

```bash
dotnet run --launch-profile http ./apphost.cs
dotnet run --launch-profile AppHost ./nuru-client.cs
```

```json
{
  "profiles": {
    "http": {
      "environmentVariables": {
        "ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL": "http://localhost:19034",
        ...
      }
    },
    "AppHost": {
      "environmentVariables": {
        "OTEL_EXPORTER_OTLP_ENDPOINT": "http://localhost:19034",
        "OTEL_SERVICE_NAME": "nuru-repl-client"
      }
    }
  }
}
```

- `http` — AppHost dashboard/OTLP URLs for a standalone AppHost launch
- `AppHost` — sets `OTEL_SERVICE_NAME=nuru-repl-client` for a standalone client; unused by the Aspire-managed `nuruclient` resource

### Dual Output Pattern (Console + Telemetry)

Commands use BOTH `Console.WriteLine` for user feedback AND `ILogger<T>` for telemetry:

```csharp
// Console.WriteLine for user feedback (visible in terminal)
Console.WriteLine($"Hello, {request.Name}!");

// ILogger for telemetry (flows to Dashboard via OTLP)
logger.LogInformation("Greeting {Name} at {Timestamp}", request.Name, DateTime.UtcNow);
```

### IHostApplicationBuilder Extensions

NuruAppBuilder implements `IHostApplicationBuilder`, so you can write Aspire-style extensions:

```csharp
// Example: Create your own extension method targeting IHostApplicationBuilder
public static IHostApplicationBuilder AddMyDefaults(this IHostApplicationBuilder builder)
{
    builder.Logging.AddOpenTelemetry(logging => { ... });
    builder.Services.AddOpenTelemetry().WithTracing(tracing =>
    {
        tracing.AddSource(builder.Environment.ApplicationName);
    });
    return builder;
}
```

Note: Nuru's built-in telemetry is configured via `UseTelemetry()` in the fluent builder.

---

## Project Structure

```
AspireHostOtel/
├── apphost.cs              # Aspire Host runfile
├── nuru-client.cs          # Nuru REPL runfile
├── Properties/
│   └── launchSettings.json # Shared launch profiles
└── Overview.md             # This file
```

## Telemetry Data Collected

### Traces

Each command creates a span:
- **Name**: Command class name (e.g., "GreetCommand")
- **Attributes**: `command.type`, `command.name`
- **Duration**: Execution time in ms

### Structured Logs

Log entries include:
- Semantic properties (e.g., `Name`, `Duration`, `MachineName`)
- Trace/span correlation IDs
- Source context (logger category)

### Example Dashboard Query

```
# Find all greetings for "Alice"
Name = "Alice"

# Find slow work commands
Duration > 1000
```

---

## See Also

- [Aspire 13.5 WithTerminal](https://aspire.dev/app-host/with-terminal/)
- [Aspire 13 File-Based App Support](https://aspire.dev/whats-new/aspire-13/#c-file-based-app-support)
- [REPL Demo](../endpoints/10-repl/) - REPL features without telemetry
- [Telemetry Source Generator](../../source/timewarp-nuru-analyzers/generators/emitters/telemetry-emitter.cs) - Source-generated telemetry infrastructure
