#!/usr/bin/env -S dotnet --

#region Purpose
// Pins emission of expression-bodied async lambda handlers; the file fails to build if the emitted code is invalid.
#endregion

#region Design
// Mediator messages and handlers are at global scope so the mediator generator links them.
#endregion

#pragma warning disable RCS1174

#if !JARIBU_MULTI
return await RunAllTests();
#endif

public sealed record Gm47GreetQuery(string Name) : global::TimeWarp.Mediator.IQuery<string>;

public sealed class Gm47GreetQueryHandler : global::TimeWarp.Mediator.IRequestHandler<Gm47GreetQuery, string>
{
  public ValueTask<string> Handle(Gm47GreetQuery query, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(query);
    return ValueTask.FromResult($"Gm47 hello, {query.Name}!");
  }
}

public sealed record Gm47PingNotification(string Message) : global::TimeWarp.Mediator.INotification;

public sealed class Gm47PingNotificationHandler : global::TimeWarp.Mediator.INotificationHandler<Gm47PingNotification>
{
  public static string? LastMessage { get; set; }

  public ValueTask Handle(Gm47PingNotification notification, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(notification);
    LastMessage = notification.Message;
    return ValueTask.CompletedTask;
  }
}

namespace TimeWarp.Nuru.Tests.Generator.AsyncExpressionBodyLambdas
{
  [TestTag("Generator")]
  [TestTag("Mediator")]
  public class AsyncExpressionBodyLambdaTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<AsyncExpressionBodyLambdaTests>();

    public static async Task Should_send_through_isender_with_await_expression_body_under_source_gen_di()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm47-send {name}")
          .WithHandler(async (string name, global::TimeWarp.Mediator.ISender s) => await s.Send(new Gm47GreetQuery(name)))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm47-send", "Static"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Gm47 hello, Static!").ShouldBeTrue();
    }

    public static async Task Should_send_through_isender_with_await_expression_body_under_runtime_di()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseMicrosoftDependencyInjection()
        .Map("gm47-runtime-send {name}")
          .WithHandler(async (string name, global::TimeWarp.Mediator.ISender s) => await s.Send(new Gm47GreetQuery(name)))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm47-runtime-send", "Runtime"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Gm47 hello, Runtime!").ShouldBeTrue();
    }

    public static async Task Should_support_configure_await_expression_body()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm47-configure-await {name}")
          .WithHandler(async (string name, global::TimeWarp.Mediator.ISender s) =>
            await s.Send(new Gm47GreetQuery(name)).ConfigureAwait(false))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm47-configure-await", "Configured"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Gm47 hello, Configured!").ShouldBeTrue();
    }

    public static async Task Should_support_parenthesized_await_expression_body()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm47-parenthesized {name}")
          .WithHandler(async (string name, global::TimeWarp.Mediator.ISender s) =>
            (await s.Send(new Gm47GreetQuery(name))).ToUpperInvariant())
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm47-parenthesized", "Paren"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("GM47 HELLO, PAREN!").ShouldBeTrue();
    }

    public static async Task Should_support_nested_await_expression_body()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm47-nested {name}")
          .WithHandler(async (string name, global::TimeWarp.Mediator.ISender s) =>
            await (await Task.FromResult(s)).Send(new Gm47GreetQuery(await Task.FromResult(name))))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm47-nested", "Nested"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Gm47 hello, Nested!").ShouldBeTrue();
    }

    public static async Task Should_support_await_inside_non_await_leading_expression_body()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm47-interpolated {name}")
          .WithHandler(async (string name, global::TimeWarp.Mediator.ISender s) =>
            $"[{await s.Send(new Gm47GreetQuery(name))}]")
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm47-interpolated", "Interp"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("[Gm47 hello, Interp!]").ShouldBeTrue();
    }

    public static async Task Should_support_void_await_expression_body()
    {
      Gm47PingNotificationHandler.LastMessage = null;
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm47-publish {message}")
          .WithHandler(async (string message, global::TimeWarp.Mediator.IPublisher p) =>
            await p.Publish(new Gm47PingNotification(message)))
          .AsCommand()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm47-publish", "voided"]);

      exitCode.ShouldBe(0);
      Gm47PingNotificationHandler.LastMessage.ShouldBe("voided");
    }

    public static async Task Should_still_await_non_async_task_returning_expression_body()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm47-non-async {name}")
          .WithHandler((string name, global::TimeWarp.Mediator.ISender s) => s.Send(new Gm47GreetQuery(name)))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm47-non-async", "Plain"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Gm47 hello, Plain!").ShouldBeTrue();
    }

    public static async Task Should_leave_async_block_body_unchanged()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gm47-block {name}")
          .WithHandler(async (string name, global::TimeWarp.Mediator.ISender s) =>
          {
            return await s.Send(new Gm47GreetQuery(name));
          })
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gm47-block", "Block"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Gm47 hello, Block!").ShouldBeTrue();
    }
  }
}
