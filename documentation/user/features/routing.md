# Routing

Web-style routing for CLI applications - bringing familiar web development patterns to the command line.

## Route Pattern Syntax

TimeWarp.Nuru supports intuitive route patterns:

| Pattern         | Example                 | Matches                                         |
| --------------- | ----------------------- | ----------------------------------------------- |
| Literal         | `status`                | `./cli status`                                  |
| Parameter       | `greet {name}`          | `./cli greet Alice`                             |
| Typed Parameter | `delay {ms:int}`        | `./cli delay 1000`                              |
| Optional        | `deploy {env} {tag?}`   | `./cli deploy prod` or `./cli deploy prod v1.2` |
| Options         | `build --config {mode}` | `./cli build --config Release`                  |
| Catch-all       | `docker {*args}`        | `./cli docker -- run -it ubuntu`                |
| Raw catch-all   | `tail {**args}`         | `./cli tail -n 40` (every token, unchanged)     |

## Type Safety

Parameters are automatically converted to the correct types:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  // Supports common types out of the box
  .Map("wait {seconds:int}")
    .WithHandler((int seconds) => Thread.Sleep(seconds * 1000))
    .AsCommand()
    .Done()
  .Map("download {url:uri}")
    .WithHandler((Uri url) => Download(url))
    .AsCommand()
    .Done()
  .Map("verbose {enabled:bool}")
    .WithHandler((bool enabled) => SetVerbose(enabled))
    .AsCommand()
    .Done()
  .Map("process {date:datetime}")
    .WithHandler((DateTime date) => Process(date))
    .AsCommand()
    .Done()
  .Map("scale {factor:double}")
    .WithHandler((double factor) => Scale(factor))
    .AsCommand()
    .Done()
  .Build();
```

### Supported Types

TimeWarp.Nuru includes built-in type converters for:

| Type Syntax | C# Type | Example |
|-------------|---------|---------|
| `string` | `string` | `{name:string}` or `{name}` (default) |
| `int` | `int` (Int32) | `{count:int}` |
| `double` | `double` | `{factor:double}` |
| `bool` | `bool` | `{enabled:bool}` |
| `DateTime` | `DateTime` | `{date:DateTime}` |
| `Guid` | `Guid` | `{id:Guid}` |
| `long` | `long` (Int64) | `{value:long}` |
| `decimal` | `decimal` | `{price:decimal}` |
| `TimeSpan` | `TimeSpan` | `{duration:TimeSpan}` |
| `uri` | `Uri` | `{url:uri}` |

See [Supported Types Reference](../reference/supported-types.md) for complete list and custom type converters.

## Default Route (Map(""))

The empty pattern `Map("")` registers a handler that executes when no arguments are provided:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("")
    .WithHandler(() => Console.WriteLine("Usage: myapp <command>"))
    .AsCommand()
    .Done()
  .Map("greet {name}")
    .WithHandler((string name) => Console.WriteLine($"Hello, {name}!"))
    .AsCommand()
    .Done()
  .Build();
```

```bash
./myapp              # Prints: Usage: myapp <command>
./myapp greet Alice  # Prints: Hello, Alice!
```

### Common Use Case: Show Help When No Args

A typical pattern is to display help information when users run your CLI without arguments:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("")
    .WithHandler(() =>
    {
      Console.WriteLine("myapp - A sample CLI application");
      Console.WriteLine();
      Console.WriteLine("Commands:");
      Console.WriteLine("  greet {name}    Greet someone by name");
      Console.WriteLine("  version         Show version info");
      Console.WriteLine("  help            Show detailed help");
    })
    .AsCommand()
    .Done()
  .Map("greet {name}")
    .WithHandler((string name) => Console.WriteLine($"Hello, {name}!"))
    .AsCommand()
    .Done()
  .Map("version")
    .WithHandler(() => Console.WriteLine("v1.0.0"))
    .AsCommand()
    .Done()
  .Build();
```

### Map("") vs Catch-All `{*args}`

Both handle "fallback" scenarios, but they serve different purposes:

| Feature | `Map("")` | Catch-all `{*args}` |
|---------|--------------|---------------------|
| **Matches** | Empty input only (no arguments) | Any unmatched input, including empty input |
| **Use case** | Show usage/help when CLI invoked alone | Forward unknown commands elsewhere |
| **Handler receives** | Nothing | All arguments as `string[]` (empty when there are none) |

A top-level `{*args}` also matches empty input, and it scores higher than `Map("")`, so
`Map("")` beside a top-level `{*args}` never runs. The analyzer reports that as `NURU_R003`
(unreachable route). When you have a top-level catch-all, handle empty input inside it:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("help")
    .WithHandler(() => Console.WriteLine("Available: greet, version"))
    .AsQuery()
    .Done()
  .Map("{*args}")
    .WithHandler((string[] args) =>
    {
      if (args.Length == 0)
        Console.WriteLine("No command provided. Try 'help'.");
      else
        Console.WriteLine($"Unknown: {string.Join(" ", args)}");
    })
    .AsCommand()
    .Done()
  .Build();
```

```bash
./myapp                    # "No command provided. Try 'help'."
./myapp help               # "Available: greet, version"
./myapp unknown command    # "Unknown: unknown command"
```

## Literal Segments

Literal segments must match exactly:

```csharp
builder.Map("status")
  .WithHandler(() => ShowStatus())
  .AsCommand()
  .Done();
builder.Map("version")
  .WithHandler(() => ShowVersion())
  .AsCommand()
  .Done();
builder.Map("git status")  // Multi-word literal
  .WithHandler(() => GitStatus())
  .AsCommand()
  .Done();
```

```bash
./cli status        # Matches
./cli version       # Matches
./cli git status    # Matches
./cli stat          # No match
```

## Parameters

Parameters capture values from command-line arguments:

```csharp
builder.Map("greet {name}")
  .WithHandler((string name) => Console.WriteLine($"Hello, {name}!"))
  .AsCommand()
  .Done();

builder.Map("add {x:double} {y:double}")
  .WithHandler((double x, double y) => Console.WriteLine($"{x} + {y} = {x + y}"))
  .AsCommand()
  .Done();
```

```bash
./cli greet Alice              # name = "Alice"
./cli add 10 20                # x = 10.0, y = 20.0
./cli add 3.14 2.86            # x = 3.14, y = 2.86
```

### Parameter Names

- Must be valid C# identifiers
- Automatically match handler delegate parameters by name
- Case-sensitive in the route pattern
- Must be unique within a route

## Optional Parameters

Parameters marked with `?` are optional:

```csharp
builder.Map("deploy {env} {tag?}")
  .WithHandler((string env, string? tag) =>
  {
    Console.WriteLine($"Deploying to {env}");
    if (tag != null)
      Console.WriteLine($"Version: {tag}");
  })
  .AsCommand()
  .Done();
```

```bash
./cli deploy prod              # env = "prod", tag = null
./cli deploy prod v1.2.3       # env = "prod", tag = "v1.2.3"
```

**Rules:**
- An optional positional parameter must follow all required positional parameters and literals
- Use nullable types in handler (`string?`, `int?`, etc.)
- Multiple optional positional parameters create ambiguity (analyzer error NURU_S002)

## Options (Flags)

Options provide named arguments with `--` or `-` prefixes:

```csharp
// Long form
builder.Map("build --verbose")
  .WithHandler(() => BuildVerbose())
  .AsCommand()
  .Done();

// Short form
builder.Map("list -l")
  .WithHandler(() => ListDetailed())
  .AsCommand()
  .Done();

// With values
builder.Map("serve --port {port:int}")
  .WithHandler((int port) => StartServer(port))
  .AsCommand()
  .Done();

// Optional options
builder.Map("build --config? {mode?}")
  .WithHandler((string? mode) => Build(mode ?? "Release"))
  .AsCommand()
  .Done();
```

```bash
./cli build --verbose
./cli list -l
./cli serve --port 8080
./cli build --config Debug
./cli build                    # mode = null, defaults to "Release"
```

### Boolean Flag Binding

A boolean flag's match-time behavior depends on whether it is bound to a handler parameter:

- **Bound flag** (`(bool verbose)`) — optional at match time. Presence binds `true`, absence binds `false`.
- **Unbound flag** (`--amend` with no `bool` parameter) — acts as a route discriminator and is required to match.
- **Explicit `--flag?`** — optional regardless of binding.

This means the following routes coexist without a false `NURU_R003` warning:

```csharp
builder.Map("commit --amend").WithHandler(() => ...).AsCommand().Done();
builder.Map("commit").WithHandler(() => ...).AsCommand().Done();
```

Value-bearing options are unaffected by this rule.

### Option Aliases

Options can have both long and short forms:

```csharp
builder.Map("backup {source} --compress,-c")
  .WithHandler((string source, bool compress) => Backup(source, compress))
  .AsCommand()
  .Done();
```

```bash
./cli backup ./data --compress   # compress = true
./cli backup ./data -c           # compress = true (same)
./cli backup ./data              # compress = false
```

## Catch-All Parameters

Catch-all parameters capture all remaining arguments:

```csharp
builder.Map("echo {*words}")
  .WithHandler((string[] words) => Console.WriteLine(string.Join(" ", words)))
  .AsCommand()
  .Done();

builder.Map("git add {*files}")
  .WithHandler((string[] files) => StageFiles(files))
  .AsCommand()
  .Done();
```

```bash
./cli echo Hello World from Nuru
# words = ["Hello", "World", "from", "Nuru"]

./cli git add file1.cs file2.cs file3.cs
# files = ["file1.cs", "file2.cs", "file3.cs"]
```

**Rules:**
- Must be the last positional parameter
- Cannot be combined with optional parameters (analyzer error NURU_S004)
- Handler parameter must be `string[]`
- Option-shaped args (`-la`, `--port`) reach the catch-all only after `--`: `./cli docker run -- nginx --port 8080`

### Raw catch-all

`{**args}` is a second catch-all for a command override that parses its own arguments (`tail -40`, `find . -name x`, `dd if=a of=b`). The handler receives a `string[]` of every token after the route's leading literals, in order and unchanged: option-shaped tokens, `--`, `--key=value`, `--help`, `--version`, a lone `-`, and empty strings. `{*args}` does not change. It still fails closed on an unknown option.

```csharp
builder.Map("tail {**args}")
  .WithHandler((string[] args) => RunTail(args))
  .AsCommand()
  .Done();

// Endpoint DSL: [NuruRoute] is one literal, so the marker is IsRaw.
[NuruRoute("tail")]
public sealed class TailCommand : ICommand<Unit>
{
  [Parameter(IsCatchAll = true, IsRaw = true)]
  public string[] Args { get; set; } = [];
}
```

```bash
./cli tail -n 40
# args = ["-n", "40"]

./cli tail --lines=40
# args = ["--lines=40"]    # handler only

./cli tail --Tail:Lines=40
# args = ["--Tail:Lines=40"]    # also sets Tail:Lines when configuration is enabled

./cli tail --help
# args = ["--help"]        # not Nuru's help
```

A route with no leading literal (`{**args}`) is the whole program: `myapp --help` is an argument too. A raw route that starts with a literal leaves `myapp --help` to Nuru. `<group> --help` and `<group> -h` reach the handler when the raw route's literals are exactly the group prefix (`[NuruRouteGroup("tail")]` with `[NuruRoute("")]`). A raw route with further literals leaves that group's summary in place.

**Rules:**
- Leading literals are allowed. Other parameters, options, `--`, and a type constraint (`{**args:int}`) are build error NURU_S011
- `IsRaw` requires `IsCatchAll`. `IsRaw` alone is the same error and does not become a catch-all
- Handler parameter is `string[]`
- `--json-args` is still peeled before routing. `--interactive` / `-i` with no other tokens still starts the REPL when `AddRepl()` is on. `tail -i` is an argument
- A raw handler receives [configuration overrides](configuration.md#command-line-overrides) even when Nuru applies them. Put overrides after the leading literals. An override before them (`myapp --Logging:LogLevel:Default=Debug tail -n 4`) stays in the raw argument list, so the literal does not match.

## Unknown Options

An option-shaped token that the route does not declare fails the call. It is never bound as a value
and never ignored:

```bash
./cli build --verbos
# Unknown option '--verbos'. Did you mean '--verbose'?   (exit code 1)
```

- Negative numbers (`-5`, `-1.5e10`) and a lone `-` are values, not options.
- Everything after `--` is a value, even `--port` or `-la`.
- Configured apps remove only undeclared [hierarchical overrides](configuration.md#command-line-overrides) such as `--Database:Host=prod` before matching. A [raw catch-all](#raw-catch-all) also receives them. Undeclared flat options such as `--dry-rnu=true` fail on ordinary routes. Slash paths are values.
- An extra token that is not option-shaped still reports `Unknown command`.
- A REPL line follows the same rules.

## Complex Scenarios

Git-style sub-commands, docker-style options, and option-specific handlers are in [Routing scenarios](routing-scenarios.md).

## Route Specificity and Matching

When multiple routes could match, Nuru uses specificity rules:

1. **Most specific wins**: Routes with more literals are more specific
2. **Parameters vs catch-all**: Regular parameters are more specific than catch-all
3. **Options matter**: Routes with specific options are more specific

```csharp
builder.Map("deploy prod")                                       // Most specific
  .WithHandler(() => DeployProduction())
  .AsCommand()
  .Done();
builder.Map("deploy {env}")                                      // Less specific
  .WithHandler((string env) => DeployEnv(env))
  .AsCommand()
  .Done();
builder.Map("{*args}")                                           // Least specific
  .WithHandler((string[] args) => HandleGeneric(args))
  .AsCommand()
  .Done();
```

```bash
./cli deploy prod    # Matches first route (most specific)
./cli deploy dev     # Matches second route
./cli anything else  # Matches third route
```

## Best Practices

### Self-Contained Routes

Design routes to minimize the number of route definitions:

```csharp
// ❌ Factorial explosion with optional parameters
builder.Map("deploy {env}").WithHandler(handler).AsCommand().Done();
builder.Map("deploy {env} {version}").WithHandler(handler).AsCommand().Done();
builder.Map("deploy {env} {version} {region}").WithHandler(handler).AsCommand().Done();
// Creates 3 routes for one concept

// ✅ Use optional parameters
builder.Map("deploy {env} {version?} {region?}").WithHandler(handler).AsCommand().Done();
// One route, same flexibility
```

### Clear Parameter Names

Use descriptive names that indicate purpose:

```csharp
// ❌ Unclear
builder.Map("copy {arg1} {arg2}").WithHandler(handler).AsCommand().Done();

// ✅ Clear
builder.Map("copy {source} {destination}").WithHandler(handler).AsCommand().Done();
```

### Consistent Option Naming

Follow CLI conventions:

```csharp
// ✅ Standard conventions
builder.Map("build --verbose").WithHandler(handler).AsCommand().Done();      // Long form
builder.Map("build -v").WithHandler(handler).AsCommand().Done();             // Short form
builder.Map("build --verbose,-v").WithHandler(handler).AsCommand().Done();   // Both (preferred)
```

## Related Documentation

- **[Roslyn Analyzer](analyzer.md)** - Compile-time route validation
- **[Supported Types](../reference/supported-types.md)** - Complete type reference
- **[Auto-Help](auto-help.md)** - Generating help from routes
- **[Developer Guide: Route Pattern Syntax](../../developer/guides/route-pattern-syntax.md)** - Implementation details
