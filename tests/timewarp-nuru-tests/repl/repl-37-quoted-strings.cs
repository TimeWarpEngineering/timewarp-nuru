#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Tests quoted string handling in the REPL, mirroring PSReadLine capabilities.
// Validates that quotes properly preserve spaces and special characters within arguments.
#endregion

#region Design
// Quotes are stripped and spaces preserved inside quoted strings. Escaped quotes become literal quotes, and
// two backslashes become one. A Tab triggers completion rather than inserting a literal tab.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.QuotedStrings
{

[TestTag("REPL")]
[TestTag("PSReadLine")]
[TestTag("QuotedStrings")]
public class QuotedStringTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<QuotedStringTests>();

  public static async Task Should_parse_double_quoted_string_with_spaces()
  {
    #region Purpose
    // Double-quoted strings preserve spaces within the argument.
    // This mirrors PSReadLine behavior where "a message" becomes a single argument.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo \"a message with spaces\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:'{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:'a message with spaces'").ShouldBeTrue(
      "Double-quoted string should be single argument with spaces preserved");
  }

  public static async Task Should_handle_multiple_double_quoted_args()
  {
    #region Purpose
    // Multiple quoted strings on the command line should each be parsed correctly.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("send \"first message\" \"second message\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("send {first} {second}")
        .WithHandler((string first, string second) => $"SEND:first='{first}' second='{second}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("first='first message'").ShouldBeTrue("First quoted arg preserved");
    testTerminal.OutputContains("second='second message'").ShouldBeTrue("Second quoted arg preserved");
  }

  public static async Task Should_parse_single_quoted_string_with_spaces()
  {
    #region Purpose
    // Single-quoted strings also preserve spaces (alternative to double quotes).
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo 'hello world'");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:'{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:'hello world'").ShouldBeTrue(
      "Single-quoted string should be single argument with spaces preserved");
  }

  public static async Task Should_handle_mixed_quoted_and_unquoted()
  {
    #region Purpose
    // Mix of quoted and unquoted arguments should parse correctly.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("send user \"a message here\" urgent");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("send {recipient} {message} {priority}")
        .WithHandler((string recipient, string message, string priority) =>
          $"SEND:to='{recipient}' msg='{message}' pri='{priority}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("to='user'").ShouldBeTrue("Unquoted arg preserved");
    testTerminal.OutputContains("msg='a message here'").ShouldBeTrue("Quoted arg preserved");
    testTerminal.OutputContains("pri='urgent'").ShouldBeTrue("Unquoted arg preserved");
  }

  public static async Task Should_handle_quoted_last_argument()
  {
    #region Purpose
    // Quoted string as the last argument.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("send message \"final argument\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("send {action} {arg}")
        .WithHandler((string action, string arg) => $"SEND:action='{action}' arg='{arg}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("action='message'").ShouldBeTrue("First arg preserved");
    testTerminal.OutputContains("arg='final argument'").ShouldBeTrue("Quoted last arg preserved");
  }

  public static async Task Should_handle_single_quote_inside_double_quotes()
  {
    #region Purpose
    // Single quotes inside double-quoted strings should be preserved.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo \"it's working\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:'{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:'it's working'").ShouldBeTrue(
      "Single quote inside double quotes should be preserved");
  }

  public static async Task Should_handle_double_quote_inside_single_quotes()
  {
    #region Purpose
    // Double quotes inside single-quoted strings should be preserved.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo 'say \"hello\"'");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:'{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:'say \"hello\"'").ShouldBeTrue(
      "Double quote inside single quotes should be preserved");
  }

  public static async Task Should_handle_escaped_double_quote_inside_double_quotes()
  {
    #region Purpose
    // Escaped quotes (\") inside double-quoted strings should result in a literal quote.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo \"Hello \\\"World\\\"\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:'{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:'Hello \"World\"'").ShouldBeTrue(
      "Escaped quotes should become literal quotes");
  }

  public static async Task Should_handle_escaped_single_quote_inside_single_quotes()
  {
    #region Purpose
    // Escaped single quotes (\') inside single-quoted strings should result in a literal quote.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo 'It\\'s working'");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:'{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:'It's working'").ShouldBeTrue(
      "Escaped single quote should become literal single quote");
  }

  public static async Task Should_handle_empty_double_quoted_string()
  {
    #region Purpose
    // Empty double-quoted strings should result in empty string argument.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("send \"\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("send {message}")
        .WithHandler((string message) => $"SEND:empty={message.Length == 0}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("SEND:empty=True").ShouldBeTrue(
      "Empty quoted string should result in empty string argument");
  }

  public static async Task Should_handle_empty_single_quoted_string()
  {
    #region Purpose
    // Empty single-quoted strings should result in empty string argument.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("send ''");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("send {message}")
        .WithHandler((string message) => $"SEND:empty={message.Length == 0}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("SEND:empty=True").ShouldBeTrue(
      "Empty single-quoted string should result in empty string argument");
  }

  public static async Task Should_preserve_newline_inside_double_quoted_string()
  {
    #region Purpose
    // Newlines inside double-quoted strings should be preserved as part of the argument.
    // This is PSReadLine behavior - quotes protect content from line-based splitting.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("\"hello");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("world\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:msg='{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:msg='hello").ShouldBeTrue("First part preserved");
    testTerminal.OutputContains("world'").ShouldBeTrue("Second part preserved (newline between)");
  }

  public static async Task Should_preserve_newline_inside_single_quoted_string()
  {
    #region Purpose
    // Newlines inside single-quoted strings should also be preserved.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("'line1");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("line2'");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:msg='{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:msg='line1").ShouldBeTrue("First part preserved");
    testTerminal.OutputContains("line2'").ShouldBeTrue("Second part preserved");
  }

  public static async Task Should_handle_escaped_backslash_in_quoted_string()
  {
    #region Purpose
    // Escaped backslashes (\\) inside quoted strings should result in a single backslash.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo \"path\\\\to\\\\file\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {path}")
        .WithHandler((string path) => $"ECHO:'{path}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:'path\\to\\file'").ShouldBeTrue(
      "Escaped backslashes should become single backslashes");
  }

  [Skip("PSReadLine does not support literal tab insertion - Tab always triggers completion")]
  public static async Task Should_preserve_tabs_inside_quoted_string()
  {
    #region Purpose
    // PSReadLine behavior: Tab key ALWAYS triggers completion, even inside quotes.
    // Literal tab insertion requires Ctrl+V followed by Tab (verbatim mode).
    // This test is skipped as literal tab via Tab key is not supported.
    #endregion
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("echo \"hello");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKeys("world\"");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message}")
        .WithHandler((string message) => $"ECHO:'{message}'")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:'hello\tworld'").ShouldBeTrue(
      "Tab character inside quotes should be preserved");
  }
}
}

