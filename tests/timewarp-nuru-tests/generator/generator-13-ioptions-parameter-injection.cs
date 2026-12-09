#!/usr/bin/env -S dotnet --

#region Purpose
// Pins generator injection of IOptions<T> handler parameters via configuration binding.
#endregion

#region Design
// Options classes are declared at global scope so the generator can discover them.
// With no Database configuration passed, handlers get the default values from DatabaseOptions.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public class DatabaseOptions
{
  public string Host { get; set; } = "localhost";
  public int Port { get; set; } = 5432;
}

[TimeWarp.Nuru.ConfigurationKey("Api")]
public class ApiSettings
{
  public string Endpoint { get; set; } = "https://api.example.com";
  public int TimeoutSeconds { get; set; } = 30;
}

namespace TimeWarp.Nuru.Tests.Generator.IOptionsInjection
{
  [TestTag("Generator")]
  [TestTag("IOptions")]
  [TestTag("Task314")]
  public class IOptionsParameterInjectionTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<IOptionsParameterInjectionTests>();

    public static async Task Should_bind_options_from_convention_section()
    {
      using TestTerminal terminal = new();
      string[] testArgs = ["opts13-show-db", "--Database:Host=myhost", "--Database:Port=3306"];

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddConfiguration()
        .Map("opts13-show-db")
          .WithHandler((IOptions<DatabaseOptions> opts) =>
            $"Host: {opts.Value.Host}, Port: {opts.Value.Port}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Host: myhost").ShouldBeTrue();
      terminal.OutputContains("Port: 3306").ShouldBeTrue();
    }

    public static async Task Should_bind_options_from_attribute_section()
    {
      using TestTerminal terminal = new();
      string[] testArgs = ["opts13-show-api", "--Api:Endpoint=https://test.com", "--Api:TimeoutSeconds=60"];

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddConfiguration()
        .Map("opts13-show-api")
          .WithHandler((IOptions<ApiSettings> opts) =>
            $"Endpoint: {opts.Value.Endpoint}, Timeout: {opts.Value.TimeoutSeconds}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Endpoint: https://test.com").ShouldBeTrue();
      terminal.OutputContains("Timeout: 60").ShouldBeTrue();
    }

    public static async Task Should_inject_iconfiguration()
    {
      using TestTerminal terminal = new();
      string[] testArgs = ["opts13-show-config", "MyKey", "--MyKey=MyValue"];

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddConfiguration()
        .Map("opts13-show-config {key}")
          .WithHandler((string key, IConfiguration config) =>
            $"Value: {config[key] ?? "(not set)"}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Value: MyValue").ShouldBeTrue();
    }

    public static async Task Should_use_default_when_section_missing()
    {
      using TestTerminal terminal = new();
      string[] testArgs = ["opts13-defaults"];

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddConfiguration()
        .Map("opts13-defaults")
          .WithHandler((IOptions<DatabaseOptions> opts) =>
            $"Host: {opts.Value.Host}, Port: {opts.Value.Port}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Host: localhost").ShouldBeTrue();
      terminal.OutputContains("Port: 5432").ShouldBeTrue();
    }

    public static async Task Should_inject_multiple_options_and_configuration()
    {
      using TestTerminal terminal = new();
      string[] testArgs = [
        "opts13-show-all",
        "--Database:Host=dbhost",
        "--Api:Endpoint=https://multi.com",
        "--Environment=Production"
      ];

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .AddConfiguration()
        .Map("opts13-show-all")
          .WithHandler((IOptions<DatabaseOptions> dbOpts, IOptions<ApiSettings> apiOpts, IConfiguration config) =>
            $"DB: {dbOpts.Value.Host}, API: {apiOpts.Value.Endpoint}, Env: {config["Environment"] ?? "unknown"}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      terminal.OutputContains("DB: dbhost").ShouldBeTrue();
      terminal.OutputContains("API: https://multi.com").ShouldBeTrue();
      terminal.OutputContains("Env: Production").ShouldBeTrue();
    }
  }
}
