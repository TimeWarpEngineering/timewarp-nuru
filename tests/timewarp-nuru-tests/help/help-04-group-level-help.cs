#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#pragma warning disable RCS1163 // Unused parameter - parameters must match route pattern names for binding

#region Purpose
// Tests group-level help support.
// Validates "group --help" shows help for all commands within that group.
// Covers: basic group help, short form (-h), and ensuring per-route help still works.
#endregion

#region Design
// Group help must not execute any handler, and a request for one route inside the group still shows per-route
// help, not group help.
// Handler flags live in a static class to avoid lambda closures.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class GroupLevelHelpTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<GroupLevelHelpTests>();

  public static async Task Should_show_group_level_help()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("worktree")
        .Map("add {path}").WithHandler((string path) => "Added " + path).WithDescription("Add a new worktree").Done()
        .Map("list").WithHandler(() => "Listed").WithDescription("List all worktrees").Done()
        .Map("remove {path}").WithHandler((string path) => "Removed " + path).WithDescription("Remove a worktree").Done()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["worktree", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("worktree commands:").ShouldBeTrue("Should show group header");
    terminal.OutputContains("add").ShouldBeTrue("Should list add command");
    terminal.OutputContains("list").ShouldBeTrue("Should list list command");
    terminal.OutputContains("remove").ShouldBeTrue("Should list remove command");
    terminal.OutputContains("Add a new worktree").ShouldBeTrue("Should show add description");
    terminal.OutputContains("List all worktrees").ShouldBeTrue("Should show list description");
  }

  public static async Task Should_show_group_level_help_with_short_form()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("config")
        .Map("set {key} {value}").WithHandler((string key, string value) => "Set").WithDescription("Set a config value").Done()
        .Map("get {key}").WithHandler((string key) => "Got").WithDescription("Get a config value").Done()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["config", "-h"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("config commands:").ShouldBeTrue("Should show group header");
    terminal.OutputContains("set").ShouldBeTrue("Should list set command");
    terminal.OutputContains("get").ShouldBeTrue("Should list get command");
  }

  public static async Task Should_not_intercept_per_route_help()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("worktree")
        .Map("add {path} --force,-f?").WithHandler((string path, bool force) => "Added").WithDescription("Add a new worktree").Done()
        .Map("list").WithHandler(() => "Listed").WithDescription("List all worktrees").Done()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["worktree", "add", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("worktree commands:").ShouldBeFalse("Should NOT show group header");
    terminal.OutputContains("Add a new worktree").ShouldBeTrue("Should show route description");
    terminal.OutputContains("--force").ShouldBeTrue("Should show route options");
    terminal.OutputContains("path").ShouldBeTrue("Should show route parameters");
  }

  public static async Task Should_show_help_for_multi_word_group_prefix()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("remote origin")
        .Map("push").WithHandler(() => "Pushed").WithDescription("Push to remote origin").Done()
        .Map("pull").WithHandler(() => "Pulled").WithDescription("Pull from remote origin").Done()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["remote", "origin", "--help"]);

    exitCode.ShouldBe(0);
    terminal.OutputContains("remote origin commands:").ShouldBeTrue("Should show multi-word group header");
    terminal.OutputContains("push").ShouldBeTrue("Should list push command");
    terminal.OutputContains("pull").ShouldBeTrue("Should list pull command");
  }

  public static async Task Should_handle_multiple_groups()
  {
    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("worktree")
        .Map("add {path}").WithHandler((string path) => "Added").WithDescription("Add worktree").Done()
        .Map("remove {path}").WithHandler((string path) => "Removed").WithDescription("Remove worktree").Done()
      .Done()
      .WithGroupPrefix("branch")
        .Map("create {name}").WithHandler((string name) => "Created").WithDescription("Create branch").Done()
        .Map("delete {name}").WithHandler((string name) => "Deleted").WithDescription("Delete branch").Done()
      .Done()
      .Build();

    int worktreeExitCode = await app.RunAsync(["worktree", "--help"]);

    worktreeExitCode.ShouldBe(0);
    terminal.OutputContains("worktree commands:").ShouldBeTrue("Should show worktree group header");
    terminal.OutputContains("Add worktree").ShouldBeTrue("Should show worktree commands");
    terminal.OutputContains("Create branch").ShouldBeFalse("Should NOT show branch commands in worktree help");
  }

  public static async Task Should_not_execute_handlers_when_group_help_requested()
  {
    GroupHelpHandlerFlags.HandlerExecuted = false;

    using TestTerminal terminal = new();
    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("dangerous")
        .Map("destroy").WithHandler(GroupHelpHandlerFlags.DangerousHandler).WithDescription("Destroy everything").Done()
      .Done()
      .Build();

    int exitCode = await app.RunAsync(["dangerous", "--help"]);

    exitCode.ShouldBe(0);
    GroupHelpHandlerFlags.HandlerExecuted.ShouldBeFalse("Handler should NOT be executed when group help is requested");
  }
}

public static class GroupHelpHandlerFlags
{
  public static bool HandlerExecuted { get; set; }

  public static string DangerousHandler()
  {
    HandlerExecuted = true;
    return "destroyed";
  }
}

}
