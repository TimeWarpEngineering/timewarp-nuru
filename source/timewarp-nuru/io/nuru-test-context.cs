#region Purpose
// Ambient context that lets a test harness take over NuruApp execution for runfile tests.
#endregion

#region Design
// State is AsyncLocal so it flows with the async execution context instead of being
// process-global. The re-entry flag exists so a runner that calls app.RunAsync per scenario executes
// normally rather than re-invoking the runner recursively.
// The TestRunner delegate receives the fully configured NuruApp and is invoked once per execution; calls to
// RunAsync from inside it run normally so one harness can run many scenarios. Set it from a
// [ModuleInitializer] in a file included through Directory.Build.props, and capture output per scenario with
// TestTerminalContext. Reset exists for tests of the test infrastructure itself.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): TryExecuteTestRunner (internal) and Reset have no caller anywhere in
//     source, tests or the generator, yet the docs say NuruApp.RunAsync hands control to the
//     TestRunner. Is the hook dead after the interceptor-based RunAsync, or wired by something
//     not found by grep?
#endregion

namespace TimeWarp.Nuru;

public static class NuruTestContext
{
  private static readonly AsyncLocal<Func<NuruApp, Task<int>>?> TestRunnerContext = new();
  private static readonly AsyncLocal<bool> IsExecutingTests = new();

  public static Func<NuruApp, Task<int>>? TestRunner
  {
    get => TestRunnerContext.Value;
    set => TestRunnerContext.Value = value;
  }

  public static bool HasTestRunner => TestRunnerContext.Value is not null;

  internal static bool TryExecuteTestRunner(NuruApp app, out Task<int> exitCode)
  {
    if (TestRunnerContext.Value is null)
    {
      exitCode = Task.FromResult(0);
      return false;
    }

    if (IsExecutingTests.Value)
    {
      exitCode = Task.FromResult(0);
      return false;
    }

    IsExecutingTests.Value = true;
    exitCode = TestRunnerContext.Value(app);
    return true;
  }

  internal static void Reset()
  {
    TestRunnerContext.Value = null;
    IsExecutingTests.Value = false;
  }
}
