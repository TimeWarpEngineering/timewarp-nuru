#!/usr/bin/env -S dotnet --

#region Purpose
// Pins DevTestSession, the engine behind the shared `dev test` command (kanban task 614): named
// files run one at a time in order, every file runs after a failure, the exit code is non-zero
// when any file fails, the full suite runs when no file is named, and a run is refused before
// anything starts when there is no runner, a missing file, or an option the runner does not
// support. Also pins DevTestSelection and the Jaribu runner's tag variables.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class DevTestSessionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DevTestSessionTests>();

  public static Task Jaribu_checks_project_references_in_the_selected_configuration()
  {
    JaribuDevTestRunner jaribuDevTestRunner = new("suite.cs");
    string suite = jaribuDevTestRunner.CreateRun("suite.cs", Context()).ToCommandString();
    suite.ShouldContain("--configuration Release");
    suite.ShouldContain("--no-cache");
    suite.ShouldContain("--file suite.cs");

    JaribuDevTestRunner debugJaribuDevTestRunner = new("suite.cs", configuration: "Debug");
    string file = debugJaribuDevTestRunner.CreateRun("single.cs", Context()).ToCommandString();
    file.ShouldContain("--configuration Debug");
    file.ShouldContain("--no-cache");
    file.ShouldContain("--file single.cs");
    return Task.CompletedTask;
  }

  public static async Task Files_run_one_at_a_time_in_the_order_given()
  {
    using TempFiles tempFiles = new("c.cs", "a.cs", "b.cs");
    FakeDevTestRunner fakeDevTestRunner = new();
    using TestTerminal testTerminal = new();

    int exitCode = await DevTestSession.RunAsync(fakeDevTestRunner, tempFiles.Paths, Context(), testTerminal, CancellationToken.None);

    exitCode.ShouldBe(0);
    fakeDevTestRunner.Events.ShouldBe(
    [
      $"start {tempFiles.Paths[0]}", $"end {tempFiles.Paths[0]}",
      $"start {tempFiles.Paths[1]}", $"end {tempFiles.Paths[1]}",
      $"start {tempFiles.Paths[2]}", $"end {tempFiles.Paths[2]}"
    ]);
    testTerminal.OutputContains($"PASS {tempFiles.Paths[0]} (").ShouldBeTrue();
    testTerminal.OutputContains("dev test: 3 passed, 0 failed").ShouldBeTrue();
  }

  public static async Task Failing_file_exits_non_zero_and_the_rest_still_run()
  {
    using TempFiles tempFiles = new("one.cs", "two.cs", "three.cs");
    FakeDevTestRunner fakeDevTestRunner = new() { FailingFile = tempFiles.Paths[1] };
    using TestTerminal testTerminal = new();

    int exitCode = await DevTestSession.RunAsync(fakeDevTestRunner, tempFiles.Paths, Context(), testTerminal, CancellationToken.None);

    exitCode.ShouldBe(1);
    fakeDevTestRunner.Files.Count.ShouldBe(3);
    testTerminal.OutputContains($"FAIL {tempFiles.Paths[1]} (exit 3,").ShouldBeTrue();
    testTerminal.OutputContains($"PASS {tempFiles.Paths[2]} (").ShouldBeTrue();
    testTerminal.OutputContains("dev test: 2 passed, 1 failed").ShouldBeTrue();
    testTerminal.OutputContains($"  FAIL {tempFiles.Paths[1]}").ShouldBeTrue();
  }

  public static async Task No_files_runs_the_full_suite_and_returns_its_exit_code()
  {
    FakeDevTestRunner fakeDevTestRunner = new() { SuiteExitCode = 7 };
    using TestTerminal testTerminal = new();

    int exitCode = await DevTestSession.RunAsync(fakeDevTestRunner, [], Context(), testTerminal, CancellationToken.None);

    exitCode.ShouldBe(7);
    fakeDevTestRunner.Events.ShouldBe(["suite"]);
    testTerminal.OutputContains("dev test: full suite failed (exit 7,").ShouldBeTrue();
  }

  public static async Task Selection_reaches_the_runner()
  {
    using TempFiles tempFiles = new("a.cs");
    FakeDevTestRunner fakeDevTestRunner = new() { SupportedDevTestOptions = DevTestOptions.All };
    DevTestSelection devTestSelection = DevTestSelection.Create("Name~X", ["ci", "smoke"], ["slow"], "Suite", "Login");
    using TestTerminal testTerminal = new();

    int exitCode = await DevTestSession.RunAsync(fakeDevTestRunner, tempFiles.Paths, Context(devTestSelection), testTerminal, CancellationToken.None);

    exitCode.ShouldBe(0);
    fakeDevTestRunner.LastDevTestSelection.ShouldBe(devTestSelection);
  }

  public static async Task Unsupported_option_is_refused_by_name_and_nothing_runs()
  {
    using TempFiles tempFiles = new("a.cs");
    FakeDevTestRunner fakeDevTestRunner = new() { SupportedDevTestOptions = DevTestOptions.FilterTag | DevTestOptions.ExcludeTag };
    DevTestSelection devTestSelection = DevTestSelection.Create("Name~X", ["ci"], [], null, "Login");
    using TestTerminal testTerminal = new();

    int exitCode = await DevTestSession.RunAsync(fakeDevTestRunner, tempFiles.Paths, Context(devTestSelection), testTerminal, CancellationToken.None);

    exitCode.ShouldBe(1);
    fakeDevTestRunner.Events.ShouldBeEmpty();
    testTerminal.ErrorOutput.ShouldContain("the fake runner does not support --filter, --filter-method. Nothing ran.");
    testTerminal.ErrorOutput.ShouldContain("fake supports: --filter-tag, --exclude-tag");
  }

  public static async Task Unsupported_option_is_refused_for_the_full_suite_too()
  {
    FakeDevTestRunner fakeDevTestRunner = new() { SupportedDevTestOptions = DevTestOptions.None };
    DevTestSelection devTestSelection = DevTestSelection.Create(null, [], ["slow"], null, null);
    using TestTerminal testTerminal = new();

    int exitCode = await DevTestSession.RunAsync(fakeDevTestRunner, [], Context(devTestSelection), testTerminal, CancellationToken.None);

    exitCode.ShouldBe(1);
    fakeDevTestRunner.Events.ShouldBeEmpty();
    testTerminal.ErrorOutput.ShouldContain("does not support --exclude-tag");
    testTerminal.ErrorOutput.ShouldContain("fake supports: none");
  }

  public static async Task Missing_file_is_refused_and_nothing_runs()
  {
    using TempFiles tempFiles = new("present.cs");
    string missing = Path.Combine(Path.GetTempPath(), $"dev-test-missing-{Guid.NewGuid():N}.cs");
    FakeDevTestRunner fakeDevTestRunner = new();
    using TestTerminal testTerminal = new();

    int exitCode = await DevTestSession.RunAsync(fakeDevTestRunner, [tempFiles.Paths[0], missing], Context(), testTerminal, CancellationToken.None);

    exitCode.ShouldBe(1);
    fakeDevTestRunner.Events.ShouldBeEmpty();
    testTerminal.ErrorOutput.ShouldContain($"dev test: test file not found: {missing}");
  }

  public static async Task No_runner_is_refused_with_how_to_register_one()
  {
    using TestTerminal testTerminal = new();

    int exitCode = await DevTestSession.RunAsync(null, [], Context(), testTerminal, CancellationToken.None);

    exitCode.ShouldBe(1);
    testTerminal.ErrorOutput.ShouldContain(DevTestSession.NoRunnerLine);
    testTerminal.ErrorOutput.ShouldContain("DevTestRunners.ConfigureRunner");
  }

  public static async Task Selection_drops_blank_values_and_reports_used_options()
  {
    DevTestSelection devTestSelection = DevTestSelection.Create(" ", [" ci ", ""], null, "  Suite ", null);

    devTestSelection.Filter.ShouldBeNull();
    devTestSelection.FilterTags.ShouldBe(["ci"]);
    devTestSelection.ExcludeTags.ShouldBeEmpty();
    devTestSelection.FilterClass.ShouldBe("Suite");
    devTestSelection.UsedDevTestOptions.ShouldBe(DevTestOptions.FilterTag | DevTestOptions.FilterClass);
    DevTestSelection.EmptyDevTestSelection.UsedDevTestOptions.ShouldBe(DevTestOptions.None);
    DevTestSelection.OptionNames(DevTestOptions.All).ShouldBe("--filter, --filter-tag, --exclude-tag, --filter-class, --filter-method");

    await Task.CompletedTask;
  }

  public static async Task Jaribu_runner_maps_tags_to_its_comma_list_variables()
  {
    DevTestSelection devTestSelection = DevTestSelection.Create(null, ["ci", "smoke"], ["slow"], null, null);

    IReadOnlyDictionary<string, string> variables = JaribuDevTestRunner.SelectionVariables(devTestSelection);

    variables.Count.ShouldBe(2);
    variables[JaribuDevTestRunner.FilterTagVariable].ShouldBe("ci,smoke");
    variables[JaribuDevTestRunner.ExcludeTagVariable].ShouldBe("slow");
    JaribuDevTestRunner.SelectionVariables(DevTestSelection.EmptyDevTestSelection).Count.ShouldBe(0);

    await Task.CompletedTask;
  }

  public static async Task Jaribu_runner_supports_only_the_tag_options()
  {
    JaribuDevTestRunner jaribuDevTestRunner = new("tests/run-tests.cs");

    jaribuDevTestRunner.Name.ShouldBe("jaribu");
    jaribuDevTestRunner.SupportedDevTestOptions.ShouldBe(DevTestOptions.FilterTag | DevTestOptions.ExcludeTag);

    await Task.CompletedTask;
  }

  public static async Task Jaribu_runner_refuses_a_tag_with_a_comma()
  {
    DevTestSelection devTestSelection = DevTestSelection.Create(null, ["a,b"], [], null, null);

    ArgumentException argumentException = Should.Throw<ArgumentException>(() => JaribuDevTestRunner.SelectionVariables(devTestSelection));

    argumentException.Message.ShouldContain("--filter-tag 'a,b' contains a comma");
    await Task.CompletedTask;
  }

  private static DevTestContext Context(DevTestSelection? devTestSelection = null) =>
    new(Environment.CurrentDirectory, devTestSelection ?? DevTestSelection.EmptyDevTestSelection);
}

internal sealed class FakeDevTestRunner : IDevTestRunner
{
  public List<string> Events { get; } = [];

  public List<string> Files { get; } = [];

  public string? FailingFile { get; init; }

  public int SuiteExitCode { get; init; }

  public DevTestSelection? LastDevTestSelection { get; private set; }

  public string Name => "fake";

  public DevTestOptions SupportedDevTestOptions { get; init; } = DevTestOptions.All;

  public ValueTask<int> RunSuiteAsync(DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    LastDevTestSelection = devTestContext.DevTestSelection;
    Events.Add("suite");
    return ValueTask.FromResult(SuiteExitCode);
  }

  public async ValueTask<int> RunFileAsync(string filePath, DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    LastDevTestSelection = devTestContext.DevTestSelection;
    Files.Add(filePath);
    Events.Add($"start {filePath}");
    await Task.Delay(20, cancellationToken).ConfigureAwait(false);
    Events.Add($"end {filePath}");
    return filePath == FailingFile ? 3 : 0;
  }
}

internal sealed class TempFiles : IDisposable
{
  private readonly string Root;

  public TempFiles(params string[] names)
  {
    Root = Path.Combine(Path.GetTempPath(), $"dev-test-{Guid.NewGuid():N}");
    Directory.CreateDirectory(Root);
    Paths = [.. names.Select(name => Path.Combine(Root, name))];
    foreach (string path in Paths)
    {
      File.WriteAllText(path, string.Empty);
    }
  }

  public string[] Paths { get; }

  public void Dispose() => Directory.Delete(Root, recursive: true);
}

}
