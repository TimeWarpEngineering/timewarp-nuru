#region Purpose
// The extension point for `dev test`: how a repo runs its full suite and
// one test file. The package owns the route and its options; the repo owns this.
#endregion
#region Design
// A repo implements IDevTestRunner, or uses JaribuDevTestRunner from
// content/any/test-runners/, and returns it from DevTestRunners.ConfigureRunner
// (dev-test-runners.cs). SupportedDevTestOptions lists the selection options the runner honours.
// DevTestSession refuses a run that passes any other option, so a runner never has to
// check for options it ignores. Both methods return the process exit code: 0 passed,
// anything else failed. Output goes straight to the console from the child process. RunFileAsync
// receives a full path to a file that exists; the session has already checked it.
#endregion

namespace DevCli;

internal interface IDevTestRunner
{
  string Name { get; }

  DevTestOptions SupportedDevTestOptions { get; }

  ValueTask<int> RunSuiteAsync(DevTestContext devTestContext, CancellationToken cancellationToken);

  ValueTask<int> RunFileAsync(string filePath, DevTestContext devTestContext, CancellationToken cancellationToken);
}

internal sealed record DevTestContext(string RepoRoot, DevTestSelection DevTestSelection);
