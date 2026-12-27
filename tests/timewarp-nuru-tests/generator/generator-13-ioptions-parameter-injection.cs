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
      using TestTerminal testTerminal = new();
      string[] testArgs = ["opts13-show-db", "--Database:Host=myhost", "--Database:Port=3306"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("opts13-show-db")
          .WithHandler((IOptions<DatabaseOptions> databaseOptions) =>
            $"Host: {databaseOptions.Value.Host}, Port: {databaseOptions.Value.Port}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Host: myhost").ShouldBeTrue();
      testTerminal.OutputContains("Port: 3306").ShouldBeTrue();
    }

    public static async Task Should_bind_options_from_attribute_section()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["opts13-show-api", "--Api:Endpoint=https://test.com", "--Api:TimeoutSeconds=60"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("opts13-show-api")
          .WithHandler((IOptions<ApiSettings> apiSettings) =>
            $"Endpoint: {apiSettings.Value.Endpoint}, Timeout: {apiSettings.Value.TimeoutSeconds}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Endpoint: https://test.com").ShouldBeTrue();
      testTerminal.OutputContains("Timeout: 60").ShouldBeTrue();
    }

    public static async Task Should_inject_iconfiguration()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["opts13-show-config", "Test:MyKey", "--Test:MyKey=MyValue"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("opts13-show-config {key}")
          .WithHandler((string key, IConfiguration configuration) =>
            $"Value: {configuration[key] ?? "(not set)"}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Value: MyValue").ShouldBeTrue();
    }

    public static async Task Should_use_default_when_section_missing()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["opts13-defaults"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("opts13-defaults")
          .WithHandler((IOptions<DatabaseOptions> databaseOptions) =>
            $"Host: {databaseOptions.Value.Host}, Port: {databaseOptions.Value.Port}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Host: localhost").ShouldBeTrue();
      testTerminal.OutputContains("Port: 5432").ShouldBeTrue();
    }

    public static async Task Should_inject_multiple_options_and_configuration()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = [
        "opts13-show-all",
        "--Database:Host=dbhost",
        "--Api:Endpoint=https://multi.com",
        "--Test:Environment=Production"
      ];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddConfiguration()
        .Map("opts13-show-all")
          .WithHandler((IOptions<DatabaseOptions> databaseOptions, IOptions<ApiSettings> apiSettings, IConfiguration configuration) =>
            $"DB: {databaseOptions.Value.Host}, API: {apiSettings.Value.Endpoint}, Env: {configuration["Test:Environment"] ?? "unknown"}")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("DB: dbhost").ShouldBeTrue();
      testTerminal.OutputContains("API: https://multi.com").ShouldBeTrue();
      testTerminal.OutputContains("Env: Production").ShouldBeTrue();
    }
  }
}
