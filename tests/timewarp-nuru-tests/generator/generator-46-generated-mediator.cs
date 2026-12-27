#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that a UseMicrosoftDependencyInjection() app registers the source-generated TimeWarp.Mediator.
#endregion

#region Design
// Mediator messages and handlers are at global scope so the mediator generator links them.
#endregion

using Microsoft.Extensions.DependencyInjection;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public sealed record Gm46GreetQuery(string Name) : global::TimeWarp.Mediator.IQuery<string>;

public sealed class Gm46GreetQueryHandler : global::TimeWarp.Mediator.IRequestHandler<Gm46GreetQuery, string>
{
  public ValueTask<string> Handle(Gm46GreetQuery query, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(query);
    return ValueTask.FromResult($"Mediated hello, {query.Name}!");
  }
}

public sealed record Gm46PingNotification(string Message) : global::TimeWarp.Mediator.INotification;

public sealed class Gm46PingNotificationHandler : global::TimeWarp.Mediator.INotificationHandler<Gm46PingNotification>
{
  public static string? LastMessage { get; set; }

  public ValueTask Handle(Gm46PingNotification notification, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(notification);
    LastMessage = notification.Message;
    return ValueTask.CompletedTask;
  }
}

public sealed class Gm46Marker;

public sealed record Gm46EchoCommand(string Text) : global::TimeWarp.Mediator.ICommand<global::TimeWarp.Mediator.Unit>;

public sealed class Gm46EchoCommandHandler(ITerminal terminal)
  : global::TimeWarp.Mediator.IRequestHandler<Gm46EchoCommand, global::TimeWarp.Mediator.Unit>
{
  public async ValueTask<global::TimeWarp.Mediator.Unit> Handle(Gm46EchoCommand command, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(command);
    await terminal.WriteLineAsync($"echo: {command.Text}");
    return global::TimeWarp.Mediator.Unit.Value;
  }
}

[NuruRoute("gm46-endpoint-greet", Description = "Endpoint handler that sends through ISender")]
public sealed class Gm46SenderEndpoint : global::TimeWarp.Mediator.IQuery<string>
{
  [Parameter(Description = "Name to greet")]
  public string Name { get; set; } = string.Empty;

  public sealed class Handler(global::TimeWarp.Mediator.ISender sender)
    : global::TimeWarp.Mediator.IRequestHandler<Gm46SenderEndpoint, string>
  {
    public ValueTask<string> Handle(Gm46SenderEndpoint query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      return sender.Send(new Gm46GreetQuery(query.Name), cancellationToken);
    }
  }
}

namespace TimeWarp.Nuru.Tests.Generator.GeneratedMediator
{
  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("RuntimeDI")]
  [TestTag("Mediator")]
  public class GeneratedMediatorTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<GeneratedMediatorTests>();

    public static async Task Should_resolve_generated_sender_under_runtime_di()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .Map("gm46-greet {name}")
          .WithHandler(async (string name, global::TimeWarp.Mediator.ISender sender) =>
          {
            string greeting = await sender.Send(new Gm46GreetQuery(name));
            return greeting;
          })
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm46-greet", "Nuru"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Mediated hello, Nuru!").ShouldBeTrue();
    }

    public static async Task Should_resolve_generated_publisher_under_runtime_di()
    {
      Gm46PingNotificationHandler.LastMessage = null;
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .ConfigureServices(serviceCollection => serviceCollection.AddSingleton<Gm46Marker>())
        .Map("gm46-ping {message}")
          .WithHandler(async (string message, global::TimeWarp.Mediator.IPublisher publisher) =>
            await publisher.Publish(new Gm46PingNotification(message)))
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm46-ping", "published"]);

      exitCode.ShouldBe(0);
      Gm46PingNotificationHandler.LastMessage.ShouldBe("published");
    }

    public static async Task Should_resolve_generated_mediator_type()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .Map("gm46-mediator")
          .WithHandler((global::TimeWarp.Mediator.IMediator mediator) => mediator.GetType().FullName ?? string.Empty)
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm46-mediator"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("TimeWarp.Mediator.Generated.Mediator").ShouldBeTrue();
    }
  }

  [TestTag("Generator")]
  [TestTag("DI")]
  [TestTag("Mediator")]
  public class GeneratedMediatorSourceGenDITests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<GeneratedMediatorSourceGenDITests>();

    public static async Task Should_resolve_generated_sender_under_source_gen_di()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm46-static-greet {name}")
          .WithHandler(async (string name, global::TimeWarp.Mediator.ISender sender) =>
          {
            string greeting = await sender.Send(new Gm46GreetQuery(name));
            return greeting;
          })
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm46-static-greet", "Static"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Mediated hello, Static!").ShouldBeTrue();
    }

    public static async Task Should_resolve_generated_publisher_under_source_gen_di()
    {
      Gm46PingNotificationHandler.LastMessage = null;
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm46-static-ping {message}")
          .WithHandler(async (string message, global::TimeWarp.Mediator.IPublisher publisher) =>
            await publisher.Publish(new Gm46PingNotification(message)))
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm46-static-ping", "static-published"]);

      exitCode.ShouldBe(0);
      Gm46PingNotificationHandler.LastMessage.ShouldBe("static-published");
    }

    public static async Task Should_inject_sender_into_endpoint_handler_under_source_gen_di()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<Gm46SenderEndpoint>()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm46-endpoint-greet", "Endpoint"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Mediated hello, Endpoint!").ShouldBeTrue();
    }

    public static async Task Should_supply_nuru_terminal_to_mediator_handlers_under_source_gen_di()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm46-static-echo {text}")
          .WithHandler(async (string text, global::TimeWarp.Mediator.ISender sender) =>
            await sender.Send(new Gm46EchoCommand(text)))
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm46-static-echo", "bridged"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("echo: bridged").ShouldBeTrue();
    }
  }
}
