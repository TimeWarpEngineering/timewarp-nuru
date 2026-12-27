# Glossary

Shared meanings for words this repository uses.

When an agent or reviewer has to ask what a term or acronym means, or sees one used two ways, the definition goes into `glossary.md` in the same PR.

## Terms

| Term | Meaning |
|------|---------|
| built-in type | A route type constraint the generator converts with no registered converter: the `TypeConversionMap` set (the numeric and `char`/`bool`/`string` keywords, `Guid`, `DateTime`, `DateTimeOffset`, `TimeSpan`, `DateOnly`, `TimeOnly`, `Version`, `IPAddress`, `BigInteger`, `Uri`, `FileInfo`, `DirectoryInfo`). Most convert with `TryParse`; `Uri` uses `Uri.TryCreate` and `FileInfo`/`DirectoryInfo` their constructor. All of them also convert per element in a typed catch-all and a repeated option. Not limited to types with `TryParse`. An endpoint `[Parameter]`/`[Option]` property binds that same set, including `FileInfo`, `DirectoryInfo`, and `IPAddress`. On 4.0.0-beta.14 those three properties did not bind (`Version` did). |
| base endpoint | The OTLP collector URL from `OTEL_EXPORTER_OTLP_ENDPOINT` or `NuruTelemetryOptions.OtlpEndpoint`. With `http/protobuf`, each signal posts to `{base}/v1/{signal}`. |
| signal | One OpenTelemetry data kind: traces, metrics, or logs. Each has its own exporter and its own OTLP path. |

## Route patterns and arguments

For the pattern `deploy {env} --tag,-t {name}* --force`, the arguments in
`deploy prod -t blue --tag green --force` bind `env` to `prod`, collect
`blue` and `green` in order, and set the force flag.

| Term | Meaning |
|------|---------|
| Route pattern | A template that declares which command-line arguments a handler accepts. |
| Argument | One input string supplied to the application, such as `prod`. |
| Literal segment | A fixed word such as `deploy`. Consecutive literals can name a command and its subcommand. |
| Positional parameter | A named slot filled by position. `{env}` is required and `{env?}` is optional. |
| Catch-all | A trailing parameter that collects remaining positional arguments into an array. `{*files}` follows option parsing rules. A raw catch-all such as `{**args}` passes through all tokens after the leading literals, including option spellings. |
| Option | A named input with a dash prefix. A boolean option (flag) such as `--force` takes no value. A value-bearing option such as `--tag {name}` binds a parameter. |
| Option alias | Another spelling of the same option, such as `-t` in `--tag,-t`. |
| Repeated option | The `*` after the value in `--tag {name}*` collects values across occurrences of the option. |
| End-of-options separator | A standalone `--` ends option parsing. A pattern that declares the separator requires it in the input. |
| Type constraint | The type annotation in a parameter, such as `int` in `{count:int}`, that selects how to convert the argument. |
| Custom type converter | An implementation of `IRouteTypeConverter` registered with `AddTypeConverter` to convert a value for a named constraint. |
| Handler | The code invoked with the bound values when a route matches. |
| Dependency injection (DI) | Supplying services to a handler or endpoint from the application's service registrations. |

## Parsing and dispatch

| Term | Meaning |
|------|---------|
| Lexer | Reads a route pattern and produces tokens. This step is called tokenization. |
| Token | A unit of pattern text with a kind (`RouteTokenType`) and a position in the input. Examples include an identifier and an opening brace. |
| Parser | Interprets the token sequence as literals, parameters and options and checks the pattern's structure. |
| `CompiledRoute` | The public result of `PatternParser.Parse`. Its `Segments` list contains a `RouteMatcher` for each segment in pattern order. The generator builds its own `SegmentDefinition` records from the parser’s syntax tree. |
| `RouteMatcher` | A description of one segment in a compiled route. An `OptionMatcher` describes an option and its value or flag. |
| Specificity | The score used to order competing route forms. Generated dispatch tries more specific forms first. |
| Binding | Converting matched arguments and assigning the resulting values to handler parameters or endpoint properties. |

## Acronyms

| Acronym | Expansion |
|---------|-----------|
| OTLP | OpenTelemetry Protocol, the wire format `UseTelemetry()` exports with (gRPC or `http/protobuf`). |
