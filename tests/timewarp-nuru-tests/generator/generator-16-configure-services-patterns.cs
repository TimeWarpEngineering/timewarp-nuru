#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the ConfigureServices argument forms the generator accepts: lambda, qualified method, anonymous method.
#endregion

#region Design
// Service types are declared outside the test class so the generator can discover them.
// The generator copies the delegate body into a method whose parameter is `services`; a lambda whose
// parameter has another name must still compile and register its services.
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
  public static void ConfigureServices(IServiceCollection serviceCollection)
  {
    serviceCollection.AddSingleton<ICsp16Service, Csp16Service>();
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
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(services => services.AddSingleton<ICsp16Service, Csp16Service>())
        .Map("csp16-lambda")
          .WithHandler((ICsp16Service svc) => svc.GetMessage())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["csp16-lambda"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Service working!").ShouldBeTrue();
    }

    public static async Task Should_support_lambda_with_another_parameter_name()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection => serviceCollection.AddSingleton<ICsp16Service, Csp16Service>())
        .Map("csp16-named")
          .WithHandler((ICsp16Service svc) => svc.GetMessage())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["csp16-named"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Service working!").ShouldBeTrue();
    }

    public static async Task Should_support_qualified_method_reference()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(Csp16ServiceConfig.ConfigureServices)
        .Map("csp16-qualified")
          .WithHandler((ICsp16Service svc) => svc.GetMessage())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["csp16-qualified"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Service working!").ShouldBeTrue();
    }

    public static async Task Should_support_anonymous_method_expression()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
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

      int exitCode = await nuruApp.RunAsync(["csp16-delegate"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Service working!").ShouldBeTrue();
    }
  }
}
