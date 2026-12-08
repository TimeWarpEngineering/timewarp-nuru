#region Purpose
// Where `dev test` gets the repo's runner (kanban task 614).
#endregion
#region Design
// A partial method, like DevAuditChecks.AddRepoChecks: DevCli is a source-only package, so
// this class compiles into the consuming dev CLI's own assembly, and the repo implements
// ConfigureRunner in its tools/dev-cli:
//
//   internal static partial class DevTestRunners
//   {
//     static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner) =>
//       devTestRunner = new JaribuDevTestRunner("tests/run-tests.cs");
//   }
//
// The command is passed in so a repo reads the options it added to TestCommand in its own
// partial (nuru's --phase and --coverage) when it builds the runner. ConfigureRunner may
// throw to refuse an option combination the repo cannot run. A repo that implements nothing
// gets no runner, and `dev test` says how to register one and exits 1. There is no default
// runner: not every repo uses Jaribu, and silently running the wrong framework would hide that.
#endregion

namespace DevCli;

/// <summary>Returns the runner the repo registered for <c>dev test</c>.</summary>
internal static partial class DevTestRunners
{
  /// <summary>
  /// The runner the repo set in <c>ConfigureRunner</c> for <paramref name="testCommand"/>, or
  /// <see langword="null"/> when it set none.
  /// </summary>
  public static IDevTestRunner? For(TestCommand testCommand)
  {
    ArgumentNullException.ThrowIfNull(testCommand);

    IDevTestRunner? devTestRunner = null;
    ConfigureRunner(testCommand, ref devTestRunner);
    return devTestRunner;
  }

  /// <summary>
  /// Implemented by the repo's own tools/dev-cli to set the runner for this run, usually a
  /// <c>JaribuDevTestRunner</c> pointed at the repo's suite runfile.
  /// </summary>
  static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner);
}
