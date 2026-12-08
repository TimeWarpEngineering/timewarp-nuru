#region Purpose
// Registers a Jaribu runner for the opt-in `dev test` command (kanban 614), as a consumer
// that compiles content/any/test/ does. Built, not run.
#endregion

namespace DevCli;

internal static partial class DevTestRunners
{
  static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner) =>
    devTestRunner = new JaribuDevTestRunner("tests/run-tests.cs");
}
