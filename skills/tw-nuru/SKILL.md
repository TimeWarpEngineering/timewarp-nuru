---
name: tw-nuru
description: Build CLI applications with TimeWarp.Nuru - a .NET route-based CLI framework with web-style routing, source generators, and AOT support. Use when creating CLI tools, defining commands/queries, adding parameters or options, testing CLI output, or working with TimeWarp.Nuru.
---

# TimeWarp.Nuru

Route-based CLI framework for .NET. Define commands like web routes. Source-generated for AOT compatibility.

**Package:** `TimeWarp.Nuru`
**Repository:** https://github.com/TimeWarpEngineering/timewarp-nuru
**Depends on:** [TimeWarp.Terminal](https://github.com/TimeWarpEngineering/timewarp-terminal) - console abstractions (`IConsole`, `ITerminal`), widgets (panels, tables, rules), ANSI colors, and `TestTerminal` for testable output. Included transitively via the Nuru package. For full Terminal API docs (colors, widgets, builders), fetch the README at https://raw.githubusercontent.com/TimeWarpEngineering/timewarp-terminal/refs/heads/master/README.md

## Reference: Calculator CLI

For a complete working example of a multi-command Nuru CLI, see the [calculator sample](https://github.com/TimeWarpEngineering/timewarp-nuru/tree/master/samples/endpoints/02-calculator). Replicate this folder structure for new CLIs:

```
my-cli/
├── my-cli.cs             # Entry point runfile
├── Directory.Build.props # Includes endpoints/**/*.cs into compilation
├── behaviors/
│   └── *.cs              # Pipeline behaviors
├── endpoints/
│   └── *.cs              # One endpoint class per file
└── services/
    └── *.cs              # Injected services
```

**Key patterns:**
- Entry point runfile with `#:project` directive referencing the Nuru project
- `Directory.Build.props` that glob-includes `endpoints/**/*.cs` and excludes the entry point
- One endpoint class per file in `endpoints/`
- File-scoped namespace in each endpoint file
- `DiscoverEndpoints()` with `.AddRepl(options => { options.AutoStartWhenEmpty = true; })`

## Choose a DSL

Nuru offers two DSLs. Pick one based on your needs:

- **Endpoint DSL (Recommended)**: Class-based with `[NuruRoute]` attribute. Best for testable, structured apps with dependency injection. Scales to large CLIs.
- **Fluent DSL**: Inline lambdas with `Map().WithHandler().AsCommand().Done()`. Best for quick scripts and simple CLIs.

## Endpoint DSL (Recommended)

### Basics

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .DiscoverEndpoints()
  .AddRepl(options =>
  {
    options.AutoStartWhenEmpty = true;
  })
  .Build();

return await app.RunAsync(args);
```

`DiscoverEndpoints()` auto-discovers all classes with `[NuruRoute]`.
When one compilation builds apps in several source files (a multi-file test assembly), analyzer NURU_A003 warns on unfiltered `DiscoverEndpoints()`: each app would get every file's endpoints. Use `Map<TEndpoint>()` there.
Endpoints in a referenced contracts assembly are discovered only after an opt-in: `[assembly: NuruEndpointAssembly(typeof(AnyTypeInIt))]`, or `Map<T>()` for one type. Do not link contract files into the CLI as sources. See `documentation/user/features/neutral-contracts.md`.
The generator intercepts each `RunAsync()` call on an app it can trace to a `Build()` call (a local, a field, or the `Build()` chain itself), in any expression. NURU_I001 warns when it cannot, such as `RunAsync()` on a `NuruApp` parameter, because that call would throw at runtime. NURU_I002 warns when top-level statements discard the exit code. Return it or assert it in tests. <!-- why: task 654 review M4 -->
`UseTelemetry(options => ...)` options are read at compile time: every value (including `OtlpEndpoint`) must be a literal or a `const`. NURU_T001 warns on any other value, which is ignored (`OtlpEndpoint` then falls back to `OTEL_EXPORTER_OTLP_ENDPOINT`); NURU_T002 warns when the argument is not an inline lambda.
`.AddRepl()` enables interactive REPL mode. `AutoStartWhenEmpty = true` starts REPL when no args provided.

### Commands, Queries, and Idempotent Commands

These contracts live in `TimeWarp.Mediator` (15.x), not `TimeWarp.Nuru`. Add `using TimeWarp.Mediator;`. The endpoint's message marker sets the kind; every nested `Handler` implements `IRequestHandler<TEndpoint, T>` and returns `ValueTask<T>`. `ICommandHandler`, `IQueryHandler`, and `IIdempotentCommandHandler` were removed in TimeWarp.Mediator 15.

- **ICommand<T>**: Actions with side effects, NOT safe to retry (deploy, build, delete)
- **IQuery<T>**: Read-only operations, safe to retry (status, greet, version)
- **IIdempotentCommand<T>**: Mutating but safe to retry (set config, PUT/DELETE-style operations)
- Use `Unit` as return type when there's no meaningful return value

### Simple Endpoint

`[NuruRoute]` takes a single literal (e.g. `"greet"`, `"status"`) or empty string (`""` for default route). The analyzer enforces this - multiple words or parameters in `[NuruRoute]` will produce a compile error.

```csharp
[NuruRoute("greet", Description = "Greet someone")]
public sealed class GreetQuery : IQuery<Unit>
{
  [Parameter(Description = "Name of the person to greet")]
  public string Name { get; set; } = string.Empty;

  public sealed class Handler : IRequestHandler<GreetQuery, Unit>
  {
    public ValueTask<Unit> Handle(GreetQuery query, CancellationToken ct)
    {
      Console.WriteLine($"Hello {query.Name}");
      return Unit.ValueTask;
    }
  }
}
```

### Route Examples

`[NuruRouteExample("command", Description = "...")]` (repeatable, `Description` optional) declares a usage example. It renders in an "Examples:" section after Options in `<command> --help`, and as an `examples` array in `--capabilities` JSON. The command text is verbatim - write it exactly as a user would type it after the executable name.

```csharp
[NuruRoute("deploy", Description = "Deploy to an environment")]
[NuruRouteExample("deploy prod", Description = "Deploy to production")]
[NuruRouteExample("deploy staging --dry-run")]
public sealed class DeployCommand : ICommand<Unit> { /* ... */ }
```

### Parameters

When a command has **multiple `[Parameter]` attributes**, each **must** specify an explicit `Order` value (enforced by analyzer NURU_A002). A single parameter does not need `Order`.

```csharp
[NuruRoute("deploy", Description = "Deploy to an environment")]
public sealed class DeployCommand : ICommand<Unit>
{
  [Parameter(Order = 0, Description = "Target environment")]
  public string Env { get; set; } = string.Empty;

  // Optional parameter: use nullable type (string?), NOT IsOptional=true
  [Parameter(Order = 1, Description = "Optional tag to deploy")]
  public string? Tag { get; set; }

  public sealed class Handler : IRequestHandler<DeployCommand, Unit>
  {
    public ValueTask<Unit> Handle(DeployCommand command, CancellationToken ct)
    {
      Console.WriteLine($"Deploying to {command.Env}");
      return Unit.ValueTask;
    }
  }
}
```

### Options (flags and named values)

```csharp
[NuruRoute("build", Description = "Build a project")]
public sealed class BuildCommand : ICommand<Unit>
{
  [Parameter(Description = "Project to build")]
  public string Project { get; set; } = string.Empty;

  [Option("mode", "m", Description = "Build mode (Debug or Release)")]
  public string Mode { get; set; } = "Debug";

  [Option("verbose", "v", Description = "Verbose output")]
  public bool Verbose { get; set; }

  public sealed class Handler : IRequestHandler<BuildCommand, Unit>
  {
    public ValueTask<Unit> Handle(BuildCommand command, CancellationToken ct)
    {
      Console.WriteLine($"Building {command.Project} ({command.Mode}, verbose: {command.Verbose})");
      return Unit.ValueTask;
    }
  }
}
```

Usage: `myapp build MyApp --mode Release --verbose` or `myapp build MyApp -m Release -v`

### Catch-all Parameters

`{*args}` captures remaining arguments and still fails closed on an option-shaped token (that token is an unknown option unless it comes after `--`). `{**args}` is the raw form for a command override that parses its own arguments: every token after the leading literals arrives unchanged, including `-n`, `--lines=40`, `--`, and `--help`. A raw catch-all cannot share the route with other parameters or options (NURU_S011). The endpoint marker is `[Parameter(IsCatchAll = true, IsRaw = true)]` on `string[]`. `--json-args` is still peeled. `--interactive` / `-i` alone still starts the REPL when `AddRepl()` is on.

```csharp
[NuruRoute("exec", Description = "Run with arbitrary arguments")]
public sealed class ExecCommand : ICommand<Unit>
{
  [Parameter(IsCatchAll = true, Description = "Arguments")]
  public string[] Args { get; set; } = [];

  public sealed class Handler : IRequestHandler<ExecCommand, Unit>
  {
    public ValueTask<Unit> Handle(ExecCommand command, CancellationToken ct)
    {
      Console.WriteLine($"Args: {string.Join(" ", command.Args)}");
      return Unit.ValueTask;
    }
  }
}
```

### Route Groups (sub-command hierarchies)

The shell splits `myapp docker build .` so the app only receives `["docker", "build", "."]` as args. Since `[NuruRoute]` accepts only a single literal, sub-command hierarchies use `[NuruRouteGroup]` on an abstract base class. The group prefix is prepended to the child's `[NuruRoute]` literal. Groups can nest to any depth.

```csharp
// Base class defines the "docker" prefix
[NuruRouteGroup("docker")]
public abstract class DockerGroupBase;

// Matched by: myapp docker build . --tag foo
// App receives args: ["docker", "build", ".", "--tag", "foo"]
[NuruRoute("build", Description = "Build an image from a Dockerfile")]
public sealed class DockerBuildCommand : DockerGroupBase, ICommand<Unit>
{
  [Parameter(Description = "Path to Dockerfile or build context")]
  public string Path { get; set; } = string.Empty;

  [Option("tag", "t", Description = "Name and optionally a tag")]
  public string? Tag { get; set; }

  [Option("no-cache", null, Description = "Do not use cache")]
  public bool NoCache { get; set; }

  public sealed class Handler : IRequestHandler<DockerBuildCommand, Unit>
  {
    public ValueTask<Unit> Handle(DockerBuildCommand command, CancellationToken ct)
    {
      Console.WriteLine($"Building image from: {command.Path}");
      return Unit.ValueTask;
    }
  }
}
```

Nested groups concatenate prefixes through inheritance:

```csharp
[NuruRouteGroup("cloud")]
public abstract class CloudGroupBase;

[NuruRouteGroup("azure")]
public abstract class AzureGroupBase : CloudGroupBase;

[NuruRouteGroup("storage")]
public abstract class AzureStorageGroupBase : AzureGroupBase;

// Matched by: myapp cloud azure storage upload myfile.txt
[NuruRoute("upload", Description = "Upload a file to Azure storage")]
public sealed class AzureStorageUploadCommand : AzureStorageGroupBase, ICommand<Unit>
{
  [Parameter(Description = "File to upload")]
  public string File { get; set; } = string.Empty;

  public sealed class Handler : IRequestHandler<AzureStorageUploadCommand, Unit>
  {
    public ValueTask<Unit> Handle(AzureStorageUploadCommand command, CancellationToken ct)
    {
      Console.WriteLine($"Uploading: {command.File}");
      return Unit.ValueTask;
    }
  }
}
```

Shared options across a group use `[GroupOption]` on the base class properties. All routes inheriting from the group automatically get these options. Do not include dashes in the attribute - the generator adds them.

```csharp
[NuruRouteGroup("docker")]
public abstract class DockerGroupBase
{
  [GroupOption("verbose", "v", Description = "Verbose output")]
  public bool Verbose { get; set; }
}

// Both DockerBuildCommand and DockerRunCommand inherit --verbose/-v from DockerGroupBase
```

### Subset Publishing (Group Filtering)

Create multiple specialized CLI editions from one codebase by filtering endpoints by group type. Parent prefixes above the matched group are stripped.

```csharp
// Full edition - all commands
NuruApp.CreateBuilder()
  .DiscoverEndpoints()
  .Build();

// Kanban-only edition - "ganda" prefix stripped, only kanban commands
NuruApp.CreateBuilder()
  .DiscoverEndpoints(typeof(KanbanGroup))
  .Build();

// Multiple groups - OR logic
NuruApp.CreateBuilder()
  .DiscoverEndpoints(typeof(KanbanGroup), typeof(GitGroup))
  .Build();
```

**Behavior:**
- Include endpoint if it inherits (directly or indirectly) from any specified group type
- Strip all group prefixes above the matched type
- Ungrouped endpoints excluded when filter is active
- Type-based (`typeof()`) for refactoring safety

**Project structure** for multi-edition CLIs using runfiles:

```
my-cli/
├── Directory.Build.props       # Includes ganda/endpoints/** for all editions
├── ganda/
│   ├── ganda.cs                # Full edition entry point
│   └── endpoints/              # Shared command files (one per file)
│       ├── ganda-group.cs
│       ├── kanban-group.cs
│       ├── kanban-add-command.cs
│       └── git-commit-command.cs
├── kanban/
│   └── kanban.cs               # .DiscoverEndpoints(typeof(KanbanGroup))
└── git/
    └── git.cs                  # .DiscoverEndpoints(typeof(GitGroup))
```

See `samples/editions/01-group-filtering/` for a complete working example.

### Endpoint Key Rules

- Endpoint classes must be `sealed` (can be `public sealed` or `internal sealed`)
- Handler must be a nested `sealed class Handler` (accessibility matches the endpoint class)
- `[NuruRoute]` takes only a single literal or `""` - the analyzer rejects anything else
- Use nullable types (`string?`) for optional parameters, NOT `IsOptional=true`
- Return `Unit` when no meaningful return value
- Handler methods return `ValueTask<T>` (`return Unit.ValueTask;` from a non-async `ValueTask<Unit>` handler, `ValueTask.FromResult(x)` for a value). There is no implicit conversion from `Task<T>`

### Return Values vs Exit Codes

Handler return values and exit codes are **independent concerns**:

- **Return value** → written to terminal (stdout). Controls what the user sees.
- **`Environment.ExitCode`** → controls the process exit code returned by `RunAsync()`. Controls what scripts/CI see.

| Return Type | Terminal Output | Exit Code |
|-------------|-----------------|-----------|
| `Unit` | Nothing | 0 (default) |
| `string` | Raw string | 0 (default) |
| `int` | Raw number (printed, **not** used as exit code) | 0 (default) |
| Complex object | JSON serialized | 0 (default) |
| `DateTime` | ISO 8601 formatted | 0 (default) |

**To signal failure**, set `Environment.ExitCode` explicitly:

```csharp
public sealed class Handler : IRequestHandler<DeployCommand, Unit>
{
  public async ValueTask<Unit> Handle(DeployCommand command, CancellationToken ct)
  {
    if (failed)
    {
      Terminal.WriteErrorLine("Deployment failed");
      Environment.ExitCode = 1;
    }
    return Unit.Value;
  }
}
```

**Common mistake**: returning `int` thinking it sets the exit code. `.WithHandler(() => 42)` outputs `"42"` to the terminal but the exit code is still 0.

**Served apps and MCP hosts** (`TimeWarp.Nuru.Daemon`, `TimeWarp.Nuru.McpHost`) run calls concurrently, so `Environment.ExitCode` and `Environment.CurrentDirectory` are not per call. Set `NuruCallContext.CurrentExitCode` (or return `OneOf<T, SharedProblemDetails>`) and resolve paths with `NuruCallContext.GetFullPath(path)`; both also work in a plain CLI run. Mark a handler that is not thread-safe `[Exclusive]` / `.Exclusive()`.

## REPL Mode

Add interactive REPL to any Nuru app with `.AddRepl()`:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .DiscoverEndpoints()
  .AddRepl(options =>
  {
    options.AutoStartWhenEmpty = true;  // Start REPL when no args
    options.Prompt = "calc> ";
    options.WelcomeMessage = "Calculator REPL. Type commands or 'exit' to quit.";
    options.PersistHistory = true;
    options.HistoryFilePath = Path.Combine(
      Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
      ".my_app_history"
    );
  })
  .Build();

return await app.RunAsync(args);
```

**Mode detection:** arguments run the CLI (`myapp add 2 3`); no arguments with `AutoStartWhenEmpty`, or `--interactive` / `-i`, starts the REPL.

## Fluent DSL

### Basics

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("greet {name}")
    .WithHandler((string name) => $"Hello, {name}!")
    .AsQuery()
    .Done()
  .Build();

return await app.RunAsync(args); // why: task 654, propagate command failures
```

### Route Pattern Syntax

In the Fluent DSL, the full route pattern including parameters, options, and sub-commands is expressed in the `Map()` string.

| Pattern | `Map()` Example | Description |
|---------|-----------------|-------------|
| Literal | `"status"`, `"docker build"` | Exact match (multi-word = sub-commands) |
| Parameter | `"greet {name}"` | Required parameter |
| Typed | `"delay {ms:int}"` | Type-constrained parameter |
| Optional | `"deploy {env} {tag?}"` | Nullable parameter (handler param must be nullable) |
| Catch-all | `"exec {*args}"` | Captures all remaining args (must be last); option-shaped args only after `--` |
| Raw catch-all | `"tail {**args}"` | Every remaining token unchanged, including options, `--`, and `--help`. No other parameters or options (NURU_S011) |
| Option | `"build --config {mode}"` | Named option with value |
| Flag | `"build --verbose"` | Boolean flag |
| Short option | `"build -m {mode}"` | Short alias |
| Option alias | `"build --config,-c {mode}"` | Long and short form |
| Repeated option | `"run --env {var}*"` | Collects multiple values into array |
| Description | `"{env\|Target environment}"` | Inline help text via `\|` |

### Route Examples

`.WithExample(command, description = null)` (chainable, call multiple times) declares a usage example for a `Map()` route - same rendering as `[NuruRouteExample]` in the Endpoint DSL.

```csharp
.Map("deploy {env}")
  .WithHandler((string env) => Deploy(env))
  .WithExample("deploy prod", "Deploy to production")
  .WithExample("deploy staging --dry-run")
  .Done()
```

## Dependency Injection

Nuru has two DI modes:

1. **Source-Generated DI (Default)**: Fast, AOT-compatible. Supports:
   - `AddTransient/AddScoped/AddSingleton<T>()` - basic registrations
   - `AddLogging()` - logging with Microsoft.Extensions.Logging
   - `AddHttpClient<TService, TImplementation>()` - typed HTTP clients
   - Services with constructor dependencies (resolved at compile time via `new T(dep1, dep2)`)
   - Transitive dependencies (service depending on service with its own deps)

2. **Runtime DI** (opt-in with `.UseMicrosoftDependencyInjection()`):
   - Use when you need complex DI features like:
     - Extension methods beyond the supported ones
     - Factory delegates with `sp => new Service()` or supplied instances with `services.AddSingleton(instance)` <!-- why: task 689 review M1 -->
   - Slightly slower startup, but full MS DI capabilities

Reference `Microsoft.Extensions.Http` to use `AddHttpClient` with source-generated DI. <!-- why: task 720, the extension requires this package -->
```csharp
.ConfigureServices(services =>
{
  services.AddHttpClient<IWeatherService, WeatherService>(client =>
  {
    client.BaseAddress = new Uri("https://api.example.com/");
    client.Timeout = TimeSpan.FromSeconds(30);
  });
})
.DiscoverEndpoints()
.Build();
```

Then in the handler:
```csharp
public sealed class Handler(IWeatherService weatherService) : IRequestHandler<WeatherQuery, string>
{
  public async ValueTask<string> Handle(WeatherQuery query, CancellationToken ct)
  {
    return await weatherService.GetWeatherAsync(query.City, ct);
  }
}
```

## Testing with TestTerminal

Use `TestTerminal` from `TimeWarp.Terminal` to capture and verify CLI output:

```csharp
using TimeWarp.Terminal;

// Create test terminal for output capture
using TestTerminal terminal = new();

NuruApp app = NuruApp.CreateBuilder()
  .UseTerminal(terminal)
  .Map("demo")
    .WithHandler((ITerminal t) =>
    {
      t.WriteLine("Hello from stdout!");
      t.WriteErrorLine("Warning: something happened");
    })
    .AsCommand()
    .Done()
  .Build();

(await app.RunAsync(["demo"])).ShouldBe(0);

// Verify output
terminal.OutputContains("Hello from stdout!").ShouldBeTrue();
terminal.ErrorContains("Warning").ShouldBeTrue();
string[] lines = terminal.GetOutputLines();
```

## Installation

```bash
# Add to a .csproj project
dotnet add package TimeWarp.Nuru
```

```csharp
// In a runfile
#:package TimeWarp.Nuru@4.0.0-beta.30
```

## Multi-File Runfile Projects

For CLIs with multiple endpoint files, use a `Directory.Build.props` to include them. See `samples/endpoints/02-calculator/Directory.Build.props` for the reference pattern:

```xml
<Project>
  <Import Project="$(MSBuildThisFileDirectory)../../Directory.Build.props" />

  <PropertyGroup>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <RunfileGlobbingEnabled>true</RunfileGlobbingEnabled>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="**/*.cs" Exclude="obj/**/*;bin/**/*;calculator.cs" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="../../../source/timewarp-nuru/timewarp-nuru.csproj" />
  </ItemGroup>
</Project>
```

## --capabilities

`--capabilities` prints the agent catalog. `parameters[]` and `options[]` `name` values are the argument schema. The optional top-level `invocation` object names the `--json-args` transport (`-` for stdin, `@` for a file, `argvOverridesJson`).

Each endpoint ends with `returnType` (`name`, and `kind` of `unit`, `primitive`, or `json`). In process, `app.CapabilitiesResponse` returns the same `CapabilitiesResponse` right after `Build()` (no reflection, AOT-safe), and `app.CapabilitiesResponse.FilterByGroup("admin")` matches `--group-filter admin`.

To run a route from JSON in process (an MCP host, a batch), call `app.TryBind(pattern, jsonElement, out var request, out var error)`, then `await app.InvokeAsync(request)` for the typed result, and `await app.RenderAsync(request, result, terminal)` for the CLI text. With a `NuruCallContext`, pass it to both (`InvokeAsync(request, context)`, `RenderAsync(request, result, terminal, context)`) so the handler's `CurrentExitCode` and the call's directory carry into render. Binding is the `--json-args` binder; `error.Message` is what `--json-args` prints.

To serve the routes as MCP tools, reference `TimeWarp.Nuru.McpHost` and call `.AddMcpRoute()` (stdio `myapp mcp`), or `builder.Services.AddMcpServer().WithNuruTools(app)` in an existing MCP host such as ASP.NET Core with `WithHttpTransport()`. MCP and the CLI share names and arguments exactly: the tool for `config set {key} {value}` is `config_set`, its input schema is the route's `parameters[]` and `options[]`, and `tools/call` uses the `--json-args` binder (unknown keys are a tool error). Queries are read-only and idempotent, idempotent commands are idempotent. On an endpoint class, `[TimeWarp.Contracts.Destructive]` / `[Destructive(false)]` sets `destructiveHint` and `[TimeWarp.Contracts.OpenWorld]` / `[OpenWorld(false)]` sets `openWorldHint`. An `[Operation]` title is `[Operation(Title = "...")]`; a `[NuruRoute]` class that is not an operation uses `[DisplayName("...")]`. `NuruMcpHostOptions.ToolAnnotations["tool_name"]` overrides them. A member that binds as one JSON value (an object or an array of objects) publishes the real JSON Schema of its type, so pass the object, not a string. A default is in the `default` keyword and also as `Default: X.` in the description. See [MCP hosting](../../documentation/user/features/mcp-hosting.md).

To keep warm state (a loaded workspace) across CLI calls, reference `TimeWarp.Nuru.Daemon` and call `.AddServeRoute()`. `myapp serve` runs a server on a per-user Unix domain socket, and matched routes then forward to it with the same output and exit code. `--daemon` starts the server and forwards. `--no-daemon` runs the call locally. `serve --status` and `serve --stop` manage the server. Mark routes that must stay in the CLI process with `[LocalOnly]` or `.LocalOnly()`. The `mcp` route forwards to the same server. See [Served apps](../../documentation/user/features/served-apps.md). <!-- why: task 720, generated singletons are lazy -->

The agent loop, the exact-name rule, argv-overrides-JSON, and the app-level fat-field pattern are in [Agent invocation](../../documentation/user/features/agent-invocation.md).

## General Rules

- `DiscoverEndpoints()` auto-discovers all `[NuruRoute]` classes
- All warnings treated as errors; no trailing whitespace
- One endpoint class per file in `endpoints/` directory
- Use namespaces in endpoint files
- Follow the calculator sample structure for new CLIs

## Samples

- `samples/endpoints/02-calculator/` - Complete calculator CLI reference pattern
- `samples/endpoints/15-httpclient/` - Typed HTTP client with source-gen DI example
