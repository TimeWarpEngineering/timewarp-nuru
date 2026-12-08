#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding

#region Purpose
// Tests for table-formatted help output (Task #400).
// Validates that --help uses terminal.WriteTable for commands, options, and per-route help.
// Covers: command tables, option tables, parameter tables, typed parameters, catch-all, optional params.
// Task 435: a blank line separates the Options table from the Commands heading.
// Task 616: in a narrow terminal the first column (Command, Option, Name) keeps its full
// width and the Description column truncates instead.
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
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("deploy {env}").WithHandler((string env) => "deployed").WithDescription("Deploy to environment").Done()
      .Map("build {project}").WithHandler((string project) => "built").WithDescription("Build a project").Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["--help"]);

    // Assert - Table headers should be present
    exitCode.ShouldBe(0);
    terminal.OutputContains("Commands:").ShouldBeTrue();
    // Verify commands are shown (table will render these as rows)
    terminal.OutputContains("deploy").ShouldBeTrue();
    terminal.OutputContains("build").ShouldBeTrue();
    // Verify descriptions are in table
    terminal.OutputContains("Deploy to environment").ShouldBeTrue();
    terminal.OutputContains("Build a project").ShouldBeTrue();
  }

  public static async Task Should_format_global_options_as_table()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("status").WithHandler(() => "ok").Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["--help"]);

    // Assert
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
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("status").WithHandler(() => "ok").WithDescription("Show status").Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["--help"]);
    string output = terminal.Output;

    // Assert — the options table border is followed by a blank line, then Commands.
    exitCode.ShouldBe(0);
    int gap = output.IndexOf("┘\n\n", StringComparison.Ordinal);
    int commands = output.IndexOf("Commands:", StringComparison.Ordinal);
    gap.ShouldBeGreaterThanOrEqualTo(0, $"Options table should be followed by a blank line. Output:\n{output}");
    commands.ShouldBeGreaterThan(gap, $"Commands heading should follow the blank line. Output:\n{output}");
  }

  public static async Task Should_format_per_route_parameters_as_table()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("copy {source} {destination}").WithHandler((string source, string destination) => "copied").WithDescription("Copy files").Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["copy", "--help"]);

    // Assert - Parameters table should have columns: Name, Required, Type
    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    // Both parameters should be in the table
    terminal.OutputContains("source").ShouldBeTrue();
    terminal.OutputContains("destination").ShouldBeTrue();
    // Type column should show string as default
    terminal.OutputContains("string").ShouldBeTrue();
    // Required column should show Yes for required params
    terminal.OutputContains("Yes").ShouldBeTrue();
  }

  public static async Task Should_format_per_route_options_as_table()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("deploy {env} --force,-f? --verbose,-v?").WithHandler((string env, bool force, bool verbose) => "deployed").WithDescription("Deploy with options").Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["deploy", "--help"]);

    // Assert - Options table should have columns: Option, Description
    exitCode.ShouldBe(0);
    terminal.OutputContains("Options:").ShouldBeTrue();
    terminal.OutputContains("--force").ShouldBeTrue();
    terminal.OutputContains("-f").ShouldBeTrue();
    terminal.OutputContains("--verbose").ShouldBeTrue();
    terminal.OutputContains("-v").ShouldBeTrue();
  }

  public static async Task Should_handle_empty_description_in_table()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("deploy").WithHandler(() => "deployed").Done() // No description
      .Build();

    // Act
    int exitCode = await app.RunAsync(["--help"]);

    // Assert
    exitCode.ShouldBe(0);
    terminal.OutputContains("Commands:").ShouldBeTrue();
    terminal.OutputContains("deploy").ShouldBeTrue();
    // Should still render even without description (empty cell in table)
  }

  public static async Task Should_format_typed_parameters_with_type_column()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("delay {ms:int}").WithHandler((int ms) => "delayed").WithDescription("Add delay").Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["delay", "--help"]);

    // Assert
    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("ms").ShouldBeTrue();
    // Type column should show int
    terminal.OutputContains("int").ShouldBeTrue();
  }

  public static async Task Should_format_catch_all_parameter()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("exec {*args}").WithHandler((string[] args) => "executed").WithDescription("Execute command with args").Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["exec", "--help"]);

    // Assert - Catch-all parameter name shows as "*args"
    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("*args").ShouldBeTrue();
    // Catch-all parameters are required (must be present, accept 0+ values)
    terminal.OutputContains("Yes").ShouldBeTrue(); // Required
  }

  public static async Task Should_format_optional_parameters()
  {
    // Arrange - use optional parameter with ? inside curly braces
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .Map("greet {name?}").WithHandler((string name) => "greeted").WithDescription("Greet someone").Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["greet", "--help"]);

    // Assert - Optional parameter shows "No" in Required column
    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("name").ShouldBeTrue();
    // Optional params show No in Required column
    terminal.OutputContains("No").ShouldBeTrue();
  }

  public static async Task Should_format_group_commands_as_table()
  {
    // Arrange
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("config")
        .Map("set {key} {value}").WithHandler((string key, string value) => "set").WithDescription("Set config").Done()
        .Map("get {key}").WithHandler((string key) => "got").WithDescription("Get config").Done()
      .Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["config", "--help"]);

    // Assert - Group help should show table of commands
    exitCode.ShouldBe(0);
    terminal.OutputContains("config commands:").ShouldBeTrue();
    terminal.OutputContains("set").ShouldBeTrue();
    terminal.OutputContains("get").ShouldBeTrue();
    terminal.OutputContains("Set config").ShouldBeTrue();
    terminal.OutputContains("Get config").ShouldBeTrue();
  }

  public static async Task Should_keep_command_and_option_names_whole_in_narrow_terminal()
  {
    // Arrange
    using TestTerminal terminal = new() { WindowWidth = 60 };
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("synchronize-repositories {target}").WithHandler((string target) => "synced").WithDescription("This description is deliberately much longer than a narrow terminal so the table must truncate it somewhere near the end").Done()
      .Map("archive-completed-tasks").WithHandler(() => "archived").WithDescription("This description is deliberately much longer than a narrow terminal so the table must truncate it somewhere near the end").Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["--help"]);

    // Assert - first column is whole, the description is truncated
    exitCode.ShouldBe(0);
    terminal.OutputContains("synchronize-repositories").ShouldBeTrue();
    terminal.OutputContains("archive-completed-tasks").ShouldBeTrue();
    terminal.OutputContains("--capabilities --group-filter <group>").ShouldBeTrue();
    terminal.OutputContains("truncate it somewhere near the end").ShouldBeFalse();
    terminal.OutputContains("This description").ShouldBeTrue();
    terminal.OutputContains("…").ShouldBeTrue();
    AssertNoLineWiderThan(terminal, 60);
  }

  public static async Task Should_keep_parameter_and_option_names_whole_in_narrow_route_help()
  {
    // Arrange
    using TestTerminal terminal = new() { WindowWidth = 60 };
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithName("testapp")
      .Map("deploy {environment|The target environment this deployment is pushed to, described at length so it cannot fit} --configuration-profile|The configuration profile, described at length so that it cannot fit either {profile}")
        .WithHandler((string environment, string profile) => "deployed")
        .WithDescription("Deploy")
        .Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["deploy", "--help"]);

    // Assert - Name, Required, Type and Option stay whole; Description truncates
    exitCode.ShouldBe(0);
    terminal.OutputContains("Parameters:").ShouldBeTrue();
    terminal.OutputContains("environment").ShouldBeTrue();
    terminal.OutputContains("Required").ShouldBeTrue();
    terminal.OutputContains("string").ShouldBeTrue();
    terminal.OutputContains("--configuration-profile").ShouldBeTrue();
    terminal.OutputContains("The target").ShouldBeTrue();
    terminal.OutputContains("described at length so it cannot fit").ShouldBeFalse();
    terminal.OutputContains("so that it cannot fit either").ShouldBeFalse();
    terminal.OutputContains("…").ShouldBeTrue();
    AssertNoLineWiderThan(terminal, 60);
  }

  public static async Task Should_keep_group_command_names_whole_in_narrow_terminal()
  {
    // Arrange
    using TestTerminal terminal = new() { WindowWidth = 60 };
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("config")
        .Map("synchronize-settings {key}").WithHandler((string key) => "synced").WithDescription("This description is deliberately much longer than a narrow terminal so the table must truncate it somewhere near the end").Done()
      .Done()
      .Build();

    // Act
    int exitCode = await app.RunAsync(["config", "--help"]);

    // Assert
    exitCode.ShouldBe(0);
    terminal.OutputContains("synchronize-settings").ShouldBeTrue();
    terminal.OutputContains("truncate it somewhere near the end").ShouldBeFalse();
    terminal.OutputContains("This description").ShouldBeTrue();
    terminal.OutputContains("…").ShouldBeTrue();
    AssertNoLineWiderThan(terminal, 60);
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

} // namespace TimeWarp.Nuru.Tests.Help
