#!/usr/bin/env -S dotnet --

#region Purpose
// Pins lazy IOptions binding on handler access, convention-based section keys, and defaults for missing
// sections; ValidateOnStart is unsupported without a DI container.
#endregion

#region Design
// Options classes live at global scope so the generator discovers them.
// Options bind lazily when the handler accesses IOptions<T>, not at startup. ValidateOnStart() is not
// supported because there is no DI container.
// Section keys follow the convention of stripping the "Options" suffix from the class name.
#endregion

using Microsoft.Extensions.DependencyInjection;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public class Cfg01DatabaseOptions
{
  public string ConnectionString { get; set; } = "";
  public int MaxConnections { get; set; }
}

public class Cfg01ServerOptions
{
  public string Host { get; set; } = "";
  public int Port { get; set; }
}

[ConfigurationKey("Cfg01Api")]
public sealed class Cfg01Settings
{
  public int Port { get; set; } = 443;
}

public sealed class Cfg01Validator : IValidateOptions<Cfg01Settings>
{
  public ValidateOptionsResult Validate(string? name, Cfg01Settings options)
  {
    ArgumentNullException.ThrowIfNull(options);
    return options.Port > 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail("Invalid API port");
  }
}

public interface ICfg01Client
{
  int Port { get; }
}

public sealed class Cfg01Client(IOptions<Cfg01Settings> options) : ICfg01Client
{
  public int Port => options.Value.Port;
}

namespace TimeWarp.Nuru.Tests.Configuration
{

[TestTag("Configuration")]
public class LazyOptionsEvaluationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LazyOptionsEvaluationTests>();

  public static async Task Should_validate_service_options_only_when_the_service_is_used()
  {
    using TestTerminal testTerminal = new();
    await using NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .ConfigureServices(serviceCollection => serviceCollection.AddSingleton<ICfg01Client, Cfg01Client>())
      .Map("health").WithHandler(() => "healthy").AsQuery().Done()
      .Map("port").WithHandler((ICfg01Client cfg01Client) => cfg01Client.Port).AsQuery().Done()
      .Build();

    const string InvalidPort = "--Cfg01Api:Port=0";
    (await nuruApp.RunAsync(["health", InvalidPort])).ShouldBe(0);
    testTerminal.Output.ShouldContain("healthy");
    (await nuruApp.RunAsync(["--version", InvalidPort])).ShouldBe(0);
    try
    {
      await nuruApp.RunAsync(["port", InvalidPort]);
      throw new ShouldAssertException("Expected service options validation to fail");
    }
    catch (OptionsValidationException optionsValidationException)
    {
      optionsValidationException.Message.ShouldContain("Invalid API port");
    }
  }

  public static async Task Should_bind_options_lazily_when_handler_accesses_them()
  {
    using TestTerminal testTerminal = new();
    string[] testArgs = ["db", "info", "--Cfg01Database:ConnectionString=Server=localhost;Database=test", "--Cfg01Database:MaxConnections=10"];

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("db info").WithHandler((IOptions<Cfg01DatabaseOptions> options) =>
        $"conn:{options.Value.ConnectionString},max:{options.Value.MaxConnections}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(testArgs);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("conn:Server=localhost;Database=test").ShouldBeTrue();
    testTerminal.OutputContains("max:10").ShouldBeTrue();
  }

  public static async Task Should_use_convention_based_section_key()
  {
    using TestTerminal testTerminal = new();
    string[] testArgs = ["server", "info", "--Cfg01Server:Host=api.example.com", "--Cfg01Server:Port=443"];

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("server info").WithHandler((IOptions<Cfg01ServerOptions> options) =>
        $"host:{options.Value.Host},port:{options.Value.Port}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(testArgs);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("host:api.example.com").ShouldBeTrue();
    testTerminal.OutputContains("port:443").ShouldBeTrue();
  }

  public static async Task Should_use_default_values_when_section_missing()
  {
    using TestTerminal testTerminal = new();
    string[] testArgs = ["db", "info"];

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("db info").WithHandler((IOptions<Cfg01DatabaseOptions> options) =>
        $"conn:{options.Value.ConnectionString},max:{options.Value.MaxConnections}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(testArgs);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("conn:,max:0").ShouldBeTrue();
  }

  public static async Task Should_work_without_options_injection()
  {
    using TestTerminal testTerminal = new();
    string[] testArgs = ["ping"];

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ping").WithHandler(() => "pong")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(testArgs);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("pong").ShouldBeTrue();
  }

  public static async Task Should_support_multiple_options_parameters()
  {
    using TestTerminal testTerminal = new();
    string[] testArgs = ["config", "show", "--Cfg01Database:ConnectionString=db-conn", "--Cfg01Server:Host=server-host"];

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("config show").WithHandler((IOptions<Cfg01DatabaseOptions> databaseOptions, IOptions<Cfg01ServerOptions> serverOptions) =>
        $"db:{databaseOptions.Value.ConnectionString},server:{serverOptions.Value.Host}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(testArgs);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("db:db-conn").ShouldBeTrue();
    testTerminal.OutputContains("server:server-host").ShouldBeTrue();
  }
}

}
