# Configuration and Dependency Injection

TimeWarp.Nuru integrates with Microsoft.Extensions.Configuration and Microsoft.Extensions.DependencyInjection, providing familiar patterns for .NET developers.

## Enabling Configuration

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Build();
```

Configuration is automatically loaded from these sources (in order of precedence):

1. `appsettings.json` - Shared configuration for all apps in the directory
2. `appsettings.{Environment}.json` - Environment-specific shared configuration
3. `{appname}.settings.json` - Application-specific configuration (detected from entry assembly)
4. `{appname}.settings.{Environment}.json` - Environment-specific application configuration
5. Environment variables
6. Command-line arguments (highest precedence)

All configuration files are optional. Later sources override earlier ones.

## Strongly-Typed Options

Define options classes that map to configuration sections:

```csharp
public class DatabaseOptions
{
  public string ConnectionString { get; set; } = string.Empty;
  public int TimeoutSeconds { get; set; } = 30;
}
```

**Convention**: A class named `DatabaseOptions` automatically binds to the `"Database"` configuration section (the "Options" suffix is stripped).

**Attribute override**: Use `[ConfigurationKey("SectionName")]` to specify a custom section:

```csharp
[TimeWarp.Nuru.ConfigurationKey("Api")]
public class ApiSettings
{
  public string BaseUrl { get; set; } = "https://api.example.com";
  public int TimeoutSeconds { get; set; } = 30;
}
```

## Using Options in Handlers

Inject `IOptions<T>` or `IConfiguration` directly into handler parameters:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .Map("db timeout")
    .WithHandler((IOptions<DatabaseOptions> options) => Console.WriteLine(options.Value.TimeoutSeconds))
    .AsQuery()
    .Done()
  .Build();

await app.RunAsync(args);
```

With source-generated DI, endpoint `Handler`, service and behavior constructors take `IOptions<T>`
the same way. Services and behaviors bind and validate options on first use. The section is `[ConfigurationKey]`,
or the type name with a trailing `Options` removed. `IOptionsSnapshot<T>` and `IOptionsMonitor<T>` are
not bound.

Mix route parameters with injected options:

```csharp
async Task CallApiAsync(string endpoint, IOptions<ApiSettings> apiOptions)
{
  ApiSettings api = apiOptions.Value;
  string fullUrl = $"{api.BaseUrl}/{endpoint}";
  Console.WriteLine($"Calling: {fullUrl}");
}
```

## Command-Line Overrides

Before `--`, an app with configuration reads `--Section:Key=value` as an override only
when no route declares `--Section` as a long option. A declared option takes precedence
and binds the text after the first colon as its value. Name matching is case-sensitive.

Enable configuration with `AddConfiguration()` or by consuming `IConfiguration`,
`IConfigurationRoot` or `IOptions<T>` in a handler or constructor. Without configuration,
the token stays in the routing input. Ordinary routes reject undeclared options,
including flat forms like `--mode=fast` and `--mode:fast`. Slash forms such as
`/mode=fast` and `/src:/dst` are ordinary values. Tokens after `--` never set configuration.
A [raw catch-all](routing.md#raw-catch-all) also receives overrides unchanged.

```bash
# Override single value
./myapp connect --Database:ConnectionString="Server=prod;Database=main"

# Override multiple values
./myapp run \
  --Database:Host=prod-server \
  --Database:Port=5433 \
  --Api:TimeoutSeconds=60
```

Command-line arguments have the highest precedence and override all other configuration sources.

## Configuration Validation

### Using IValidateOptions<T>

Create validators that implement `IValidateOptions<T>` for AOT-compatible validation:

```csharp
public class DatabaseOptionsValidator : IValidateOptions<DatabaseOptions>
{
  public ValidateOptionsResult Validate(string? name, DatabaseOptions options)
  {
    List<string> failures = [];

    if (string.IsNullOrWhiteSpace(options.ConnectionString))
      failures.Add("Connection string is required");

    if (options.TimeoutSeconds < 1 || options.TimeoutSeconds > 300)
      failures.Add("Timeout must be between 1 and 300 seconds");

    return failures.Count > 0
      ? ValidateOptionsResult.Fail(failures)
      : ValidateOptionsResult.Success;
  }
}
```

When Nuru binds `IOptions<DatabaseOptions>` for a handler, it runs the validator before calling the handler.
A missing connection string or a timeout outside 1–300 seconds causes an `OptionsValidationException`.
Validation happens when the command runs, not during `Build()`.

## Dependency Injection

### Registering services

Register services using `ConfigureServices`:

```csharp
NuruApp app = NuruApp.CreateBuilder()
  .ConfigureServices(services =>
  {
    services.AddSingleton<IMyService, MyService>();
    services.AddScoped<IRepository, Repository>();
  })
  .Build();
```

The `ConfigureServices` callback takes only the service collection. Call `AddConfiguration()`
and inject `IOptions<DatabaseOptions>` or `IConfiguration` into the handler.
With `UseMicrosoftDependencyInjection()`, Nuru does not register `IConfiguration` for services.
Pass the settings a service needs from the [handler](#using-options-in-handlers) to the service method.
For validation, use [`IValidateOptions<T>`](#configuration-validation) as shown above.

### Service Lifetimes

A single CLI invocation runs one command. The REPL runs many commands in one process.
`AddScoped` stays one instance for a single invocation, which is how source-generated DI has always behaved.
In the REPL it follows command scope.

| Registration | Single CLI invocation | REPL |
|---|---|---|
| `AddSingleton` | One instance per app | One instance per app |
| `AddScoped` | One instance per app | Command scope: a new instance per command, disposed after that command |
| `AddTransient` | A new instance per resolution | A new instance per resolution |

The caller owns the `NuruApp`. Dispose it after its last call to release the DI root,
disposable singletons, single-invocation scoped services, behaviors and `AddLogging` factories.
Use `await using` so disposal also runs when a command throws.

```csharp
await using NuruApp app = NuruApp.CreateBuilder()
  .Map("hello").WithHandler(() => "Hello").AsQuery().Done()
  .Build();

return await app.RunAsync(args);
```

When an instance implements both `IDisposable` and `IAsyncDisposable`, Nuru calls `DisposeAsync` only.

```csharp
.ConfigureServices(services =>
{
  services.AddSingleton<IClock, SystemClock>();
  services.AddScoped<IRepository, Repository>();
  services.AddTransient<IIdFactory, IdFactory>();
})
```

Starting the REPL (`--interactive`, `-i`, or `AutoStartWhenEmpty`) does not open a command scope, so each command opens its own.
In the REPL, `UseMicrosoftDependencyInjection()` opens an `IServiceScope` per command and disposes it after the command.
`AddGeneratedMediator()` still resolves for each command.

## User Secrets

For development secrets (not committed to source control):

```bash
# Initialize user secrets for a project
dotnet user-secrets init

# Set a secret
dotnet user-secrets set "Database:ConnectionString" "Server=dev;..."

# List secrets
dotnet user-secrets list
```

User secrets are automatically loaded when running in the Development environment.

## Configuration File Structure

Example `myapp.settings.json`:

```json
{
  "AppName": "My CLI Application",
  "Environment": "Development",
  "Database": {
    "Host": "localhost",
    "Port": 5432,
    "DatabaseName": "myapp_dev",
    "ConnectionString": "Host=localhost;Database=myapp_dev",
    "TimeoutSeconds": 30
  },
  "Api": {
    "BaseUrl": "https://api.example.com",
    "TimeoutSeconds": 30,
    "RetryCount": 3
  }
}
```

## See Also

- [samples/endpoints/07-configuration/](../../../samples/endpoints/07-configuration/) - Complete working examples
- [Builder API](../reference/builder-api.md) - ConfigureServices reference
