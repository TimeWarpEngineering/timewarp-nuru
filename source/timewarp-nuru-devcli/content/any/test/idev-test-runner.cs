#region Purpose
// The extension point for `dev test` (kanban task 614): how a repo runs its full suite and
// one test file. The package owns the route and its options; the repo owns this.
#endregion
#region Design
// A repo implements IDevTestRunner, or uses JaribuDevTestRunner from
// content/any/test-runners/, and returns it from DevTestRunners.ConfigureRunner
// (dev-test-runners.cs). SupportedDevTestOptions lists the selection options the runner honours.
// DevTestSession refuses a run that passes any other option, so a runner never has to
// check for options it ignores. Both methods return the process exit code: 0 passed,
// anything else failed. Output goes straight to the console from the child process.
#endregion

namespace DevCli;

/// <summary>Runs a repo's tests for <c>dev test</c>.</summary>
internal interface IDevTestRunner
{
  /// <summary>Short runner name printed in <c>dev test</c> messages (<c>jaribu</c>).</summary>
  string Name { get; }

  /// <summary>
  /// The selection options this runner honours. A run that passes any other option is
  /// refused before anything runs.
  /// </summary>
  DevTestOptions SupportedDevTestOptions { get; }

  /// <summary>Runs the repo's full suite with the selection in <paramref name="devTestContext"/>.</summary>
  /// <returns>The exit code: 0 when every test passed.</returns>
  ValueTask<int> RunSuiteAsync(DevTestContext devTestContext, CancellationToken cancellationToken);

  /// <summary>Runs the one test file at <paramref name="filePath"/> (a full path that exists).</summary>
  /// <returns>The exit code: 0 when every test in the file passed.</returns>
  ValueTask<int> RunFileAsync(string filePath, DevTestContext devTestContext, CancellationToken cancellationToken);
}

/// <summary>What one <c>dev test</c> run hands its runner.</summary>
/// <param name="RepoRoot">The git root, or the current directory when there is none.</param>
/// <param name="DevTestSelection">The selection options passed on the command line.</param>
internal sealed record DevTestContext(string RepoRoot, DevTestSelection DevTestSelection);
