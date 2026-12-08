#region Purpose
// Nuru's own options on the shared `dev test` command (kanban task 614): --phase and --coverage.
#endregion
#region Design
// TestCommand, its route, the file arguments and the selection options come from DevCli
// (source/timewarp-nuru-devcli/content/any/test/test-command.cs). This partial adds the two
// options Nuru had before the shared command. NuruDevTestRunner reads them when it builds
// the runner (nuru-dev-test-runner.cs).
//
// --phase multi runs only the multi-mode assembly; --phase standalone runs only the files
// that cannot run in it. CI runs the two as parallel jobs (task 538). --coverage (on by
// default under GitHub Actions through `dev workflow`) asks Jaribu's runfile coverage mode for
// a Cobertura report (task 574). Both pick how the full suite runs, so neither applies to
// named files.
#endregion

namespace DevCli;

internal sealed partial class TestCommand
{
  [Option("phase", "p", Description = "Full suite phase: all (default), multi, or standalone")]
  public string? Phase { get; set; }

  [Option("coverage", Description = "Collect a Cobertura report in artifacts/coverage through Jaribu runfile coverage (needs dotnet-coverage)")]
  public bool Coverage { get; set; }
}
