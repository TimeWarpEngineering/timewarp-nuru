# TimeWarp.Nuru Samples

> 🚀 **DSL-First Organization**: Samples organized by DSL paradigm for clarity

## Quick Start

Choose your paradigm based on your needs:

| If you need... | Go to |
|----------------|-------|
| **Testability & DI** | [`endpoints/`](./endpoints/) |
| **Simple scripts** | [`fluent/`](./fluent/) |
| **Migration examples** | [`hybrid/`](./hybrid/) | ⚠️ Edge Cases |

## DSL Paradigms Explained

### ⭐ Endpoint DSL

**Class-based, attribute-driven approach**

```csharp
[NuruRoute("greet", Description = "Greet someone")]
public sealed class GreetCommand : IQuery<Unit>
{
  [Parameter] public string Name { get; set; } = "";

  public sealed class Handler : IRequestHandler<GreetCommand, Unit>
  {
    public ValueTask<Unit> Handle(GreetCommand c, CancellationToken ct)
    {
      Console.WriteLine($"Hello, {c.Name}!");
      return Unit.ValueTask;
    }
  }
}

// In your main file:
NuruApp app = NuruApp.CreateBuilder()
  .DiscoverEndpoints()
  .Build();
```

**Best for:**
- ✅ Production applications
- ✅ Complex business logic
- ✅ Unit testing
- ✅ Dependency injection
- ✅ Team collaboration

**Learning Path:**
1. `endpoints/01-hello-world/` - Start here
2. `endpoints/02-calculator/` - Complex example
3. `endpoints/03-syntax/` - All route patterns

---

### 🚀 Fluent DSL

**Functional, inline approach**

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("greet {name}")
    .WithHandler((string name) => $"Hello, {name}!")
    .AsQuery()
    .Done()
  .Build();
```

**Best for:**
- ✅ Quick scripts
- ✅ Simple tools
- ✅ One-off utilities
- ✅ Maximum performance

**Learning Path:**
1. `fluent/01-hello-world/` - Start here
2. `fluent/02-calculator/` - Full calculator
3. `fluent/03-syntax/` - All route patterns

---

### ⚠️ Hybrid

**Mixing both paradigms** (rarely needed)

Only use hybrid patterns for:
- Migration scenarios (temporary)
- Performance optimization (measured)
- Educational demonstrations

**See:** `hybrid/03-when-to-mix/hybrid-decision-guide.md`

> **Warning**: Most applications should pick ONE paradigm. Mixing adds complexity.

---

## Sample folders

- [Endpoints](endpoints/) — class-based commands and handlers
- [Fluent](fluent/) — inline routes and handlers
- [Hybrid](hybrid/) — migration and shared pipelines
- [Configuration](configuration/) — application settings
- [Editions](editions/) — publish subsets of a CLI
- [Aspire and OpenTelemetry](aspire-otel/) — tracing and metrics

## Choosing a DSL

### Use **Endpoint DSL** when:
- Building production systems
- You need unit tests
- Working with a team
- Complex dependency injection
- Long-term maintainability

### Use **Fluent DSL** when:
- Writing one-off scripts
- Maximum performance is critical
- Simple tools and utilities
- Quick prototyping

### Use **Hybrid** when:
- Migrating from one paradigm to another (temporary)
- Specific measured performance needs
- Educational purposes

---

## Running Samples

Run these examples from the repository root:

```bash
# Run any sample
dotnet run samples/endpoints/01-hello-world/endpoint-hello-world.cs
dotnet run samples/fluent/01-hello-world/fluent-hello-world-lambda.cs

# Most samples support --help
dotnet run samples/endpoints/02-calculator/calculator.cs -- --help
```

---

## Additional Resources

- **Documentation**: See the [user guides](../documentation/user/overview.md)
- **API Reference**: Run `dotnet run -- --help` on any sample
- **Testing**: See [Nuru tests](../tests/timewarp-nuru-tests/)

---

## Philosophy

> Developers typically pick ONE DSL paradigm and commit to it, similar to ASP.NET Minimal APIs vs Controllers.

The DSL-first organization helps you:
- **Identify** the pattern from the path alone
- **Learn** by comparing equivalent Fluent and Endpoint samples
- **Choose** the right paradigm for your use case
