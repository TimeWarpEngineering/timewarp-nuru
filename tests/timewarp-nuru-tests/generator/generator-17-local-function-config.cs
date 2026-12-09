#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that an unqualified method group naming a local function works as the ConfigureServices argument.
#endregion

#region Design
// Users naturally write ConfigureServices as a local function in top-level statements, so the unqualified method group is the case under test.
// Service definitions sit after the top-level code because type declarations must follow top-level statements.
#endregion

using Microsoft.Extensions.DependencyInjection;

static void ConfigureMyServices(IServiceCollection services)
{
  services.AddSingleton<ILfc17Service, Lfc17Service>();
}

using TestTerminal terminal = new();

NuruApp app = NuruApp.CreateBuilder()
  .UseTerminal(terminal)
  .UseMicrosoftDependencyInjection()
  .ConfigureServices(ConfigureMyServices)
  .Map("lfc17-test")
    .WithHandler((ILfc17Service svc) => svc.GetMessage())
    .AsQuery()
    .Done()
  .Build();

int exitCode = await app.RunAsync(["lfc17-test"]);

if (exitCode != 0)
  throw new InvalidOperationException($"Exit code was {exitCode}");

if (!terminal.OutputContains("Local function service works!"))
  throw new InvalidOperationException($"Output was '{terminal.Output}'");

return 0;

public interface ILfc17Service
{
  string GetMessage();
}

public class Lfc17Service : ILfc17Service
{
  public string GetMessage() => "Local function service works!";
}
