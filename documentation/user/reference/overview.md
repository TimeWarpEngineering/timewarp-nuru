# Reference

Technical reference materials for TimeWarp.Nuru.

## Available References

### [Builder API](builder-api.md)
Complete reference for `NuruApp.CreateBuilder()` fluent API:
- Route definition with `.Map()` and endpoint configuration
- Application configuration (DI, settings, telemetry)
- REPL and shell completion setup
- Handler signatures and return values

### [Performance](performance.md)
How to interpret cold and warm runs and where to find Native AOT measurements.

### [Supported Types](supported-types.md)
Complete list of supported parameter types:
- Built-in type converters
- Type syntax in route patterns
- Custom type converter implementation
- Nullable type handling
- Array and collection support

### [Builder Configuration Options](nuru-app-options.md)
Options for the fluent builder methods (`AddRepl`, `UseTelemetry`, `EnableCompletion`, `ConfigureHelp`):
- REPL customization (prompt, history, key bindings)
- Telemetry configuration (tracing, metrics, logging)
- Shell completion sources
- Help output filtering
- Built-in route control

## Quick Reference

### Performance

[Benchmark results from November 21, 2026](../../../benchmarks/timewarp-nuru-benchmarks/results/2026-11-21-analysis.md) on an AMD Ryzen 9 7950X3D running Ubuntu 26.04 LTS with .NET 11.

### Supported Types

Common types supported out of the box:

```csharp
{param:string}    // Default if no type specified
{count:int}       // Int32
{factor:double}   // Double
{enabled:bool}    // Boolean
{date:DateTime}   // DateTime
{id:Guid}         // Guid
{value:long}      // Int64
{price:decimal}   // Decimal
{duration:TimeSpan} // TimeSpan
```

See [Supported Types](supported-types.md) for complete list and custom types.

## Related Documentation

- **[Features](../features/)** - Feature documentation
- **[Guides](../guides/)** - Implementation guides
- **[Developer Documentation](../../developer/)** - Internal architecture
