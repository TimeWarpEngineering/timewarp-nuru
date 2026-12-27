# Features

Detailed documentation of TimeWarp.Nuru's features and capabilities.

## Available Features

### [Routing](routing.md)
Web-style routing for CLI applications:
- Route pattern syntax (literals, parameters, options, catch-all)
- Type-safe parameter binding
- Supported types (int, double, DateTime, Guid, etc.)
- Optional parameters
- Complex scenarios and examples

### [Roslyn Analyzer](analyzer.md)
Compile-time validation of route patterns:
- Automatic installation (included with TimeWarp.Nuru package)
- Parse errors (NURU_P###)
- Semantic errors (NURU_S###)
- IDE integration
- Error suppression (when needed)

### [Logging](logging.md)
High-performance logging system:
- Microsoft.Extensions.Logging integration
- Console logging configuration
- Log level filtering
- Third-party provider integration (Serilog, NLog, Application Insights)
- Zero overhead when disabled

### [Auto-Help](auto-help.md)
Automatic help generation:
- Command-level help
- Parameter descriptions
- Option documentation
- Auto-generated usage examples

### [Built-in Routes](built-in-routes.md)
- `--version` - Assembly informational version, with the app name as a prefix when one is set. Registered by `NuruApp.CreateBuilder()`. There is no `-v` alias.
- `--check-updates` - Check GitHub for newer versions. Opt-in via `AddCheckUpdatesRoute()`.
- `--interactive, -i` - Enter REPL mode. Requires `AddRepl()`.
- Configuration via [Builder Configuration Options](../reference/nuru-app-options.md)

### [Agent invocation](agent-invocation.md)
How an agent calls a route with a large payload:
- `--capabilities`, then `--json-args -` or `--json-args @path`
- Exact `name` keys and argv-overrides-JSON
- App-level fat field when the app does not emit `invocation`

### [MCP hosting](mcp-hosting.md)
Every route as an MCP tool, from package `TimeWarp.Nuru.McpHost`:
- `AddMcpRoute()` adds a stdio `mcp` route; `WithNuruTools(app)` adds the tools to an existing MCP host, including streamable HTTP
- Tool names, schemas, and binding are the same as `--capabilities` and `--json-args`
- Real JSON Schema for object and array members, from the type the binder deserializes into
- Annotations from the endpoint kind, `[Destructive]`, `[OpenWorld]`, and `[Operation(Title)]` (or `[DisplayName]` on a route class), with a per-tool host override
- Defaults in the `default` keyword and in the description, for harnesses that drop `default`

### [Served apps](served-apps.md)
A warm local server for the app's own CLI, from package `TimeWarp.Nuru.Daemon`:
- `AddServeRoute()` adds `serve`, `serve --status` and `serve --stop` on a per-user Unix domain socket
- Matched routes forward to a running server; `--daemon` starts one, `--no-daemon` runs locally
- `[LocalOnly]` / `.LocalOnly()` keep a route in the CLI; the MCP host forwards to the same server

### [Neutral contracts](neutral-contracts.md)
Endpoints derived from `TimeWarp.Contracts` `[Operation]` requests:
- Option names, required members, defaults, enums, repeated scalars, and JSON members
- Group path from `[NuruRouteGroup]` or `[NuruCliBinding]`
- Mediator dispatch, `IResponseRenderer`, and problem details

### [Configuration](configuration.md)
Microsoft.Extensions.Configuration and DependencyInjection integration:
- Automatic loading from JSON files and environment variables
- Strongly-typed options with `IOptions<T>`
- Command-line configuration overrides (`--Section:Key=Value`)
- Startup validation with `IValidateOptions<T>`
- Service registration via `ConfigureServices`

### [Output Handling](output-handling.md)
Console stream management:
- stdout vs stderr separation
- Automatic JSON serialization
- Structured data output
- Piping and scripting support
- Best practices

### [REPL Key Bindings](repl-key-bindings.md)
Keyboard shortcuts for the interactive REPL:
- Default, Emacs, Vi, and VSCode profiles
- `key-bindings` lists Key, Function, and Description by category
- Filter by chord or function name

### [Shell Completion](shell-completion.md)
Automatic tab completion for CLI applications:
- One-line enablement
- Cross-platform support (bash, zsh, PowerShell, fish)
- Command, option, and enum completion
- Static (zero runtime overhead)
- Type-aware parameter hints
- Custom sources and directives: [Custom Completion Sources](custom-completion-sources.md)

### [Terminal Abstractions](terminal-abstractions.md)
Testable I/O and colored output:
- IConsole/ITerminal interfaces for testable CLI apps
- TestTerminal for unit testing output capture
- Fluent ANSI color extensions (`"text".Red().Bold()`)
- Lightweight Spectre.Console alternative
- Bright ANSI colors such as `"text".BrightBlue()`

### [Terminal Widgets](widgets.md)
Built-in widgets for formatted terminal output:
- **Rule**: Horizontal dividers with optional centered text
- **Panel**: Bordered boxes with headers and content
- **Table**: Columnar data with alignment and borders
- Fluent builder pattern for all widgets
- Full AOT and testability support

## Feature Highlights

| Feature | Benefit | Learn More |
|---------|---------|------------|
| 🎯 Web-Style Routing | Familiar syntax from web dev | [Routing](routing.md) |
| 🛡️ Compile-Time Validation | Catch errors before runtime | [Analyzer](analyzer.md) |
| ⚡ Zero-Overhead Logging | Optional, high-performance | [Logging](logging.md) |
| 📖 Auto-Help | No manual documentation | [Auto-Help](auto-help.md) |
| 🔧 Built-in Routes | Version, updates, REPL out-of-box | [Built-in Routes](built-in-routes.md) |
| 🤖 Agent invocation | `--capabilities` then `--json-args` | [Agent invocation](agent-invocation.md) |
| 🔌 MCP hosting | Routes as MCP tools, same names and arguments | [MCP hosting](mcp-hosting.md) |
| 🔥 Served apps | Warm local server the CLI forwards to | [Served apps](served-apps.md) |
| ⚙️ Configuration | IOptions<T> and DI integration | [Configuration](configuration.md) |
| ⌨️ REPL Key Bindings | Shortcuts and `key-bindings` | [REPL Key Bindings](repl-key-bindings.md) |
| ⌨️ Shell Completion | Tab completion in all shells | [Shell Completion](shell-completion.md) |
| 🎨 Colored Output | Testable ANSI colors | [Terminal Abstractions](terminal-abstractions.md) |
| 📊 Terminal Widgets | Tables, panels, rules | [Widgets](widgets.md) |
| 🔒 Type Safety | Strong typing throughout | [Routing](routing.md#type-safety) |
| 🚀 Native AOT | Fast startup, small binaries | [Deployment](../guides/deployment.md) |

## Related Documentation

- **[Getting Started](../getting-started.md)** - Quick start guide
- **[Use Cases](../use-cases.md)** - Real-world patterns
- **[Tools](../tools/)** - Supporting tools (MCP Server)
- **[Reference](../reference/)** - Technical specs
