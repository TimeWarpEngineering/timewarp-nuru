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
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("worktree")
        .Map("add {path}").WithHandler((string path) => "Added " + path).WithDescription("Add a new worktree").Done()
        .Map("list").WithHandler(() => "Listed").WithDescription("List all worktrees").Done()
        .Map("remove {path}").WithHandler((string path) => "Removed " + path).WithDescription("Remove a worktree").Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["worktree", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("worktree commands:").ShouldBeTrue("Should show group header");
    testTerminal.OutputContains("add").ShouldBeTrue("Should list add command");
    testTerminal.OutputContains("list").ShouldBeTrue("Should list list command");
    testTerminal.OutputContains("remove").ShouldBeTrue("Should list remove command");
    testTerminal.OutputContains("Add a new worktree").ShouldBeTrue("Should show add description");
    testTerminal.OutputContains("List all worktrees").ShouldBeTrue("Should show list description");
  }

  public static async Task Should_show_group_level_help_with_short_form()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("config")
        .Map("set {key} {value}").WithHandler((string key, string value) => "Set").WithDescription("Set a config value").Done()
        .Map("get {key}").WithHandler((string key) => "Got").WithDescription("Get a config value").Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["config", "-h"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("config commands:").ShouldBeTrue("Should show group header");
    testTerminal.OutputContains("set").ShouldBeTrue("Should list set command");
    testTerminal.OutputContains("get").ShouldBeTrue("Should list get command");
  }

  public static async Task Should_not_intercept_per_route_help()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("worktree")
        .Map("add {path} --force,-f?").WithHandler((string path, bool force) => "Added").WithDescription("Add a new worktree").Done()
        .Map("list").WithHandler(() => "Listed").WithDescription("List all worktrees").Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["worktree", "add", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("worktree commands:").ShouldBeFalse("Should NOT show group header");
    testTerminal.OutputContains("Add a new worktree").ShouldBeTrue("Should show route description");
    testTerminal.OutputContains("--force").ShouldBeTrue("Should show route options");
    testTerminal.OutputContains("path").ShouldBeTrue("Should show route parameters");
  }

  public static async Task Should_show_help_for_multi_word_group_prefix()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("remote origin")
        .Map("push").WithHandler(() => "Pushed").WithDescription("Push to remote origin").Done()
        .Map("pull").WithHandler(() => "Pulled").WithDescription("Pull from remote origin").Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["remote", "origin", "--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("remote origin commands:").ShouldBeTrue("Should show multi-word group header");
    testTerminal.OutputContains("push").ShouldBeTrue("Should list push command");
    testTerminal.OutputContains("pull").ShouldBeTrue("Should list pull command");
  }

  public static async Task Should_handle_multiple_groups()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("worktree")
        .Map("add {path}").WithHandler((string path) => "Added").WithDescription("Add worktree").Done()
        .Map("remove {path}").WithHandler((string path) => "Removed").WithDescription("Remove worktree").Done()
      .Done()
      .WithGroupPrefix("branch")
        .Map("create {name}").WithHandler((string name) => "Created").WithDescription("Create branch").Done()
        .Map("delete {name}").WithHandler((string name) => "Deleted").WithDescription("Delete branch").Done()
      .Done()
      .Build();

    int worktreeExitCode = await nuruApp.RunAsync(["worktree", "--help"]);

    worktreeExitCode.ShouldBe(0);
    testTerminal.OutputContains("worktree commands:").ShouldBeTrue("Should show worktree group header");
    testTerminal.OutputContains("Add worktree").ShouldBeTrue("Should show worktree commands");
    testTerminal.OutputContains("Create branch").ShouldBeFalse("Should NOT show branch commands in worktree help");
  }

  public static async Task Should_not_execute_handlers_when_group_help_requested()
  {
    GroupHelpHandlerFlags.HandlerExecuted = false;

    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithGroupPrefix("dangerous")
        .Map("destroy").WithHandler(GroupHelpHandlerFlags.DangerousHandler).WithDescription("Destroy everything").Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["dangerous", "--help"]);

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
