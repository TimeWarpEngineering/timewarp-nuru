# Endpoint DSL Samples

> **Class-based, attribute-driven CLI development**

The **Endpoint DSL** provides:
- ✅ **Testability** - Handlers are testable classes
- ✅ **Dependency Injection** - Constructor injection support
- ✅ **Clean Architecture** - Separation of concerns
- ✅ **Discoverability** - Auto-discovery of [NuruRoute] classes
- ✅ **Type Safety** - Compile-time route validation

## Quick Example

```csharp
using TimeWarp.Mediator;
using TimeWarp.Nuru;
using TimeWarp.Terminal;

// Main program
NuruApp app = NuruApp.CreateBuilder()
  .DiscoverEndpoints()
  .Build();

return await app.RunAsync(args);

[NuruRoute("greet", Description = "Greet someone")]
public sealed class GreetCommand : IQuery<Unit>
{
  [Parameter(Description = "Name to greet")]
  public string Name { get; set; } = "";

  public sealed class Handler(ITerminal Terminal) : IRequestHandler<GreetCommand, Unit>
  {
    public ValueTask<Unit> Handle(GreetCommand c, CancellationToken ct)
    {
      Terminal.WriteLine($"Hello, {c.Name}!");
      return Unit.ValueTask;
    }
  }
}
```

## Sample folders

- [01-hello-world](01-hello-world/)
- [02-calculator](02-calculator/)
- [02-calculator-contracts](02-calculator-contracts/)
- [03-syntax](03-syntax/)
- [04-async](04-async/)
- [05-pipeline](05-pipeline/)
- [06-testing](06-testing/)
- [07-configuration](07-configuration/)
- [08-type-converters](08-type-converters/)
- [09-logging](09-logging/)
- [10-repl](10-repl/)
- [11-completion](11-completion/)
- [12-runtime-di](12-runtime-di/)
- [13-discovery](13-discovery/)
- [14-group-options](14-group-options/)
- [15-httpclient](15-httpclient/)
- [16-daemon](16-daemon/)
- [17-referenced-contracts](17-referenced-contracts/)

## When to Use Endpoint DSL

Use Endpoint DSL when you need:

1. **Unit Testing** - Handlers are easily testable
2. **Dependency Injection** - Full DI container support
3. **Complex Logic** - Separation of concerns with handlers
4. **Team Development** - Clear, consistent structure
5. **Long-term Maintenance** - Self-documenting code

## Key Attributes

### Route Definition
- `[NuruRoute("pattern")]` - Define route pattern
- `[NuruRouteGroup("prefix")]` - Group prefix (on base class)
- `[NuruRouteAlias("alias")]` - Alternative route name

### Parameters
- `[Parameter]` - Route parameter
- `[Option("name", "alias")]` - Command-line option
- `[ConfigurationKey("section")]` - Config section override

### Route Type Converters
- `[RouteTypeConverter(typeof(MyConverter))]` - Custom converter

## Running Samples

```bash
# Run a sample
dotnet run samples/endpoints/01-hello-world/endpoint-hello-world.cs

# With arguments
dotnet run samples/endpoints/02-calculator/calculator.cs -- add 5 3

# Show help
dotnet run samples/endpoints/02-calculator/calculator.cs -- --help

# Contracts-first sibling (options are the property names)
dotnet run samples/endpoints/02-calculator-contracts/calculator-contracts.cs -- calc add --X 2 --Y 3

# Endpoints from a referenced contracts assembly
dotnet run samples/endpoints/17-referenced-contracts/referenced-contracts.cs -- greet --Name Ada
```

## Comparison with Fluent DSL

| Aspect | Endpoint DSL | Fluent DSL |
|--------|--------------|------------|
| Testability | ⭐⭐⭐ Excellent | ⭐⭐ Limited |
| DI Support | ⭐⭐⭐ Full | ⭐⭐ Basic |
| Boilerplate | ⭐⭐ More | ⭐⭐⭐ Minimal |
| Performance | ⭐⭐⭐ Fast | ⭐⭐⭐ Fastest |
| Learning Curve | ⭐⭐ Moderate | ⭐⭐⭐ Easy |
| Team Scale | ⭐⭐⭐ Best | ⭐⭐ Good |

## See Also

- [Fluent DSL](../fluent/) - Alternative paradigm
- [Hybrid Patterns](../hybrid/) - When to mix (rarely)
- [Root Samples README](../) - Overview
