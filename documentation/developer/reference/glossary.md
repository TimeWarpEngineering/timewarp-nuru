# TimeWarp.Nuru CLI Framework - Comprehensive Glossary

This glossary provides detailed definitions and examples of all key terms used throughout the TimeWarp.Nuru route-based CLI framework.

## Table of Contents

- [📝 Route Pattern Syntax Terms](#-route-pattern-syntax-terms)
- [🔧 Parameter Types](#-parameter-types)
- [🎯 Execution Approaches](#-execution-approaches)
- [📊 Type System Terms](#-type-system-terms)
- [🛠️ Framework Architecture Terms](#-framework-architecture-terms)
- [📋 Command Organization Terms](#-command-organization-terms)
- [🎨 Advanced Features](#-advanced-features)

---

## 📝 Route Pattern Syntax Terms

### Route Pattern
**Definition**: A string template that defines how command-line arguments should be matched and parsed by the CLI framework. Route patterns use a combination of literal segments, [**parameters**](#parameters), and [**options**](#options) to specify valid command formats.

**Examples**:
```csharp
.Map("git status").WithHandler(() => {}).Done()     // Simple literal route
.Map("deploy {env} --version {tag} --dry-run").WithHandler(handler).Done()  // Complex route
.Map("docker run {*args}").WithHandler(handler).Done()  // Catch-all route
```

### Literal Segments
**Definition**: Plain text portions of a [**route pattern**](#route-pattern) that must match exactly against command-line arguments. Literals form the fixed parts of commands that don't vary.

**Examples**:
```csharp
builder.Map("git status").WithHandler(() => {}).Done()        // "git" and "status" are literals
builder.Map("backup command").WithHandler(() => {}).Done()     // "backup" and "command" are literals
```

### Parameters
**Definition**: Dynamic placeholders in route patterns that capture values from command-line arguments. Parameters are denoted by curly braces `{}` and can include type constraints and descriptive information.

**Format Variations**:
- Basic: `{name}`
- Typed: `{name:int}`
- Optional: `{name?}`
- Catch-all: `{*args}`

**Examples**:
```csharp
// Basic parameters
builder.Map("greet {name}").WithHandler((string name) => {}).Done()  // Required string parameter
builder.Map("wait {seconds:int}").WithHandler((int s) => {}).Done()  // Required integer parameter

// Multiple parameters
builder.Map("copy {source} {destination}").WithHandler((string source, string dest) => {}).Done()

// Optional parameters
builder.Map("deploy {env} {tag?}").WithHandler((string env, string? tag) => {}).Done()

// Catch-all parameters
builder.Map("docker {*args}").WithHandler((string[] args) => {}).Done()
```

**See Also**: [**Arguments**](#arguments), [**Type Constraints**](#type-constraints)

### Options
**Definition**: Command-line flags that modify behavior. Options start with `--` (long form) or `-` (short form) and can optionally accept values. They appear after positional [**parameters**](#parameters) in route patterns.

**Format Variations**:
- Boolean options (presence/absence): `--verbose`, `-v`
- Options with values: `--config {value}`, `-c {value}`
- Short aliases: `-v,--verbose`

**Examples**:
```csharp
// Boolean options
builder.Map("build --verbose").WithHandler((bool verbose) => {}).Done()
        .Map("test -v").WithHandler((bool v) => {}).Done()

// Options with values
builder.Map("deploy --version {ver}").WithHandler((string ver) => {}).Done()
        .Map("run --config,-c {cfg}").WithHandler((string cfg) => {}).Done()

// Multiple options
builder.Map("server --port,-p {port} --host {host} --debug,-d")
    .WithHandler((int port, string host, bool debug) => {})
    .Done()
```

**Related Terms**: [**Short Aliases**](#short-aliases), [**Boolean Options**](#boolean-options)

### Short Aliases
**Definition**: Single-character abbreviations for options using the `-` prefix, often combined with long-form options using commas. Short aliases provide convenient shorthand for commonly used options.

**Examples**:
```csharp
builder.Map("run --verbose,-v").WithHandler(handler).Done()     // -v is short alias for --verbose
builder.Map("build --output,-o {path}").WithHandler(handler).Done()  // -o is short alias for --output
```

### Boolean Options
**Definition**: Options that represent true/false flags. When present, they're automatically set to `true`. No value is expected after a boolean option.

**Examples**:
```csharp
// Route definition
builder.Map("compile --optimize --debug,-d").WithHandler((bool opt, bool debug) => {}).Done()

// Usage examples
myapp compile --optimize --debug  // Both flags set to true
myapp compile --debug             // Only debug=true, optimize=false
myapp compile --optimize          // Only optimize=true, debug=false
myapp compile                     // Both false (default)
```

### Arguments
**Definition**: The actual values provided by users when executing commands. Arguments are parsed according to the [**route pattern**](#route-pattern) and converted to the appropriate types automatically.

**Examples**:
Given route pattern `"deploy {env} --version {tag}"`:
```bash
# Command execution
myapp deploy production --version v1.2.3

# Parsed arguments
# env = "production" (argument)
# tag = "v1.2.3" (argument)

# Another example with optional parameters
myapp deploy production   # env = "production", tag = null
```

**Related Terms**: [**Parameters**](#parameters), [**Route Pattern**](#route-pattern)

---

## 🔧 Parameter Types

### Positional Parameters
**Definition**: [**Parameters**](#parameters) that appear in a specific order within the command line, before any [**options**](#options). They are identified by their position rather than a name flag.

**Examples**:
```csharp
// Route: "copy {source} {destination}"
myapp copy file1.txt backup.txt    // source="file1.txt", destination="backup.txt"

// Route: "add {x:int} {y:int}"
myapp add 5 10                     // x=5, y=10

// Route: "docker {command} {*args}"
myapp docker run ubuntu            // command="run", args=["ubuntu"]
```

### Optional Parameters
**Definition**: Positional [**parameters**](#parameters) marked with `?` that can be omitted from the command line. When omitted, they receive `null` values (or default values if specified).

**Examples**:
```csharp
builder.Map("deploy {env} {tag?}")
    .WithHandler((string env, string? tag) =>
    {
        // In handler: tag can be null if not provided
    })
    .Done()

// Valid command usages:
myapp deploy production v1.2   // env="production", tag="v1.2"
myapp deploy production        // env="production", tag=null
```

**Constraints**:
- Only one positional parameter may be optional. It must follow all required positional parameters and literals.
- Use named options for additional optional values.

```csharp
// ❌ Ambiguous - won't work
builder.Map("backup {source?} {dest?}").WithHandler(handler).Done()

// ✅ Optional destination supplied by name
builder.Map("backup {source?} --to? {dest?}").WithHandler(handler).Done()
```

### Catch-all Parameters
**Definition**: [**Parameters**](#parameters) prefixed with `*` that capture all remaining arguments as an array. Must be the final parameter in a route pattern.

**Examples**:
```csharp
builder.Map("docker {*args}")
    .WithHandler((string[] args) =>
    {
        // Captures all arguments after "docker"
    })
    .Done()

// Command: myapp docker run -it --rm ubuntu bash
// args = ["run", "-it", "--rm", "ubuntu", "bash"]
```

### Required Parameters
**Definition**: Positional [**parameters**](#parameters) that must be provided - the absence of a required parameter causes a parsing error. This is the default behavior for all parameters without `?`.

**Examples**:
```csharp
builder.Map("deploy {env}").WithHandler((string env) => {}).Done()  // env is required

// ✓ Valid
myapp deploy production          // env="production"

// ❌ Error: missing required parameter
myapp deploy                     // Throws exception
```

---

## 🎯 Execution Approaches

### Direct Approach
**Definition**: Command handlers implemented as simple delegate functions taking strongly-typed parameters. This approach provides maximum performance with minimal overhead, ideal for simple commands.

**Characteristics**:
- Zero allocation overhead
- Automatic parameter binding
- Synchronous execution by default
- Async support available (Task/Task<T>)

**Examples**:
```csharp
// Synchronous Direct Approach
builder.Map("ping {count:int}")
    .WithHandler((int count) =>
    {
        for(int i = 0; i < count; i++)
            Console.WriteLine("pong");
    })
    .AsCommand().Done();

// Asynchronous Direct Approach
builder.Map("add {x:double} {y:double}")
    .WithHandler(async (double x, double y) =>
    {
        await Task.Delay(10); // Async work
        Console.WriteLine($"{x} + {y} = {x + y}");
    })
    .AsCommand().Done();

// Returning values
builder.Map("calculate {a:double} {b:double}")
    .WithHandler((double a, double b) => a + b) // Returns result to stdout
    .AsQuery().Done();
```

**See Also**: [**Fluent API with DI**](#fluent-api-with-di), [**Mixed Approach**](#mixed-approach)

### Fluent API with DI
**Definition**: Handlers that use dependency injection for services. Enables complex business logic with testable, injected dependencies.

**Components**:

1. **Fluent Builder** - `.Map("pattern").WithHandler(...).AsCommand().Done()`
2. **Injected Services** - Services registered via `ConfigureServices` are injected into handlers
3. **Type Safety** - Route parameters and injected services are strongly typed

**Examples**:

```csharp
// Synchronous with DI
builder.Map("add {x:double} {y:double}")
  .WithHandler((double x, double y) => x + y)
  .AsQuery().Done();

// Async with typed HTTP client injection
// Works with source-generated DI (no UseMicrosoftDependencyInjection needed)
builder
  .ConfigureServices(services =>
  {
    services.AddHttpClient<IFetchService, FetchService>(client =>
    {
      client.Timeout = TimeSpan.FromSeconds(30);
    });
  })
  .DiscoverEndpoints()
  .Build();

// Then in your endpoint handler:
public sealed class FetchQuery : IQuery<string>
{
  [Parameter] public string Url { get; set; } = string.Empty;

  public sealed class Handler(IFetchService fetchService) : IRequestHandler<FetchQuery, string>
  {
    public async ValueTask<string> Handle(FetchQuery query, CancellationToken ct)
    {
      return await fetchService.FetchAsync(query.Url, ct);
    }
  }
}

// Command without return value
builder.Map("status")
  .WithHandler(() => Console.WriteLine("System OK"))
  .AsCommand().Done();
```

**See Also**: [**Direct Approach**](#direct-approach), [**Mixed Approach**](#mixed-approach)

### Mixed Approach
**Definition**: Combining both simple inline handlers and handlers with dependency injection within the same application.

**Examples**:
```csharp
NuruApp app = NuruApp.CreateBuilder()
  // Simple commands: inline handlers (fast)
  .Map("ping").WithHandler(() => Console.WriteLine("pong")).AsCommand().Done()
  .Map("status").WithHandler(() => Console.WriteLine("OK")).AsCommand().Done()
  // Complex commands with DI
  .ConfigureServices(services =>
  {
    services.AddScoped<ICalculator, Calculator>();
  })
  .Map("factorial {n:int}")
    .WithHandler((int n, ICalculator calc) => calc.Factorial(n))
    .AsQuery().Done()
  .Map("deploy {env} --version {version?}")
    .WithHandler(async (string env, string? version, IDeployService deploy) =>
    {
      await deploy.DeployAsync(env, version);
    })
    .AsCommand().Done()
  .Build();
```

**Benefits**:
- Optimal performance where needed
- Testable complex logic via DI
- Single application deployment
- Clear separation between simple and complex commands

---

## 📊 Type System Terms

### Type Constraints
**Definition**: Type annotations on [**parameters**](#parameters) that specify the expected .NET type. Constraints enable automatic [**type conversion**](#type-conversion) from string arguments to strongly-typed objects.

**Supported Types**:
- `string` (default if no type specified)
- `int` (System.Int32)
- `long` (System.Int64)
- `double`, `float`, `decimal` (floating-point numbers)
- `bool` (boolean with flexible parsing: true/false, yes/no, 1/0)
- `DateTime` (datetime parsing)
- `Guid` (GUID parsing)
- `Uri` (URI validation)

**Examples**:
```csharp
builder
    .Map("create {name}").WithHandler((string name) => {}).Done()                    // Default string
    .Map("wait {ms:int}").WithHandler((int milliseconds) => {}).Done()              // Integer
    .Map("price {cost:decimal}").WithHandler((decimal cost) => {}).Done()           // Decimal
    .Map("enabled {flag:bool}").WithHandler((bool flag) => {}).Done()               // Boolean
    .Map("schedule {when:DateTime}").WithHandler((DateTime when) => {}).Done()      // DateTime
    .Map("process {id:Guid}").WithHandler((Guid id) => {}).Done()                   // GUID
    .Map("download {url:Uri}").WithHandler((Uri url) => {}).Done();                 // URI
```

### Type Conversion
**Definition**: The automatic process of converting string [**arguments**](#arguments) to strongly-typed .NET objects based on parameter [**type constraints**](#type-constraints). Built-in converters handle common types with error handling.

**Error Handling**: Invalid conversions throw `InvalidOperationException` with descriptive error messages.

### Custom Type Converters
Custom [**type converters**](#type-conversion) implement `IRouteTypeConverter`. The source generator reads `AddTypeConverter` registrations at compile time. For example, this converter accepts six hexadecimal digits for `{color:rgb}`.

```csharp
builder.AddTypeConverter(new RgbConverter());

public readonly record struct Rgb(int Value);
public sealed class RgbConverter : IRouteTypeConverter
{
    public string ConstraintAlias => "rgb";
    public Type TargetType => typeof(Rgb);

    public bool TryConvert(string value, out object? result)
    {
        result = null;
        if (value.Length != 6 || !int.TryParse(value, System.Globalization.NumberStyles.AllowHexSpecifier,
            System.Globalization.CultureInfo.InvariantCulture, out int rgb))
            return false;

        result = new Rgb(rgb);
        return true;
    }
}
```

### Catch-all Array Types
**Definition**: When using [**catch-all parameters**](#catch-all-parameters) with [**type constraints**](#type-constraints), the framework supports typed arrays for element conversion.

**Examples**:
```csharp
// Automatic string array (default)
builder.Map("copy {*files}").WithHandler((string[] files) => {}).Done()

// Typed arrays
builder.Map("sum {*numbers:int}").WithHandler((int[] numbers) => {}).Done()
        .Map("average {*values:double}").WithHandler((double[] values) => {}).Done()

// Usage:
myapp copy *.txt                  // files = ["file1.txt", "file2.txt"]
myapp sum 1 2 3                   // numbers = [1, 2, 3]
myapp average 1.5 2.3 4.1         // values = [1.5, 2.3, 4.1]
```

---

## 🛠️ Framework Architecture Terms

### Compiled Route
**Definition**: Runtime representation of a parsed [**route pattern**](#route-pattern) containing all matching logic and metadata. Created during route registration and cached for performance.

**Key Components**:
- **Positional Matchers**: Ordered segments (literals and parameters) that must be matched before any options
- **Option Matchers**: Required options that must be present
- **Catch-all Parameter Name**: Name of the catch-all parameter if present
- **Specificity Score**: Ranking for route matching order

### Route Matcher
**Definition**: Base interface for components that match portions of route patterns against command [**arguments**](#arguments). Abstract base class implemented by specialized matchers.

**Hierarchy**:
- `RouteMatcher` (abstract base)
  - `LiteralMatcher` - Matches exact text
  - `ParameterMatcher` - Captures parameter values
  - `OptionMatcher` - Handles option parsing

### Endpoint Collection
**Definition**: Thread-safe repository of all registered route endpoints. Provides specificity-based ordering and facilitates [**route resolution**](#command-resolver) during command processing.

**Methods**:
- `Add(RouteEndpoint)` - Register new endpoint
- `IEnumerator<RouteEndpoint>` - Iterate endpoints in specificity order

### Route Endpoint
**Definition**: Individual registered route containing the pattern, compiled form, handler, and metadata. Acts as the bridge between route definition and [**command execution**](#execution).

**Properties**:
```csharp
public class RouteEndpoint
{
    public required string RoutePattern { get; set; }           // e.g., "deploy {env} --version {tag}"
    public required CompiledRoute CompiledRoute { get; set; }   // Runtime matcher
    public Delegate? Handler { get; set; }                      // Direct approach handler
    public Type? CommandType { get; set; }                      // Mediator approach type
    public string? Description { get; set; }                    // Help text
    public int Order { get; set; }                              // Specificity-based ordering
}
```

### Command Resolver
**Definition**: Component responsible for matching command-line [**arguments**](#arguments) against registered routes and extracting parameter values. Implements the routing logic that powers the framework.

**How it works**: Resolution is generated at compile time. For each app, the source generator emits a route matcher per route (see `route-matcher-emitter.cs`), tried in specificity order, with user routes ahead of the built-in `--help`, `--version` and `--capabilities` handling. A matcher checks the literals, extracts parameters and options, converts types, and then calls the handler. If no matcher succeeds, the generated code falls through to the no-match path.

### Parameter Binder
**Definition**: Component that maps extracted string values to strongly-typed method parameters, handling both Direct delegates and Mediator commands with dependency injection.

**Two Binder Types**:
- **Direct Binder**: Maps arguments to method parameters
- **DI Binder**: Includes dependency injection for service parameters

---

## 📋 Command Organization Terms

### Commands
**Definition**: Action verbs that constitute the primary functions of your CLI. Commands appear first in route patterns and define the type of operation being performed.

**Examples**:
```csharp
// Basic commands
builder.Map("build").WithHandler(() => {}).Done()
       .Map("test").WithHandler(() => {}).Done()
       .Map("deploy").WithHandler(() => {}).Done()
       .Map("status").WithHandler(() => {}).Done()
       .Map("clean").WithHandler(() => {}).Done();
```

**Implementation Styles**:
- **Simple Commands**: Use [**Direct Approach**](#direct-approach)
- **Complex Commands**: Use [**Fluent API with DI**](#fluent-api-with-di) or `[NuruRoute]` endpoints
- **Grouped Commands**: Use command prefixes for organization

### Subcommands
**Definition**: Hierarchical grouping of related commands. Subcommands create namespaces for related functionality, making CLIs more organized and discoverable.

**Examples**:
```csharp
// Git-style subcommands
builder.Map("git status").WithHandler(() => {}).Done()
       .Map("git commit").WithHandler(() => {}).Done()
       .Map("git push").WithHandler(() => {}).Done()
       .Map("git pull").WithHandler(() => {}).Done()

// Docker-style subcommands
builder.Map("docker build").WithHandler(() => {}).Done()
       .Map("docker run").WithHandler(() => {}).Done()
       .Map("docker compose").WithHandler(() => {}).Done();

// Command prefixes for logical grouping
const string gitPrefix = "git";
builder.Map($"{gitPrefix} status").WithHandler(handler).Done()
       .Map($"{gitPrefix} commit").WithHandler(handler).Done();
```

**Benefits**:
- **Organization**: Related commands grouped together
- **Discovery**: Help system can show command groups
- **Modularity**: Commands can be developed in separate modules
- **Readability**: Intent is clearer with explicit grouping

### Help Text
**Definition**: Human-readable descriptions and usage examples generated automatically from [**route patterns**](#route-pattern). Help can be generated globally or per-command.

**Features**:
- Automatic parameter descriptions from pipe syntax
- Type information display
- Optional/required parameter indicators
- Short alias information

### Auto Help
**Definition**: Built-in framework feature that provides `--help` (and `-h`) for the app and for every command, giving a consistent help experience without manual implementation. There is nothing to enable; use `ConfigureHelp(Action<HelpOptions>)` to customize it.

**Examples**:
```csharp
// Help is built in - no registration call needed.
// Customize it with ConfigureHelp(Action<HelpOptions>) if required.

// Automatically available:
// --help                                    (global help)
// git --help                             (git command group help)
// git status --help                      (specific command help)
// git commit --help                      (specific command help)

// Command-specific help includes parameter descriptions
builder.Map("deploy {env|Deployment environment} --version {ver|Version tag} --dry-run,-d|Preview only")
    .WithHandler((string env, string ver, bool dry) => {})
    .AsCommand().Done();
```

---

## 🎨 Advanced Features

### Descriptions
**Definition**: Descriptive text attached to routes or parameters using pipe `|` syntax. Descriptions appear in automatically generated [**help text**](#help-text) and improve usability.

**Examples**:
```csharp
// Parameter descriptions
builder.Map("deploy {env|Target environment (dev, staging, prod)}").WithHandler(handler).Done()

// Option descriptions
builder.Map("build --verbose|Enable debug output").WithHandler(handler).Done()

// Short alias descriptions
builder.Map("test --output,-o {path|Output file path}").WithHandler(handler).Done()

// Complex descriptions
builder.Map("backup {source|Source directory or file} " +
                "--compress,-c|Compress archived file " +
                "--output,-o {path|Backup file location} " +
                "--exclude,-e {patterns|File patterns to exclude}")
    .WithHandler((string source, string path, string[] patterns, bool compress) => {})
    .AsCommand().Done();
```

### Specificity Scoring
**Definition**: Algorithm that ranks routes by how specific they are for optimal matching order. Higher specificity routes are tried first to avoid ambiguous matches.

**Scoring Factors** (in order of precedence):
1. **Literal Segments**: +15 points (most specific)
2. **Required Parameters**: +2 points
3. **Option Parameters**: +5 points
4. **Required Options**: +10 points
5. **Optional Elements**: 0 points (neutral)
6. **Catch-all Parameters**: -20 points (least specific)

**Examples**:
```csharp
// Highest specificity (31 points)
builder.Map("git commit --amend").WithHandler(handler).Done()

// Medium specificity (17 points)
builder.Map("git commit {message}").WithHandler(handler).Done()

// Lowest specificity (-3 points)
builder.Map("git {*args}").WithHandler(handler).Done()
```

### Dependency Injection (DI)
**Definition**: Framework feature allowing services to be injected into command handlers. Enables complex business logic with proper separation of concerns.

**Setup**:
```csharp
// Source-generated DI (default, AOT-compatible)
NuruApp app = NuruApp.CreateBuilder()
  .ConfigureServices(services =>
  {
    services.AddSingleton<ILogger, ConsoleLogger>();
    services.AddScoped<IValidationService, ValidationService>();
    // Typed HTTP clients work with source-gen DI
    services.AddHttpClient<IDeployService, DeployService>(client =>
    {
      client.BaseAddress = new Uri("https://api.example.com/");
    });
  })
  .DiscoverEndpoints()
  .Build();

// Or use Microsoft DI for complex scenarios (opt-in)
NuruApp app = NuruApp.CreateBuilder()
  .UseMicrosoftDependencyInjection()
  .ConfigureServices(services =>
  {
    // Full MS DI features available
    services.AddSingleton(sp => new CustomService(sp.GetRequiredService<ILogger>()));
  })
  .DiscoverEndpoints()
  .Build();
```

---

## 📚 Cross-Reference Index

### Syntax to Semantics
- [Route Pattern](#route-pattern) → [Compiled Route](#compiled-route)
- [Parameters](#parameters) → [Arguments](#arguments)
- [Options](#options) → [Option Matchers](#route-matcher)

### Execution Models
- [Direct Approach](#direct-approach) → Simple delegates, maximum performance
- [Fluent API with DI](#fluent-api-with-di) → Complex commands with DI
- [Mixed Approach](#mixed-approach) → Best of both worlds

### Parameter Types
- [Literal Segments](#literal-segments) → Exact text matching
- [Required Parameters](#required-parameters) → Must be provided
- [Optional Parameters](#optional-parameters) → Can be omitted
- [Catch-all Parameters](#catch-all-parameters) → Remaining arguments array

### Related Concepts
- [Type Constraints](#type-constraints) → [Type Conversion](#type-conversion) → [Custom Type Converters](#custom-type-converters)
- [Command Resolver](#command-resolver) → [Parameter Binder](#parameter-binder) → Execution
- [Specificity Scoring](#specificity-scoring) → Route ordering → Resolution logic

---

## 📖 Additional Resources

- **[Route Pattern Syntax Guide](../../user/features/routing.md)** - Complete syntax reference
- **[C# Coding Standards](../standards/csharp-coding.md)** - Project coding conventions
- **[Architecture Documentation](parser-classes-syntax-vs-semantics.md)** - System design details
- **[Roslynator Rules](../standards/roslynator-rules.md)** - Code analysis rules reference

---

*This glossary provides the comprehensive reference for TimeWarp.Nuru terminology. Terms are organized by functional categories with cross-references to related concepts for easy navigation.*