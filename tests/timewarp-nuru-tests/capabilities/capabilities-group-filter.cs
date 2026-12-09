#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the --capabilities --group-filter option.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Core.CapabilitiesGroupFilter
{

[TestTag("Capabilities")]
public class CapabilitiesGroupFilterTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CapabilitiesGroupFilterTests>();

  public static async Task Should_filter_endpoints_by_single_segment_group_prefix()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("kanban")
        .Map("list").WithHandler(() => "kanban list").Done()
        .Map("add").WithHandler(() => "kanban add").Done()
        .Done()
      .WithGroupPrefix("config")
        .Map("get").WithHandler(() => "config get").Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities", "--group-filter", "kanban"]);

    terminal.OutputContains("kanban list").ShouldBeTrue("Should contain kanban list");
    terminal.OutputContains("kanban add").ShouldBeTrue("Should contain kanban add");
    terminal.OutputContains("config get").ShouldBeFalse("Should NOT contain config get");

    await Task.CompletedTask;
  }

  public static async Task Should_filter_endpoints_by_multi_segment_group_prefix()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("admin")
        .WithGroupPrefix("config")
          .Map("get").WithHandler(() => "admin config get").Done()
          .Map("set").WithHandler(() => "admin config set").Done()
          .Done()
        .WithGroupPrefix("users")
          .Map("list").WithHandler(() => "admin users list").Done()
          .Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities", "--group-filter", "admin.config"]);

    terminal.OutputContains("admin config get").ShouldBeTrue("Should contain admin config get");
    terminal.OutputContains("admin config set").ShouldBeTrue("Should contain admin config set");
    terminal.OutputContains("admin users list").ShouldBeFalse("Should NOT contain admin users list");

    await Task.CompletedTask;
  }

  public static async Task Should_return_empty_endpoints_when_no_match()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("kanban")
        .Map("list").WithHandler(() => "kanban list").Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities", "--group-filter", "nonexistent"]);

    terminal.OutputContains("\"endpoints\": []").ShouldBeTrue("Should have empty endpoints array");
    terminal.OutputContains("kanban list").ShouldBeFalse("Should NOT contain kanban list");

    await Task.CompletedTask;
  }

  public static async Task Should_include_filter_metadata_in_output()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("kanban")
        .Map("list").WithHandler(() => "kanban list").Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities", "--group-filter", "kanban"]);

    terminal.OutputContains("\"filter\":").ShouldBeTrue("Should contain filter field");
    terminal.OutputContains("\"group\": \"kanban\"").ShouldBeTrue("Should contain group value in filter");

    await Task.CompletedTask;
  }

  public static async Task Should_not_include_filter_metadata_when_no_filter()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("kanban")
        .Map("list").WithHandler(() => "kanban list").Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities"]);

    terminal.OutputContains("\"filter\":").ShouldBeFalse("Should NOT contain filter field when no filter applied");

    await Task.CompletedTask;
  }

  public static async Task Should_support_short_form_flag()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("kanban")
        .Map("list").WithHandler(() => "kanban list").Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities", "-g", "kanban"]);

    terminal.OutputContains("kanban list").ShouldBeTrue("Should contain kanban list");
    terminal.OutputContains("\"group\": \"kanban\"").ShouldBeTrue("Should contain group value in filter");

    await Task.CompletedTask;
  }

  public static async Task Should_match_group_path_as_prefix()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("admin")
        .Map("status").WithHandler(() => "admin status").Done()
        .Done()
      .WithGroupPrefix("admin")
        .WithGroupPrefix("config")
          .Map("get").WithHandler(() => "admin config get").Done()
          .Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities", "--group-filter", "admin"]);

    terminal.OutputContains("admin status").ShouldBeTrue("Should contain admin status");
    terminal.OutputContains("admin config get").ShouldBeTrue("Should contain admin config get (prefix match)");

    await Task.CompletedTask;
  }

  public static async Task Should_match_partial_group_path_prefix()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("admin")
        .WithGroupPrefix("config")
          .Map("get").WithHandler(() => "admin config get").Done()
          .Map("set").WithHandler(() => "admin config set").Done()
          .Done()
        .WithGroupPrefix("users")
          .Map("list").WithHandler(() => "admin users list").Done()
          .Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities", "--group-filter", "admin"]);

    terminal.OutputContains("admin config get").ShouldBeTrue("Should contain admin config get");
    terminal.OutputContains("admin config set").ShouldBeTrue("Should contain admin config set");
    terminal.OutputContains("admin users list").ShouldBeTrue("Should contain admin users list");

    await Task.CompletedTask;
  }

  public static async Task Should_match_case_insensitively()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("Kanban")
        .Map("list").WithHandler(() => "Kanban list").Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities", "--group-filter", "kanban"]);

    terminal.OutputContains("Kanban list").ShouldBeTrue("Should contain Kanban list (case-insensitive match)");

    await Task.CompletedTask;
  }

  public static async Task Should_match_mixed_case_filter()
  {
    using TestTerminal terminal = new();

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .WithGroupPrefix("kanban")
        .Map("list").WithHandler(() => "kanban list").Done()
        .Done()
      .Build();

    await app.RunAsync(["--capabilities", "--group-filter", "KANBAN"]);

    terminal.OutputContains("kanban list").ShouldBeTrue("Should contain kanban list (case-insensitive match)");

    await Task.CompletedTask;
  }
}

}
