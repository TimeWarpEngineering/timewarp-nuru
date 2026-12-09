#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding

#region Purpose
// Tests for table-formatted help output (Task #400).
// Validates that --help uses terminal.WriteTable for commands, options, and per-route help.
// Covers: command tables, option tables, parameter tables, typed parameters, catch-all, optional params.
// Task 435: a blank line separates the Options table from the Commands heading.
// Task 616: in a narrow terminal the first column (Command, Option, Name) keeps its full
// width and the Description column gives way instead.
// Task 605: TimeWarp.Terminal 2.0.0-beta.7 wraps the Description column onto continuation
// lines instead of truncating it with an ellipsis, so the full description stays readable.
#endregion

#region Design
// The options table border is followed by a blank line, then Commands.
// Catch-all parameters show as "*args" and are required: they must be present but accept zero or more values.
// In wrapped tables the first column stays whole and the description wraps onto continuation lines. Name,
// Required, Type and Option stay whole; only Description wraps.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class HelpTableFormattingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<HelpTableFormattingTests>();

  public static async Task Should_format_commands_as_table()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("deploy {env}").WithHandler((string env) => "deployed").WithDescription("Deploy to environment").Done()
      .Map("build {project}").WithHandler((string project) => "built").WithDescription("Build a project").Done()
      .Build();

    int exitCode = await app.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Commands:").ShouldBeTrue();
    terminal.OutputContains("deploy").ShouldBeTrue();
    terminal.OutputContains("build").ShouldBeTrue();
    terminal.OutputContains("Deploy to environment").ShouldBeTrue();
    terminal.OutputContains("Build a project").ShouldBeTrue();
  }

  public static async Task Should_format_global_options_as_table()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("status").WithHandler(() => "ok").Done()
      .Build();

    int exitCode = await app.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Options:").ShouldBeTrue();
    terminal.OutputContains("--help").ShouldBeTrue();
    terminal.OutputContains("-h").ShouldBeTrue();
    terminal.OutputContains("Show this help message").ShouldBeTrue();
    terminal.OutputContains("--version").ShouldBeTrue();
    terminal.OutputContains("--capabilities").ShouldBeTrue();
  }

  public static async Task Should_separate_options_table_from_commands_heading()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("status").WithHandler(() => "ok").WithDescription("Show status").Done()
      .Build();

    int exitCode = await app.RunAsync(["--help"]);
    string output = terminal.Output;

    exitCode.ShouldBe(0);
    int gap = output.IndexOf("┘\n\n", StringComparison.Ordinal);
    int commands = output.IndexOf("Commands:", StringComparison.Ordinal);
    gap.ShouldBeGreaterThanOrEqualTo(0, $"Options table should be followed by a blank line. Output:\n{output}");
    commands.ShouldBeGreaterThan(gap, $"Commands heading should follow the blank line. Output:\n{output}");
  }

  public static async Task Should_format_per_route_parameters_as_table()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("copy {source} {destination}").WithHandler((string source, string destination) => "copied").WithDescription("Copy files").Done()
      .Build();

    int exitCode = await app.RunAsync(["copy", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("source").ShouldBeTrue();
    terminal.OutputContains("destination").ShouldBeTrue();
    terminal.OutputContains("string").ShouldBeTrue();
    terminal.OutputContains("Yes").ShouldBeTrue();
  }

  public static async Task Should_format_per_route_options_as_table()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy {env} --force,-f? --verbose,-v?").WithHandler((string env, bool force, bool verbose) => "deployed").WithDescription("Deploy with options").Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Options:").ShouldBeTrue();
    terminal.OutputContains("--force").ShouldBeTrue();
    terminal.OutputContains("-f").ShouldBeTrue();
    terminal.OutputContains("--verbose").ShouldBeTrue();
    terminal.OutputContains("-v").ShouldBeTrue();
  }

  public static async Task Should_handle_empty_description_in_table()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("deploy").WithHandler(() => "deployed").Done()
      .Build();

    int exitCode = await app.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Commands:").ShouldBeTrue();
    terminal.OutputContains("deploy").ShouldBeTrue();
  }

  public static async Task Should_format_typed_parameters_with_type_column()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("delay {ms:int}").WithHandler((int ms) => "delayed").WithDescription("Add delay").Done()
      .Build();

    int exitCode = await app.RunAsync(["delay", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("ms").ShouldBeTrue();
    terminal.OutputContains("int").ShouldBeTrue();
  }

  public static async Task Should_format_catch_all_parameter()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("exec {*args}").WithHandler((string[] args) => "executed").WithDescription("Execute command with args").Done()
      .Build();

    int exitCode = await app.RunAsync(["exec", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("*args").ShouldBeTrue();
    terminal.OutputContains("Yes").ShouldBeTrue();
  }

  public static async Task Should_format_optional_parameters()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name?}").WithHandler((string name) => "greeted").WithDescription("Greet someone").Done()
      .Build();

    int exitCode = await app.RunAsync(["greet", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("name").ShouldBeTrue();
    terminal.OutputContains("No").ShouldBeTrue();
  }

  public static async Task Should_format_group_commands_as_table()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("config")
        .Map("set {key} {value}").WithHandler((string key, string value) => "set").WithDescription("Set config").Done()
        .Map("get {key}").WithHandler((string key) => "got").WithDescription("Get config").Done()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["config", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("config commands:").ShouldBeTrue();
    terminal.OutputContains("set").ShouldBeTrue();
    terminal.OutputContains("get").ShouldBeTrue();
    terminal.OutputContains("Set config").ShouldBeTrue();
    terminal.OutputContains("Get config").ShouldBeTrue();
  }

  public static async Task Should_keep_command_and_option_names_whole_in_narrow_terminal()
  {
    using TestTerminal terminal = new() { WindowWidth = 60 };
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("synchronize-repositories {target}").WithHandler((string target) => "synced").WithDescription("This description is deliberately much longer than a narrow terminal so the table must truncate it somewhere near the end").Done()
      .Map("archive-completed-tasks").WithHandler(() => "archived").WithDescription("This description is deliberately much longer than a narrow terminal so the table must truncate it somewhere near the end").Done()
      .Build();

    int exitCode = await app.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("synchronize-repositories").ShouldBeTrue();
    terminal.OutputContains("archive-completed-tasks").ShouldBeTrue();
    terminal.OutputContains("--capabilities --group-filter <group>").ShouldBeTrue();
    AssertWrappedCell(terminal, "synchronize-repositories", LongDescription);
    AssertWrappedCell(terminal, "archive-completed-tasks", LongDescription);
    terminal.OutputContains("…").ShouldBeFalse();
    AssertNoLineWiderThan(terminal, 60);
  }

  public static async Task Should_keep_parameter_and_option_names_whole_in_narrow_route_help()
  {
    using TestTerminal terminal = new() { WindowWidth = 60 };
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("deploy {environment|The target environment this deployment is pushed to, described at length so it cannot fit} --configuration-profile|The configuration profile, described at length so that it cannot fit either {profile}")
        .WithHandler((string environment, string profile) => "deployed")
        .WithDescription("Deploy")
        .Done()
      .Build();

    int exitCode = await app.RunAsync(["deploy", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("environment").ShouldBeTrue();
    terminal.OutputContains("Required").ShouldBeTrue();
    terminal.OutputContains("string").ShouldBeTrue();
    terminal.OutputContains("--configuration-profile <profile>").ShouldBeTrue();
    string parameterDescription = WrappedCellText(terminal, "environment", out int parameterLines);
    (parameterLines > 1).ShouldBeTrue("the environment description should wrap");
    parameterDescription.ShouldStartWith("The target environment this deployment is pushed to");
    parameterDescription.ShouldEndWith("described at length so it cannot fit");
    string optionDescription = WrappedCellText(terminal, "--configuration-profile <profile>", out int optionLines);
    (optionLines > 1).ShouldBeTrue("the option description should wrap");
    optionDescription.ShouldStartWith("The configuration profile");
    optionDescription.ShouldEndWith("described at length so that it cannot fit either");
    terminal.OutputContains("…").ShouldBeFalse();
    AssertNoLineWiderThan(terminal, 60);
  }

  public static async Task Should_keep_group_command_names_whole_in_narrow_terminal()
  {
    using TestTerminal terminal = new() { WindowWidth = 60 };
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("config")
        .Map("synchronize-settings {key}").WithHandler((string key) => "synced").WithDescription("This description is deliberately much longer than a narrow terminal so the table must truncate it somewhere near the end").Done()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["config", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("synchronize-settings").ShouldBeTrue();
    AssertWrappedCell(terminal, "synchronize-settings {key}", LongDescription);
    terminal.OutputContains("…").ShouldBeFalse();
    AssertNoLineWiderThan(terminal, 60);
  }

  private const string LongDescription = "This description is deliberately much longer than a narrow terminal so the table must truncate it somewhere near the end";

  private static void AssertWrappedCell(TestTerminal terminal, string firstCell, string expected)
  {
    string text = WrappedCellText(terminal, firstCell, out int lineCount);
    (lineCount > 1).ShouldBeTrue($"the '{firstCell}' description should wrap onto continuation lines");
    text.ShouldBe(expected);
  }

  private static string WrappedCellText(TestTerminal terminal, string firstCell, out int lineCount)
  {
    List<string> parts = [];
    bool inRow = false;
    foreach (string line in terminal.Output.Split('\n'))
    {
      string visible = System.Text.RegularExpressions.Regex.Replace(line.TrimEnd('\r'), "\u001b\\[[0-9;]*m", "").Trim();
      string[] cells = visible.StartsWith('│')
        ? [.. visible.Split('│')[1..^1].Select(cell => cell.Trim())]
        : [];
      if (cells.Length < 2)
      {
        if (inRow) break;
        continue;
      }

      if (!inRow && cells[0] == firstCell)
      {
        inRow = true;
      }
      else if (!inRow || cells[0].Length != 0)
      {
        if (inRow) break;
        continue;
      }

      parts.Add(cells[^1]);
    }

    parts.ShouldNotBeEmpty($"no table row starts with '{firstCell}'");
    lineCount = parts.Count;
    return string.Join(' ', parts.Where(part => part.Length != 0));
  }

  private static void AssertNoLineWiderThan(TestTerminal terminal, int width)
  {
    foreach (string line in terminal.Output.Split('\n'))
    {
      string visible = System.Text.RegularExpressions.Regex.Replace(line.TrimEnd('\r'), "\u001b\\[[0-9;]*m", "");
      (visible.Length <= width).ShouldBeTrue($"Line wider than {width}: '{visible}'");
    }
  }
}

}
