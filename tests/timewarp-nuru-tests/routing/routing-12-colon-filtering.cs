#!/usr/bin/env -S dotnet --

#region Purpose
// Pins how colon-containing arguments are treated by route matching.
#endregion

#region Design
// Arguments with colons are not filtered unless they are configuration overrides such as
// --Logging:LogLevel:Default=Debug.
// A colon inside an option value (a connection string, a single-dash option value) is not a config path and is
// not filtered.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class ColonFilteringTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ColonFilteringTests>();

  public static async Task Should_positional_argument_with_colon_connection_string()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("connect {dataSource}").WithHandler((string dataSource) => $"ds:{dataSource}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["connect", "//0.0.0.0:1521/test_db"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("ds://0.0.0.0:1521/test_db").ShouldBeTrue();
  }

  public static async Task Should_option_argument_with_colon_connection_string()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("connect --data-source {dataSource}").WithHandler((string dataSource) => $"ds:{dataSource}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["connect", "--data-source", "//0.0.0.0:1521/test_db"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("ds://0.0.0.0:1521/test_db").ShouldBeTrue();
  }

  public static async Task Should_multiple_parameters_with_colon_in_connection_string()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env} {connectionString}").WithHandler((string env, string connectionString) => $"env:{env}|conn:{connectionString}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "production", "Server=localhost:5432;Database=mydb"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:production|conn:Server=localhost:5432;Database=mydb").ShouldBeTrue();
  }

  public static async Task Should_url_with_port_as_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("fetch {url}").WithHandler((string url) => $"url:{url}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["fetch", "https://api.example.com:8080/data"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("url:https://api.example.com:8080/data").ShouldBeTrue();
  }

  public static async Task Should_filter_configuration_override_with_colon()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .AddConfiguration()
      .UseTerminal(testTerminal)
      .Map("connect {dataSource}").WithHandler((string dataSource) => $"ds:{dataSource}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["connect", "//0.0.0.0:1521/test_db", "--Logging:LogLevel:Default=Debug"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("ds://0.0.0.0:1521/test_db").ShouldBeTrue();
  }

  public static async Task Should_allow_colon_in_catch_all_args()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("docker run {*args}").WithHandler((string[] args) => $"args:{string.Join(",", args)}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["docker", "run", "nginx", "--", "--port", "8080:80"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("args:nginx,--port,8080:80").ShouldBeTrue();
  }

  public static async Task Should_not_filter_single_dash_with_colon()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("test -x {value}").WithHandler((string value) => $"value:{value}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["test", "-x", "value"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("value:value").ShouldBeTrue();
  }

  public static async Task Should_filter_only_double_dash_config_overrides()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .AddConfiguration()
      .UseTerminal(testTerminal)
      .Map("run {param}").WithHandler((string param) => $"param:{param}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync([
      "run",
      "host:port",
      "--Config:Key=value"
    ]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("param:host:port").ShouldBeTrue();
  }

  public static async Task Should_not_filter_option_with_url_containing_port()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("fetch --url {url}").WithHandler((string url) => $"url:{url}")
      .AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["fetch", "--url", "https://api.example.com:8080/data"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("url:https://api.example.com:8080/data").ShouldBeTrue();
  }

  public static async Task Should_not_filter_option_with_connection_string()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("connect --connection {conn}").WithHandler((string conn) => $"conn:{conn}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["connect", "--connection", "Server=localhost:5432;Database=mydb"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("conn:Server=localhost:5432;Database=mydb").ShouldBeTrue();
  }

  public static async Task Should_filter_nested_config_override()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .AddConfiguration()
      .UseTerminal(testTerminal)
      .Map("run {param}").WithHandler((string param) => $"param:{param}")
      .AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync([
      "run",
      "myvalue",
      "--Logging:LogLevel:Default=Debug"
    ]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("param:myvalue").ShouldBeTrue();
  }
}

}
