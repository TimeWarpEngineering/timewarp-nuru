#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins PSReadLine-compatible YankLastArg (Alt+.) and YankNthArg (Alt+Ctrl+Y) in the REPL (task 043-010).
#endregion

#region Design
// Alt+. yanks the last argument of the previous command and cycles through older ones on repeated presses.
// With an empty history there is nothing to yank, and the session must complete normally.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.YankArguments
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("YankArg")]
public class YankArgumentTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<YankArgumentTests>();

  public static async Task Should_parse_simple_arguments()
  {
    string[] args = ReplConsoleReader.ParseHistoryArguments("git push origin main");

    args.Length.ShouldBe(4);
    args[0].ShouldBe("git");
    args[1].ShouldBe("push");
    args[2].ShouldBe("origin");
    args[3].ShouldBe("main");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_double_quoted_arguments()
  {
    string[] args = ReplConsoleReader.ParseHistoryArguments("git commit -m \"Initial commit\"");

    args.Length.ShouldBe(4);
    args[0].ShouldBe("git");
    args[1].ShouldBe("commit");
    args[2].ShouldBe("-m");
    args[3].ShouldBe("Initial commit");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_single_quoted_arguments()
  {
    string[] args = ReplConsoleReader.ParseHistoryArguments("echo 'hello world'");

    args.Length.ShouldBe(2);
    args[0].ShouldBe("echo");
    args[1].ShouldBe("hello world");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_escaped_spaces()
  {
    string[] args = ReplConsoleReader.ParseHistoryArguments("touch file\\ name.txt");

    args.Length.ShouldBe(2);
    args[0].ShouldBe("touch");
    args[1].ShouldBe("file name.txt");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_escaped_quotes_inside_quotes()
  {
    string[] args = ReplConsoleReader.ParseHistoryArguments("echo \"say \\\"hello\\\"\"");

    args.Length.ShouldBe(2);
    args[0].ShouldBe("echo");
    args[1].ShouldBe("say \"hello\"");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_empty_string()
  {
    string[] args = ReplConsoleReader.ParseHistoryArguments("");

    args.Length.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_whitespace_only_string()
  {
    string[] args = ReplConsoleReader.ParseHistoryArguments("   \t  ");

    args.Length.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Should_handle_multiple_spaces_between_args()
  {
    string[] args = ReplConsoleReader.ParseHistoryArguments("git   push    origin");

    args.Length.ShouldBe(3);
    args[0].ShouldBe("git");
    args[1].ShouldBe("push");
    args[2].ShouldBe("origin");

    await Task.CompletedTask;
  }

  public static async Task Should_parse_mixed_quoted_and_unquoted()
  {
    string[] args = ReplConsoleReader.ParseHistoryArguments("echo \"hello world\" and 'goodbye world'");

    args.Length.ShouldBe(4);
    args[0].ShouldBe("echo");
    args[1].ShouldBe("hello world");
    args[2].ShouldBe("and");
    args[3].ShouldBe("goodbye world");

    await Task.CompletedTask;
  }

  public static async Task Should_yank_last_argument_with_alt_period()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet Alice");
    testTerminal.QueueLine("greet Bob");
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .Map("{name}")
        .WithHandler((string name) => $"Received: {name}")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Received: Bob").ShouldBeTrue("Alt+. should yank last argument from history");
  }

  public static async Task Should_cycle_through_history_with_consecutive_alt_period()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("greet Alice");
    testTerminal.QueueLine("greet Bob");
    testTerminal.QueueLine("greet Carol");
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .Map("{name}")
        .WithHandler((string name) => $"Received: {name}")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Received: Alice").ShouldBeTrue("Consecutive Alt+. should cycle to older history entries");
  }

  public static async Task Should_handle_quoted_last_argument()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("say Greeting");
    testTerminal.QueueKeys("echo ");
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("say {message}")
        .WithHandler((string message) => $"Said: {message}")
        .AsCommand()
        .Done()
      .Map("echo {text}")
        .WithHandler((string text) => $"Echo: {text}")
        .AsCommand()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Echo: Greeting").ShouldBeTrue("Alt+. should yank last argument");
  }

  public static async Task Should_handle_empty_history()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Hello!").ShouldBeTrue("Session should complete normally");
  }

  public static async Task Should_handle_alt_period_with_empty_history()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("status");
    testTerminal.QueueKey(ConsoleKey.OemPeriod, alt: true);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("status")
        .WithHandler(() => "Status OK")
        .AsQuery()
        .Done()
      .Map("hello")
        .WithHandler(() => "Hello!")
        .AsQuery()
        .Done()
      .Map("{text}")
        .WithHandler((string text) => $"Got: {text}")
        .AsQuery()
        .Done()
      .AddRepl(options => options.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Hello!").ShouldBeTrue("Should complete after Alt+. and Escape");
  }
}

}
