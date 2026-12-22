#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that an unqualified method group naming a local function works as the ConfigureServices argument.
#endregion

#region Design
// Users naturally write ConfigureServices as a local function in top-level statements, so the unqualified method group is the case under test.
// Service definitions sit after the top-level code because type declarations must follow top-level statements.
#endregion

using Microsoft.Extensions.DependencyInjection;

static void ConfigureMyServices(IServiceCollection serviceCollection)
{
  serviceCollection.AddSingleton<ILfc17Service, Lfc17Service>();
}

using TestTerminal testTerminal = new();

NuruApp nuruApp = NuruApp.CreateBuilder()
  .UseTerminal(testTerminal)
  .UseMicrosoftDependencyInjection()
  .ConfigureServices(ConfigureMyServices)
  .Map("lfc17-test")
    .WithHandler((ILfc17Service lfc17Service) => lfc17Service.GetMessage())
    .AsQuery()
    .Done()
  .Build();

int exitCode = await nuruApp.RunAsync(["lfc17-test"]);

if (exitCode != 0)
  throw new InvalidOperationException($"Exit code was {exitCode}");

if (!testTerminal.OutputContains("Local function service works!"))
  throw new InvalidOperationException($"Output was '{testTerminal.Output}'");

return 0;

public interface ILfc17Service
{
  string GetMessage();
}

public class Lfc17Service : ILfc17Service
{
  public string GetMessage() => "Local function service works!";
}
