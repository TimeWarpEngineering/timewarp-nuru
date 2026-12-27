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

namespace TimeWarp.Nuru.Tests.Configuration
{

[TestTag("Configuration")]
public class LazyOptionsEvaluationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LazyOptionsEvaluationTests>();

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
