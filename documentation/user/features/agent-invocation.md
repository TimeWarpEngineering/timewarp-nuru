# Agent invocation

An agent discovers a Nuru CLI with `--capabilities`, then invokes a route with `--json-args`. Route literals stay on argv. Every parameter and option value may come from one JSON object. Keys are the `name` strings on `parameters[]` and `options[]`. There is no second schema.

```bash
myapp --capabilities
myapp apply_patch --json-args - <<'EOF'
{
  "solution": "/abs/path/to.sln",
  "patch": "--- a/Foo.cs\n+++ b/Foo.cs\n@@\n-old\n+new\n",
  "check-only": true
}
EOF
```

The same object can come from a file:

```bash
myapp apply_patch --json-args @./apply-patch.json
```

## Capabilities

`--capabilities` prints a `CapabilitiesResponse`. Routes are one flat `endpoints` array. Each entry has `pattern`, `groupPath`, `aliases`, `kind`, `parameters[]`, and `options[]`. A grouped route carries its group prefix segments in `groupPath`, and an ungrouped route has `groupPath: []`. Groups do not nest endpoints. When a `[NuruRouteGroup]` sets `Description`, the top-level `groups` array lists that group as `{ "path": [...], "description": "..." }`, with the same segments its endpoints carry in `groupPath`. The array is omitted when no group has a description. The optional `invocation` object names the transport. Every generated app emits it. An endpoint with no parameters accepts `--json-args '{}'` and rejects unknown keys.

```json
"invocation": {
  "jsonArgs": "--json-args",
  "stdin": "-",
  "filePrefix": "@",
  "merge": "argvOverridesJson",
  "unknownKeys": "error"
}
```

`invocation` is nullable. A document that omits it still deserializes, and `Invocation` is null. A reader that does not declare the property ignores the JSON field. `TimeWarp.Nuru.Search` indexes only each endpoint's pattern, description, and group path. It does not store `invocation` or include it in search results.

`parameters[]` and `options[]` remain the schema. The one exception is a member that binds as one JSON value (`type` `json` plus the CLR type name): it also carries `schema`, the JSON Schema of that type exported from the source-generated metadata the `--json-args` binder deserializes with. Its property names, required members (`required` and constructor parameters), nullability and string-enum values are therefore what binds. A nested property's `[Description]` becomes its `description`. The root type includes `"null"` only when the member is nullable.

A type with its own `[JsonConverter]` (other than the string-enum converter) that implements `IParsable<TSelf>`, such as a typed ID, is published as `{"type":"string"}`. The exporter cannot see what a custom converter writes, so the generator finds these types at build time. The rule applies at the member root, inside an object, as array items, and as dictionary values. A type with a public `Guid Value` property also gets `"format":"uuid"`. A nullable value type or a nullable property publishes `["string","null"]`, and a `[Description]` is kept. When the member's own type is such a type, `--json-args` and MCP arguments take a JSON string for it, for example `{"Owner":"6f1c1c2e-3b7a-4d38-9c1e-0a7b9f6d2e11"}`. Any other custom converter still publishes an untyped node.

```json
{
  "name": "Notes",
  "type": "json CalculatorContracts.Endpoints.LabeledAmount[]",
  "required": false,
  "isFlag": false,
  "isRepeated": false,
  "defaultValue": "[]",
  "schema": {
    "type": "array",
    "items": {
      "type": "object",
      "properties": { "Label": { "type": "string" }, "Amount": { "type": "number" } },
      "required": ["Label"]
    }
  }
}
```

Each endpoint ends with `returnType`: the CLR type name of the result (the awaited type for an async handler, without `global::`) and how the CLI writes it.

```json
"returnType": {
  "name": "double",
  "kind": "primitive"
}
```

| `kind` | Result types | CLI output |
|--------|--------------|------------|
| `unit` | `void`, `Task`, `TimeWarp.Mediator.Unit` (name `void` for the first two) | nothing |
| `primitive` | `string`, numeric types, `bool`, `char`, `Guid`, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan` | text |
| `json` | anything else, including nullable value types, enums, arrays, and records | JSON |

An endpoint that returns `OneOf<TSuccess, SharedProblemDetails>` is described by `TSuccess`, because the CLI writes the success value to stdout and the problem to stderr with an exit code. `IQuery<OneOf<string, SharedProblemDetails>>` is `{"name": "string", "kind": "primitive"}`. Any other `OneOf` is `json` under its own name.

`returnType` is nullable for the same reason as `invocation`: a document from a CLI built before it existed still deserializes, with `ReturnType` null.

Every generated endpoint includes `literalWords`, the literal words of its main spelling in order, including the group prefix. The array excludes parameters, options, descriptions and `--`. For example, `remote {name} show` gives `["remote", "show"]`. MCP uses these words to name the tool. An endpoint with no literal words emits `[]`. Documents from older CLIs may omit this member, so it deserializes as null.

The following members appear only when the route declares them.

| Member | Declared with | Meaning |
|--------|---------------|---------|
| `destructive` | `[TimeWarp.Contracts.Destructive]` (`true`) or `[Destructive(false)]` on the endpoint class | The route may delete or overwrite data, or (`false`) it only adds |
| `localOnly` | `[LocalOnly]` (endpoint class) or `.LocalOnly()` (fluent route) | A served app never forwards it to its server (see [Served apps](served-apps.md)) |
| `openWorld` | `[TimeWarp.Contracts.OpenWorld]` (`true`) or `[OpenWorld(false)]` on the endpoint class | The route reaches outside the app (the web, a remote service), or (`false`) it works only on local state |
| `title` | `[Operation(Title = "...")]` on a contract, or `[DisplayName("...")]` on a `[NuruRoute]` class that is not an operation | A human-readable name. Blank or whitespace `Title` publishes nothing |
| `details` | `[Operation(Details = "...")]` | Long text for CLI help and MCP tool descriptions. Nuru omits blank or whitespace-only text. |

## MCP

`TimeWarp.Nuru.McpHost` serves the same routes as MCP tools: `AddMcpRoute()` adds a stdio `mcp` route, and `WithNuruTools(app)` adds the tools to an existing MCP host. A tool's name is the route's literal words joined by `_`. Its input schema is built from this catalog, and `tools/call` uses the binder described below. A tool therefore takes exactly the arguments `--json-args` takes for that route and returns the text the CLI prints. See [MCP hosting](mcp-hosting.md).

## In-process catalog

A host that runs in the same process as the app reads the catalog without spawning the CLI. `NuruApp.CapabilitiesResponse` returns the `CapabilitiesResponse` that `--capabilities` prints, and `CapabilitiesResponse.FilterByGroup(group)` returns the document `--capabilities --group-filter {group}` prints. The source generator builds the catalog at compile time, so neither call uses reflection, and both work under AOT.

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .WithName("myapp")
  .DiscoverEndpoints()
  .Build();

CapabilitiesResponse catalog = app.CapabilitiesResponse;    // same as: myapp --capabilities
CapabilitiesResponse admin = catalog.FilterByGroup("admin"); // same as: myapp --capabilities --group-filter admin

foreach (EndpointCapability endpoint in catalog.Endpoints)
{
  Console.WriteLine($"{endpoint.Pattern} -> {endpoint.ReturnType?.Kind}");
}
```

- The catalog is attached by the generated interceptor for the app's `Build()` call, so it is available before `RunAsync()`. An app whose `Build()` the generator did not see gets it at the start of `RunAsync()`. A `NuruApp` with no generated catalog throws `InvalidOperationException`.
- `CapabilitiesResponse` is built on first access and cached. `--capabilities` serializes that same instance, so the two cannot drift. Treat it as read-only.
- `FilterByGroup` splits the filter on `.` and compares each segment ignoring case. It returns a new response with `filter.group` set.
- Each app built in one assembly has its own catalog with only its own routes.

## In-process bind and invoke

A host that gets a JSON object from somewhere other than argv (an MCP `tools/call`, a batch file, a daemon request) binds it to a route and runs that route in the same process. Binding uses the same generated code as `--json-args`, so the rules below apply unchanged.

```csharp
using JsonDocument doc = JsonDocument.Parse("""{"env":"prod","count":3}""");

if (!app.TryBind("deploy {env} --count {count:int}", doc.RootElement, out NuruBoundRequest? request, out NuruBindError? error))
{
  // error.NuruBindErrorKind, error.Key, and error.Message (the text --json-args prints)
  return Fail(error.Message);
}

object? result = await app.InvokeAsync(request, cancellationToken); // typed result, nothing written

using TestTerminal text = new();
int exitCode = await app.RenderAsync(request, result, text);        // the CLI's text, when a host wants it
```

- `TryBind(route, arguments, out request, out error)` names the route by its catalog `pattern` (ordinal). `arguments` is a JSON object; `default(JsonElement)` binds no arguments. No argv is parsed: the binder sees only the route's literal words, so every parameter and option comes from JSON. Keys, types, `null`, arrays, defaults, and the first failure reported are the same as `--json-args` without argv.
- `NuruBindError.NuruBindErrorKind` is `UnknownRoute`, `NotAnObject`, `UnknownKey`, `MissingValue`, `WrongType`, `InvalidValue`, or `UnexpectedArgument`. `Key` is the JSON key the failure is about, or null. `Message` is the line `--json-args` writes to stderr.
- A JSON member (an object or array property of an operation) whose value does not deserialize, such as an unknown enum name inside an array item, a nested type mismatch, or a nested value that does not parse, is `InvalidValue` for that member. `Message` names the member and the JSON path inside it, for example `Steps: $[0].Tool: The JSON value could not be converted to ...`. It is never a crash or a `Faulted` handler error.
- `InvokeAsync(request, cancellationToken)` runs the same configuration, services, command scope, `INuruBehavior` chain, and handler (or mediator dispatch) as the CLI. It returns the handler's result boxed, without writing it: for `OneOf<T, SharedProblemDetails>` the `OneOf` itself, and null for `void` or `Unit`. Handler exceptions propagate. It throws `InvalidOperationException` when route execution stops before the handler (for example, no handler is registered), and `ArgumentException` for a request another app bound.
- `RenderAsync(request, result, terminal)` writes the result as the CLI does for that route: a registered or declared `IResponseRenderer<T>`, problem details to stderr, otherwise the output strategy (`returnType.kind`). It returns the exit code the CLI would: the problem status, otherwise 0. `RenderAsync(request, result, terminal, context)` renders the result of `InvokeAsync(request, context, …)` as the rest of that call: it starts from the exit code the handler set (`NuruCallContext.CurrentExitCode`), resolves paths against the call's working directory, and returns the call's exit code (the problem status overwrites the handler's code). The daemon and MCP hosts render this way.
- The binder and invoker are attached with the catalog, by the generated `Build()` interceptor, so an app that is built but never run supports them. The code is generated: no reflection, AOT-safe.
- Calls may run concurrently. Each `InvokeAsync` and standalone `RenderAsync` call runs in its own `NuruCallContext`: its own exit code and service scope, never `Environment.ExitCode`. `InvokeAsync(request, context, cancellationToken)` also gives the call its own terminal and working directory (`new NuruCallContext(terminal, workingDirectory) { CaptureConsole = true }`), which is how the daemon and MCP hosts run each call. `[Exclusive]` / `.Exclusive()` routes run one at a time. See [Served apps](served-apps.md#concurrent-calls).

## `--json-args`

`--json-args` takes one value. There is no short alias. The value is a separate argv token.

| Value | Meaning |
|-------|---------|
| `-` | Read stdin to EOF as UTF-8 JSON. A pipe and a heredoc both use this. |
| `@path` | Read that filesystem path as UTF-8 JSON. `~/` may be expanded. |
| `{...}` | Inline JSON object. Use this for tests and tiny calls. It still counts against `ARG_MAX`. |

Any other value exits 1. Attaching the value with `--json-args=` or `--json-args:` also exits 1. Nuru treats `/json-args={}` and `/json-args:{}` as ordinary positional values. The `@` prefix is special only as the value of `--json-args`.

Inside the REPL, `-` exits 1. `@path` and a quoted inline object work there.

## Exact names

Copy each key from the catalog `name`. Comparison is ordinal. An `alias` does not match a JSON key. Authors who want `check-only` or `checkOnly` declare that long form. Agents copy `name`.

## Merge

Argv overrides JSON for the same `name`. A key only in JSON is used. A key only in argv is used. When both set a repeated option, the argv list replaces the JSON array. Absent keys leave the argv value or the default. JSON `null` is a type error for a non-nullable value and clears a nullable reference.

`bool` values are JSON booleans. Numbers are JSON numbers. Enums and other strings are JSON strings. A repeated option is a JSON array. A catch-all is an array of strings.

## App-level fat field

An app that does not emit `invocation` can still take one large field in the handler. The handler interprets the option value. Document the sentinel in that option's description so `--capabilities` shows it. Only one such option can use `-` per process. Each app defines its own errors and merge rules.

```csharp
[Option("patch", Description = "Unified diff; '-' reads stdin, '@path' reads a file")]
public string Patch { get; set; } = "";
```

The handler reads stdin when `Patch` is `-`, the path after `@`, or the literal. Callers pipe or use a heredoc. This is an application convention. The Nuru contract is `--json-args`.

## Related documentation

- **[MCP hosting](mcp-hosting.md)** - the same routes as MCP tools, with the same names and arguments
- **[Built-in Routes](built-in-routes.md)** - `--capabilities` and `--json-args` beside the other built-ins
- **[Auto-Help](auto-help.md)** - root help lists `--json-args`; per-route help says values may come from it
