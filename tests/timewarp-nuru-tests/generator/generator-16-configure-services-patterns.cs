#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the ConfigureServices argument forms the generator accepts: lambda, qualified method, anonymous method.
#endregion

#region Design
// Service types are declared outside the test class so the generator can discover them.
#endregion

using Microsoft.Extensions.DependencyInjection;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public interface ICsp16Service
{
  string GetMessage();
}

public class Csp16Service : ICsp16Service
{
  public string GetMessage() => "Service working!";
}

public static class Csp16ServiceConfig
{
  public static void ConfigureServices(IServiceCollection services)
  {
    services.AddSingleton<ICsp16Service, Csp16Service>();
  }
}

namespace TimeWarp.Nuru.Tests.Generator.ConfigureServicesPatterns
{
  [TestTag("Generator")]
  [TestTag("ConfigureServices")]
  public class ConfigureServicesPatternsTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ConfigureServicesPatternsTests>();

    public static async Task Should_support_lambda_expression()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(services =>
        {
          services.AddSingleton<ICsp16Service, Csp16Service>();
        })
        .Map("csp16-lambda")
          .WithHandler((ICsp16Service svc) => svc.GetMessage())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["csp16-lambda"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Service working!").ShouldBeTrue();
    }

    public static async Task Should_support_qualified_method_reference()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(Csp16ServiceConfig.ConfigureServices)
        .Map("csp16-qualified")
          .WithHandler((ICsp16Service svc) => svc.GetMessage())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["csp16-qualified"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Service working!").ShouldBeTrue();
    }

    public static async Task Should_support_anonymous_method_expression()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(delegate(IServiceCollection services)
        {
          services.AddSingleton<ICsp16Service, Csp16Service>();
        })
        .Map("csp16-delegate")
          .WithHandler((ICsp16Service svc) => svc.GetMessage())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await app.RunAsync(["csp16-delegate"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Service working!").ShouldBeTrue();
    }
  }
}
