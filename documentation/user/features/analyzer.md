# Roslyn Analyzer

TimeWarp.Nuru includes a built-in Roslyn analyzer that provides **compile-time validation** of your route patterns, catching errors before you run your application.

## Why It Matters

The analyzer prevents common mistakes that would otherwise fail at runtime:

```csharp
// ❌ This compiles without analyzer, fails at runtime
builder.Map("deploy <env>").WithHandler(handler).AsCommand().Done();  // Wrong syntax

// ❌ This compiles without analyzer, creates ambiguous routing
builder.Map("run {file?} {*args}").WithHandler(handler).AsCommand().Done();  // Invalid combination

// ✅ With analyzer: Both caught at compile-time with clear error messages
```

## Installation

**No separate installation needed!** The analyzer ships inside the TimeWarp.Nuru package.

```xml
<PackageReference Include="TimeWarp.Nuru" />
```

The analyzer:
- Runs during compilation only
- Has zero runtime performance impact
- Doesn't affect application size
- Works in all IDEs (Visual Studio, VS Code, Rider, JetBrains IDEs)

## Error Categories

### Parse Errors (NURU_P###)
Syntax issues in route patterns - malformed brackets, invalid characters, unsupported types.

### Semantic Errors (NURU_S###)
Logical issues that create ambiguity or conflicts - duplicate parameters, invalid parameter ordering, incompatible combinations.

## Common Errors and Fixes

### NURU_P001: Invalid Parameter Syntax

**Problem**: Using wrong bracket syntax for parameters

```csharp
// ❌ Error: Invalid syntax
builder.Map("deploy <env>").WithHandler(handler).AsCommand().Done();  // Should use curly braces

// ✅ Correct
builder.Map("deploy {env}").WithHandler(handler).AsCommand().Done();
```

### NURU_P002: Unbalanced Braces

**Problem**: Missing opening or closing brace

```csharp
// ❌ Error: Missing closing brace
builder.Map("deploy {env").WithHandler(handler).AsCommand().Done();

// ❌ Error: Missing opening brace
builder.Map("deploy env}").WithHandler(handler).AsCommand().Done();

// ✅ Correct
builder.Map("deploy {env}").WithHandler(handler).AsCommand().Done();
```

### NURU_P003: Invalid Option Format

**Problem**: Malformed option syntax

```csharp
// ✅ Correct: Double-dash for long options
builder.Map("build --verbose").WithHandler(handler).AsCommand().Done();

// ✅ Correct: Single dash, single character
builder.Map("build -v").WithHandler(handler).AsCommand().Done();

// ✅ Correct: Single dash, multi-character (dotnet/msbuild style)
builder.Map("build -bl").WithHandler(handler).AsCommand().Done();

// ✅ Best: Provide both long and short forms
builder.Map("build --verbose,-v").WithHandler(handler).AsCommand().Done();
```

Single-dash options support multi-character names (`-bl`, `-verbosity`) to model
real-world tools like dotnet and msbuild. Matching is exact, so POSIX-style flag
grouping (`-la` meaning `-l -a`) is not supported.

### NURU_P004: Invalid Type Constraint

A type constraint must start with a letter or underscore. The remaining characters can be letters, digits, or underscores.

```csharp
// ❌ NURU_P004 because the name contains a hyphen
builder.Map("process {id:my-type}").WithHandler(handler).AsCommand().Done();

// ✅ Use int for an integer ID
builder.Map("process {id:int}").WithHandler(handler).AsCommand().Done();
```

A valid identifier such as `integer` passes the parser. If the analyzer cannot resolve the name, it reports NURU_S010. See [Supported Types](../reference/supported-types.md).

### NURU_S001: Duplicate Parameter Names

**Problem**: Same parameter name used multiple times

```csharp
// ❌ Error: Parameter 'arg' appears twice
builder.Map("run {arg} {arg}").WithHandler(handler).AsCommand().Done();

// ✅ Correct: Use unique names
builder.Map("run {source} {dest}").WithHandler(handler).AsCommand().Done();
```

### NURU_S002: Conflicting Optional Parameters

**Problem**: Multiple optional positional parameters create ambiguity

```csharp
// ❌ Error: Which parameter gets the value?
builder.Map("deploy {env?} {version?}").WithHandler(handler).AsCommand().Done();
// If user types "deploy v2.0", is it env or version?

// ✅ Correct: Only last parameter optional
builder.Map("deploy {env} {version?}").WithHandler(handler).AsCommand().Done();

// ✅ Alternative: Use options for multiple optional values
builder.Map("deploy {env} --version? {ver?}").WithHandler(handler).AsCommand().Done();
```

### NURU_S003: Catch-all Not at End

**Problem**: Catch-all parameter must be last

```csharp
// ❌ Error: Catch-all in middle
builder.Map("exec {*args} {script}").WithHandler(handler).AsCommand().Done();

// ✅ Correct: Catch-all at end
builder.Map("exec {script} {*args}").WithHandler(handler).AsCommand().Done();
```

### NURU_S004: Mixed Catch-all with Optional

**Problem**: Cannot combine optional and catch-all parameters

```csharp
// ❌ Error: Invalid combination
builder.Map("run {script?} {*args}").WithHandler(handler).AsCommand().Done();

// ✅ Use one pattern:
builder.Map("run {script} {*args}").WithHandler(handler).AsCommand().Done();  // Required + catch-all
// OR
builder.Map("run {script?}").WithHandler(handler).AsCommand().Done();          // Just optional
```

### NURU_S006: Optional Before Required

**Problem**: An optional positional parameter must follow all required positional parameters and literals

```csharp
// ❌ Error: Optional before required
builder.Map("copy {source?} {dest}").WithHandler(handler).AsCommand().Done();

// ✅ Correct: Required first
builder.Map("copy {source} {dest?}").WithHandler(handler).AsCommand().Done();
```

### NURU_S010: Unknown Type Constraint

**Problem**: A typed parameter or option names no conversion the generator knows. A constraint must be a built-in type, an enum handler parameter, or a converter registered with `AddTypeConverter()` (its target type name or its `ConstraintAlias`).

```csharp
// ❌ Error: no converter for "point"
builder.Map("move {to:point}").WithHandler((Point to) => to.X).AsCommand().Done();

// ✅ Correct: register the converter whose ConstraintAlias => "point"
builder
  .AddTypeConverter(new PointConverter())
  .Map("move {to:point}").WithHandler((Point to) => to.X).AsCommand().Done();
```

The generator reads `ConstraintAlias` from the converter source, so it must return a constant string (`=> "point"` or a `const`).

A typed catch-all (`{*points:T}`) converts built-in element types only (every built-in type, `Uri`, `FileInfo`, and `DirectoryInfo` included), and a repeated option (`--at {at:T}*`) converts built-in and enum elements. A custom converter constraint on either reports NURU_S010.

NURU_S010 is the only error such a route produces: the generated code still compiles, so the build does not also report CS0103 or CS0029 inside generated files.

### NURU_S011: Raw Catch-All Is Not Alone

**Problem**: A raw catch-all takes every remaining token. It cannot share the route with another parameter, an option, `--`, or a type constraint.

```csharp
// ❌ Error: raw catch-all plus an option
builder.Map("tail {**args} --verbose").WithHandler((string[] args, bool verbose) => 0).AsCommand().Done();

// ❌ Error: IsRaw without IsCatchAll
[Parameter(IsRaw = true)]
public string Args { get; set; } = "";

// ✅ Correct: leading literals only
builder.Map("tail {**args}").WithHandler((string[] args) => 0).AsCommand().Done();
```

The endpoint form is `[Parameter(IsCatchAll = true, IsRaw = true)]` on a `string[]`. `{*args}` is unchanged and does not report NURU_S011.

### Typed endpoints

`.Map<TEndpoint>()` takes no pattern argument. Put the route on `[NuruRoute]`.

```csharp
using TimeWarp.Mediator;
using TimeWarp.Nuru;

[NuruRoute("ping", Description = "Send a ping")]
public sealed class PingCommand : ICommand<Unit>
{
}

NuruApp app = NuruApp.CreateBuilder()
  .Map<PingCommand>()
  .Build();
```

`ICommand<T>` and `Unit` come from `TimeWarp.Mediator`. See [Endpoints](endpoints.md).

## IDE Integration

The analyzer works automatically in all modern .NET IDEs:

| IDE | Support |
|-----|---------|
| Visual Studio 2022+ | ✅ Full support |
| Visual Studio Code (C# extension) | ✅ Full support |
| JetBrains Rider | ✅ Full support |
| Command-line (`dotnet build`) | ✅ Full support |

### What You See

Errors appear in multiple places:
- **Code editor**: Red squiggles under problematic code
- **Error List**: Detailed error messages with error codes
- **Build output**: Compilation errors with file/line references
- **IntelliSense**: Real-time feedback as you type

## Practical Example

### Before Analyzer

```csharp
// This code would compile, then fail at runtime
builder.Map("deploy <env?> <ver?>").WithHandler(handler).AsCommand().Done();
//                      ↑       ↑
//                Multiple problems invisible until runtime
```

### With Analyzer

```csharp
// Build fails immediately with clear errors:
// NURU_P001: Invalid parameter syntax - use {env} not <env>
// NURU_S002: Conflicting optional parameters
builder.Map("deploy <env?> <ver?>").WithHandler(handler).AsCommand().Done();
```

### Fixed Code

```csharp
// Errors fixed, builds successfully
builder.Map("deploy {env} --version? {ver?}").WithHandler(handler).AsCommand().Done();
```

## Benefits

| Without Analyzer | With Analyzer |
|------------------|---------------|
| Errors found at runtime | Errors found at compile-time |
| Cryptic runtime messages | Clear, actionable error messages |
| Trial-and-error debugging | Instant feedback in IDE |
| Production failures possible | Guaranteed valid routes |

## Suppressing Diagnostics

If you have a valid reason to suppress an error (rare), you can:

### Using #pragma

```csharp
#pragma warning disable NURU_S002
builder.Map("risky {a?} {b?}").WithHandler(handler).AsCommand().Done();  // NOT RECOMMENDED
#pragma warning restore NURU_S002
```

### Using .editorconfig

```ini
[*.cs]
dotnet_diagnostic.NURU_S002.severity = warning  # Downgrade to warning
# or
dotnet_diagnostic.NURU_S002.severity = none     # Completely suppress
```

### In project file

```xml
<PropertyGroup>
  <NoWarn>$(NoWarn);NURU_S002</NoWarn>
</PropertyGroup>
```

⚠️ **Warning**: Suppressing errors can lead to runtime failures. The analyzer exists to prevent patterns that will fail at runtime.

## Severity Values

There is no `NURU_DEBUG` diagnostic id.

### Available Severity Values

| Value | Description |
|-------|-------------|
| `none` | Diagnostic completely suppressed |
| `silent` | Same as `none` |
| `suggestion` | Shows as informational message |
| `warning` | Shows as compiler warning |
| `error` | Shows as compiler error |

**Note:** `info` is NOT a valid severity value (common mistake).

## All Error Codes

### Builder arguments (NURU_D###)

**NURU_D001** is a build error. The generator cannot read a builder argument. The diagnostic points to the value or argument list to change.

| Call that fails | Example fix |
|---|---|
| `ConfigureHelp(o => o.ShowCompletionRoutes = runtimeFlag)` | Use a constant such as `true`. Each entry in `o.ExcludePatterns = ["*-debug"]` must also be constant. |
| `AddRepl(o => o.AutoStartWhenEmpty = args.Length == 0)` | Use `AddRepl(o => o.AutoStartWhenEmpty = true)`. Nuru checks for empty arguments at runtime. |
| `DiscoverEndpoints(groups)` | Pass individual types, as in `DiscoverEndpoints(typeof(AdminGroup))`. |
| `AddBehavior(behaviorType)` | Use `AddBehavior(typeof(LoggingBehavior))`. |
| `AddTypeConverter(converter)` | Construct the converter inline with `AddTypeConverter(new CustomTypeConverter())`. |
| `ConfigureServices(callback)` with a delegate variable | Use an inline lambda such as `ConfigureServices(s => s.AddSingleton<IClock, Clock>())` or a method group the generator can resolve. |

### Parse Errors (NURU_P###)

| Code | Description |
|------|-------------|
| NURU_P001 | Invalid parameter syntax (wrong brackets) |
| NURU_P002 | Unbalanced braces |
| NURU_P003 | Invalid option format |
| NURU_P004 | Invalid type constraint |
| NURU_P005 | Invalid character in pattern |
| NURU_P006 | Unexpected token |
| NURU_P007 | Null route pattern |

### Semantic Errors (NURU_S###)

| Code | Description |
|------|-------------|
| NURU_S001 | Duplicate parameter names |
| NURU_S002 | Conflicting optional parameters |
| NURU_S003 | Catch-all not at end |
| NURU_S004 | Mixed catch-all with optional |
| NURU_S005 | Option with duplicate alias |
| NURU_S006 | Optional before required |
| NURU_S007 | Invalid end-of-options separator |
| NURU_S008 | Options after end-of-options separator |
| NURU_S009 | Unresolved type converter type |
| NURU_S010 | Unknown type constraint |
| NURU_S011 | Raw catch-all is not alone |

## Related Documentation

- **[Routing Patterns](routing.md)** - Complete route syntax guide
- **[Supported Types](../reference/supported-types.md)** - Available type constraints
- **[Developer Guide: Using Analyzers](../../developer/guides/using-analyzers.md)** - Implementation details
