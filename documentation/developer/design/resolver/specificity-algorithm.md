# Specificity Algorithm

How the Resolver scores and matches routes to determine which handler should execute for a given input.

## Route Specificity Rules

The source generator scores each route form separately, including aliases. It adds the contributions of the segments in that form and emits match attempts in descending score order. A higher score gives a route an earlier attempt. The input still has to match.

| Segment | Example | Points |
|---|---|---:|
| Literal, including each group word | `deploy` | 1000 |
| Required positional parameter | `{id}` or `{id:int}` | 100 |
| Required option | `--config {file}` | 75 |
| Optional positional parameter | `{tag?}` | 50 |
| Optional option | `--verbose?` | 25 |
| Catch-all | `{*args}` | 10 |
| End-of-options separator | `--` | 0 |

An option and its value form one segment. Type constraints add no points. The score comes from the pattern, so an optional segment contributes even when the caller omits it.

See [SegmentDefinition](../../../../source/timewarp-nuru-analyzers/generators/models/segment-definition.cs) for the weights and [RouteForm](../../../../source/timewarp-nuru-analyzers/generators/models/route-form.cs) for the sum. The internal parsing project's compiler uses a separate scale that does not determine generated dispatch order.

## Progressive Interception Patterns

A specific command can handle a subset of the input accepted by a broader route. For example, consider these routes in the same app:

| Pattern | Calculation | Score |
|---|---|---:|
| `git commit --message {msg}` | 2 × 1000 + 75 | 2075 |
| `git commit` | 2 × 1000 | 2000 |
| `git {*args}` | 1000 + 10 | 1010 |
| `{*args}` | 10 | 10 |

- `git commit --message "Fix login"` matches the first route. The message value contributes no extra points.
- `git commit` skips the first route because the required option is missing, then matches the second.
- `git status` fails both literal prefixes and reaches `git {*args}`.
- `docker build` reaches the final catch-all.

## Equal Specificity

Equal scores preserve the generator's input order. For example, `git status` and `git commit` both score 2000 and their second literals distinguish them. Use distinct command words or required options to distinguish overlapping patterns. The analyzer can report duplicate or unreachable routes before dispatch.

## Boolean Flag Specificity

The pattern determines the points. In a fluent pattern, `test --verbose` scores 1075 and `test --verbose?` scores 1025. A flag bound to a Boolean handler parameter can still be absent at match time. An unbound `--verbose` acts as a required discriminator. See the [unreachable route example](#nuru_r003-unreachable-route).

## Catch-All and Wildcard Patterns

```csharp
// Specific command interception
.Map("docker run {image} --detach", (string image, bool detach) => {
    // Intercept detached runs
    DockerService.RunDetached(image);
})

// General docker command with args
.Map("docker {cmd} {*args}", (string cmd, string[] args) => {
    // Log all docker commands
    LogDockerCommand(cmd, args);
    Shell.Run("docker", cmd, args);
})

// Universal fallback
.Map("{cmd} {*args}", (string cmd, string[] args) => {
    // Everything else goes to shell
    Shell.Run(cmd, args);
})
```

## Key Design Principles

1. **Specificity Wins**: More specific routes always match before general ones
2. **Optional segments**: In a fluent pattern, mark optional segments with `?`. In an endpoint class, a nullable `[Parameter]` property is optional, and an `[Option]` is optional unless `IsRequired = true`.
3. **Progressive Enhancement**: Add specific intercepts without breaking general patterns
4. **Fallback Safety**: Always have a catch-all for unhandled cases
5. **Order Matters**: Equal scores preserve the order of route forms supplied to the generator
6. **No Type-Based Dispatch**: Type conversion failures are errors, not fallback triggers

## Option and Positional Argument Ordering

Options can appear **anywhere** in the command line - before, after, or interleaved with positional arguments. The router uses a two-pass approach:

1. **First pass:** Extract all options (flags and values) from the args, tracking consumed indices
2. **Second pass:** Remaining args are positional, processed in order

### Interleaved Options Example

Pattern: `copy {source} {dest} --verbose?`

All of these inputs are equivalent:
```bash
copy file1.txt file2.txt --verbose
copy file1.txt --verbose file2.txt
copy --verbose file1.txt file2.txt
```

Each results in: `source="file1.txt"`, `dest="file2.txt"`, `verbose=true`

### Option Value Syntax

Options that take values support two syntaxes:

```bash
# Space-separated (traditional)
--output file.txt
-o file.txt

# Equals syntax (also common)
--output=file.txt
-o=file.txt
```

Both are equivalent and result in the same binding.

### Negative Numbers as Positional Args

Option extraction only matches **defined options in the route pattern**, not arbitrary `-` prefixed tokens. This allows negative numbers to work correctly as positional arguments or option values:

Pattern: `delay {ms:int}`
```bash
delay -100          # ms = -100 (not treated as option)
```

Pattern: `process --count {n:int}`
```bash
process --count -5  # n = -5 (value is negative number, not an option)
process --count=-5  # n = -5 (equals syntax also works)
```

### End-of-Options Separator (`--`)

The `--` separator marks the end of options. Everything after `--` is treated as positional, even if it starts with `-`:

Pattern: `copy {source} {dest} --verbose?`
```bash
copy -- --weird-file.txt dest.txt
```
Result: `source="--weird-file.txt"`, `dest="dest.txt"`, `verbose=false`

This is useful when filenames or other arguments legitimately start with dashes.

## Compile-Time Route Validation

The Nuru source generator validates route patterns at compile time to catch common mistakes:

### NURU_R001: Overlapping Type Constraints

Detects routes with the same structure but different type constraints:

```csharp
// ❌ ERROR: NURU_R001
.Map("get {id:int}").WithHandler((int id) => ...)
.Map("get {id:guid}").WithHandler((Guid id) => ...)
// These have the same structure - type conversion failures are errors, not fallback
```

### NURU_R002: Duplicate Route Pattern

Detects when the exact same route pattern is defined multiple times:

```csharp
// ❌ ERROR: NURU_R002
.Map("deploy {env}").WithHandler((string env) => DeployA(env))
.Map("deploy {env}").WithHandler((string env) => DeployB(env))  // Duplicate!
```

### NURU_R003: Unreachable Route

Detects when one route makes another unreachable because it matches all the same inputs with equal or higher specificity:

```csharp
// ❌ ERROR: NURU_R003
.Map("deploy {env} --force").WithHandler((string env, bool force) => ...)  // 1175 pts
.Map("deploy {env}").WithHandler((string env) => ...)  // 1100 pts - UNREACHABLE!
// The --force route matches "deploy prod" (with force=false), shadowing the simpler route
```

The bound `--force` flag adds 75 points and accepts an omitted flag. The higher-scoring route therefore handles every input the simpler route accepts.

**Solution:** Either remove the unreachable route, or use a required option/literal to differentiate:

```csharp
// ✅ OK: Use literal to differentiate
.Map("deploy production --force").WithHandler(...)  // Only matches "deploy production --force"
.Map("deploy {env}").WithHandler(...)  // Matches other environments

// ✅ OK: Single route handles both cases
.Map("deploy {env} --force").WithHandler((string env, bool force) => {
    if (force) { /* forced deploy */ }
    else { /* normal deploy */ }
})
```

### NURU_R004: REPL AutoStartWhenEmpty Conflicts with Default Route

Detects a top-level default route (`""`) on an app that also enables REPL `AutoStartWhenEmpty`. The generated interceptor starts the REPL when `routeArgs.Length == 0` *before* user routes are matched, so the default route can never run.

```csharp
// ❌ ERROR: NURU_R004
.AddRepl(options => options.AutoStartWhenEmpty = true)
.Map("").WithHandler(() => "Hello")  // unreachable when no args are provided

// ❌ ERROR: NURU_R004 — same conflict for [NuruRoute("")] via Map<T>() or DiscoverEndpoints()
[NuruRoute("")]
public sealed class HelloQuery : IQuery<string> { /* ... */ }

// ✅ OK: "" inside a group still requires the prefix
.WithGroupPrefix("git").Map("").WithHandler(() => "git").Done()

// ✅ OK: start the REPL only with --interactive / -i
.AddRepl(options => options.AutoStartWhenEmpty = false)
.Map("").WithHandler(() => "Hello")

// ✅ OK: a required parameter never matches an empty argument list
[NuruRoute("")]
public sealed class Echo : IQuery<string>
{
    [Parameter] public string Text { get; set; } = "";
}
```

**Fix:** Remove the top-level default route, or set `AutoStartWhenEmpty` to `false`.

**Not a conflict:** `[NuruRoute("")]` with a required positional parameter, or with a required option, does not match `routeArgs.Length == 0`. `AutoStartWhenEmpty` only intercepts that empty list, so the route still runs when its required input is present. An optional parameter (`string?`) still matches the empty list and remains a conflict. A catch-all can bind an empty remainder and remains a conflict.

## Type Constraints and Route Selection

A required positional parameter contributes 100 points with or without a type constraint. Both `delay {ms:int}` and `delay {duration}` score 1100. An optional positional parameter contributes 50 either way.

If `delay {ms:int}` matches the command structure of `delay abc`, conversion of `abc` to an integer fails. The command reports a conversion error. Dispatch does not retry another route as a fallback.

### Recommended Patterns
Instead of relying on type-based fallback, use explicit patterns:
```csharp
// ✅ Explicit subcommands
.Map("get-by-id {id:int}").WithHandler(...)
.Map("get-by-name {name}").WithHandler(...)

// ✅ Flags for disambiguation
.Map("get --id {id:int}").WithHandler(...)
.Map("get --name {name}").WithHandler(...)

// ✅ Single route with handler logic
.Map("get {identifier}").WithHandler((string id) => {
    if (int.TryParse(id, out var numericId))
        return GetById(numericId);
    return GetByName(id);
})
```

## Common Patterns

### Gradual Feature Addition
```csharp
// Start: Simple passthrough
.Map("feature {*args}", (args) => Shell.Run("feature", args))

// Add: Validate dangerous operations
.Map("feature delete {id} --force", (string id, bool force) => {
    if (!force) return Error("Requires --force");
    Shell.Run("feature", "delete", id, "--force");
})

// Add: New native functionality
.Map("feature list --format {fmt?}", (string? fmt) => {
    var format = fmt ?? "table";
    return FeatureService.List(format);  // Native implementation
})
```

### Environment-Specific Handling
```csharp
// Production gets special treatment (most specific)
.Map("deploy production --config {cfg}", (string cfg) =>
    ProductionDeploy(cfg))

// Staging has relaxed rules (medium specific)
.Map("deploy staging {*opts}", (string[] opts) =>
    StagingDeploy(opts))

// Other environments (least specific)
.Map("deploy {env} {*opts}", (string env, string[] opts) =>
    StandardDeploy(env, opts))
```

## Related Documents

- [syntax-rules.md](../parser/syntax-rules.md) - Route pattern syntax and validation rules
- [parameter-optionality.md](../cross-cutting/parameter-optionality.md) - Nullability-based optionality design
- Analyzer diagnostics: NURU_R001, NURU_R002, NURU_R003, NURU_R004 - Compile-time route validation
