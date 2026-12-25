#region Purpose
// Exercise both runner registrations at compile time. Only Jaribu accepts file arguments.
#endregion

namespace DevCli;

internal static partial class DevTestRunners
{
  static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner) =>
    devTestRunner = testCommand.Files is { Length: > 0 }
      ? new JaribuDevTestRunner("tests/run-tests.cs")
      : new DotNetDevTestRunner();
}
