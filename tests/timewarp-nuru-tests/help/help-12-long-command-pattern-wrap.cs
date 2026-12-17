#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Task 627: a command pattern wider than the terminal wraps in the help Command column instead of
// squeezing the Description column to a sliver. Covers group help ("task --help") and the root
// command list (a grouped route shows its raw route pattern there) at 60, 80 and 190 columns.
#endregion

#region Design
// The long route sits before a short sibling in the same group, so the long row's table lines run
// from the line whose first cell starts with "campaign" up to the line whose first cell is "list".
// Joining the first-column pieces with spaces rebuilds the pattern, which proves the last option
// survives; joining the description pieces rebuilds the description, which proves no word was
// split across lines. No "…" appears and no line is wider than the terminal.
// The generator reads route patterns and descriptions as literals, so Map and WithDescription repeat
// the RoutePattern and description constants verbatim.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Help
{

[TestTag("Help")]
public class HelpLongCommandPatternWrapTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<HelpLongCommandPatternWrapTests>();

  private const string RoutePattern =
    "campaign {parent} --include-archived-children? --skip-blocked-children? --show-dependency-graph? " +
    "--emit-machine-readable-json? --refresh-remote-state-first? --respect-claim-holders? " +
    "--dry-run-without-launching? --final-trailing-option?";

  private const string LongPattern =
    "campaign {parent} [--include-archived-children] [--skip-blocked-children] [--show-dependency-graph] " +
    "[--emit-machine-readable-json] [--refresh-remote-state-first] [--respect-claim-holders] " +
    "[--dry-run-without-launching] [--final-trailing-option]";

  private const string LongDescription = "Walk the campaign tree under a parent task and report each child status";

  private const string ShortDescription = "List tasks";

  public static async Task Should_wrap_long_group_pattern_at_60_columns() => await AssertGroupHelp(60);

  public static async Task Should_wrap_long_group_pattern_at_80_columns() => await AssertGroupHelp(80);

  public static async Task Should_wrap_long_group_pattern_at_190_columns() => await AssertGroupHelp(190);

  public static async Task Should_wrap_long_root_pattern_at_60_columns() => await AssertRootHelp(60);

  public static async Task Should_wrap_long_root_pattern_at_80_columns() => await AssertRootHelp(80);

  public static async Task Should_wrap_long_root_pattern_at_190_columns() => await AssertRootHelp(190);

  private static async Task AssertGroupHelp(int width)
  {
    (LongPattern.Length > 190).ShouldBeTrue("the pattern must be longer than the widest terminal under test");
    string output = await RenderHelp(width, ["task", "--help"]);
    List<string[]> rows = TableRows(output);
    rows.Any(cells => cells.Contains("Description")).ShouldBeTrue($"the Description header should stay whole. Output:\n{output}");
    AssertLongRow(rows, LongPattern, output);
    AssertShortRow(rows, "list", output);
    output.Contains('…').ShouldBeFalse($"nothing should be truncated. Output:\n{output}");
    AssertNoLineWiderThan(output, width);
  }

  private static async Task AssertRootHelp(int width)
  {
    string output = await RenderHelp(width, ["--help"]);
    List<string[]> rows = TableRows(output);
    AssertLongRow(rows, "task " + RoutePattern, output);
    AssertShortRow(rows, "task list", output);
    output.Contains('…').ShouldBeFalse($"nothing should be truncated. Output:\n{output}");
    AssertNoLineWiderThan(output, width);
  }

  private static async Task<string> RenderHelp(int width, string[] args)
  {
    using TestTerminal testTerminal = new() { WindowWidth = width };
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .WithName("testapp")
      .WithGroupPrefix("task")
        .Map("campaign {parent} --include-archived-children? --skip-blocked-children? --show-dependency-graph? --emit-machine-readable-json? --refresh-remote-state-first? --respect-claim-holders? --dry-run-without-launching? --final-trailing-option?")
          .WithHandler((string parent, bool includeArchivedChildren, bool skipBlockedChildren, bool showDependencyGraph, bool emitMachineReadableJson, bool refreshRemoteStateFirst, bool respectClaimHolders, bool dryRunWithoutLaunching, bool finalTrailingOption) =>
            $"{parent} {includeArchivedChildren} {skipBlockedChildren} {showDependencyGraph} {emitMachineReadableJson} {refreshRemoteStateFirst} {respectClaimHolders} {dryRunWithoutLaunching} {finalTrailingOption}")
          .WithDescription("Walk the campaign tree under a parent task and report each child status")
          .Done()
        .Map("list").WithHandler(() => "listed").WithDescription("List tasks").Done()
      .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(args);

    exitCode.ShouldBe(0);
    return testTerminal.Output;
  }

  private static void AssertLongRow(List<string[]> rows, string expectedPattern, string output)
  {
    string firstWord = expectedPattern.Split(' ')[0] + " " + expectedPattern.Split(' ')[1];
    int start = rows.FindIndex(cells => cells[0].StartsWith(firstWord, StringComparison.Ordinal));
    start.ShouldBeGreaterThanOrEqualTo(0, $"no row starts with '{firstWord}'. Output:\n{output}");
    List<string> patternParts = [];
    List<string> descriptionParts = [];
    for (int index = start; index < rows.Count; index++)
    {
      string[] cells = rows[index];
      if (index > start && (cells[0] == "list" || cells[0] == "task list" || (cells[0].Length == 0 && cells[^1].Length == 0)))
      {
        break;
      }

      patternParts.Add(cells[0]);
      descriptionParts.Add(cells[^1]);
    }

    (patternParts.Count > 1).ShouldBeTrue($"the long pattern should wrap onto continuation lines. Output:\n{output}");
    string.Join(' ', patternParts.Where(part => part.Length != 0)).ShouldBe(expectedPattern, $"Output:\n{output}");
    patternParts[^1].Length.ShouldBeGreaterThan(0);
    string.Join(' ', descriptionParts.Where(part => part.Length != 0)).ShouldBe(LongDescription, $"Output:\n{output}");
  }

  private static void AssertShortRow(List<string[]> rows, string command, string output)
  {
    string[]? row = rows.Find(cells => cells[0] == command);
    row.ShouldNotBeNull($"the short command '{command}' should stay whole on one line. Output:\n{output}");
    row[^1].ShouldBe(ShortDescription);
  }

  private static List<string[]> TableRows(string output)
  {
    List<string[]> rows = [];
    foreach (string line in output.Split('\n'))
    {
      string visible = StripAnsi(line.TrimEnd('\r')).Trim();
      if (!visible.StartsWith('│'))
      {
        continue;
      }

      string[] cells = [.. visible.Split('│')[1..^1].Select(cell => cell.Trim())];
      if (cells.Length >= 2)
      {
        rows.Add(cells);
      }
    }

    return rows;
  }

  private static string StripAnsi(string text) =>
    System.Text.RegularExpressions.Regex.Replace(text, "\u001b\\[[0-9;]*m", "");

  private static void AssertNoLineWiderThan(string output, int width)
  {
    foreach (string line in output.Split('\n'))
    {
      string visible = StripAnsi(line.TrimEnd('\r'));
      (visible.Length <= width).ShouldBeTrue($"Line wider than {width}: '{visible}'");
    }
  }
}

}
