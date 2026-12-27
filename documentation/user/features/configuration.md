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
  .Map("db connect")
    .WithHandler(ConnectToDatabaseAsync)
    .AsCommand()
    .Done()
  .Build();

async Task ConnectToDatabaseAsync(IOptions<DatabaseOptions> dbOptions)
{
  DatabaseOptions db = dbOptions.Value;
  Console.WriteLine($"Server: {db.Host}:{db.Port}");
  Console.WriteLine($"Database: {db.DatabaseName}");
}
```

An endpoint `Handler` constructor takes `IOptions<T>` the same way. The section is `[ConfigurationKey]`,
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

The generator automatically detects validators and runs them at startup. Invalid configuration throws `OptionsValidationException` during `Build()` (fail-fast behavior).

### Using DataAnnotations

For simpler validation, use DataAnnotations with `ConfigureServices`:

```csharp
public class DatabaseOptions
{
  [Required]
  public string ConnectionString { get; set; } = string.Empty;

  [Range(1, 300)]
  public int TimeoutSeconds { get; set; } = 30;
}

NuruApp app = NuruApp.CreateBuilder()
  .ConfigureServices((services, config) =>
  {
    services.AddOptions<DatabaseOptions>()
      .Bind(config.GetSection("Database"))
      .ValidateDataAnnotations()
      .ValidateOnStart();
  })
  .Build();
```

## Dependency Injection

### ConfigureServices Overloads

Register services using `ConfigureServices`:

```csharp
// When you don't need configuration access
NuruApp app = NuruApp.CreateBuilder()
  .ConfigureServices(services =>
  {
    services.AddSingleton<IMyService, MyService>();
    services.AddScoped<IRepository, Repository>();
  })
  .Build();

// When you need access to configuration
NuruApp app = NuruApp.CreateBuilder()
  .ConfigureServices((services, config) =>
  {
    // Configure<T> needs .UseMicrosoftDependencyInjection(). Source-generated DI reports NURU052 and does not run it.
    services.Configure<DatabaseOptions>(config.GetSection("Database"));

    string? environment = config["Environment"];
    if (environment == "Development")
      services.AddSingleton<INotificationService, ConsoleNotificationService>();
    else
      services.AddSingleton<INotificationService, EmailNotificationService>();
  })
  .Build();
```

### Service Lifetimes

A single CLI invocation runs one command. The REPL runs many commands in one process.
`AddScoped` stays one instance for a single invocation, which is how source-generated DI has always behaved.
In the REPL it follows command scope.

| Registration | Single CLI invocation | REPL |
|---|---|---|
| `AddSingleton` | One instance | One instance for the process |
| `AddSessionScoped` | One instance, disposed when the invocation ends | One instance for the REPL session, disposed when the REPL exits |
| `AddCommandScoped` | One instance, disposed when the invocation ends | A new instance per command, disposed after that command |
| `AddScoped` | One instance (same as a single run has always done) | Command scope: a new instance per command, disposed after that command |
| `AddTransient` | A new instance per resolution | A new instance per resolution |

`IDisposable` and `IAsyncDisposable` instances are disposed at the end of that lifetime. When a type implements both, Nuru calls `DisposeAsync` only.

```csharp
.ConfigureServices(services =>
{
  services.AddSingleton<IClock, SystemClock>();
  services.AddSessionScoped<IDbConnection, DbConnection>();
  services.AddCommandScoped<IUnitOfWork, UnitOfWork>();
  services.AddScoped<IRepository, Repository>();
  services.AddTransient<IIdFactory, IdFactory>();
})
```

`AddSessionScoped` and `AddCommandScoped` take the same factory overloads as `AddSingleton`.
Starting the REPL (`--interactive`, `-i`, or `AutoStartWhenEmpty`) does not open a command scope, so each command opens its own.
In the REPL, `UseMicrosoftDependencyInjection()` opens an `IServiceScope` per command and disposes it after the command.
Session-scoped services stay on the root provider, including when a scoped service injects them, and are disposed when the REPL exits.
With source-generated DI, an `AddScoped` service that injects a session- or command-scoped service is built once per command and disposed with it.
A singleton that injects a session- or command-scoped service, or a Scoped service that injects one, gets NURU056: the singleton outlives that instance.
Source-generated DI gives such a singleton its own copy, so it never holds an instance a command disposed.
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

- [samples/09-configuration/](../../../samples/09-configuration/) - Complete working examples
- [Builder API](../reference/builder-api.md) - ConfigureServices reference
