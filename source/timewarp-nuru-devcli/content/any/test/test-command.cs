#region Purpose
// `dev test`: runs the repo's full suite, or only the named test files one at a time, with
// Jaribu's selection options (kanban task 614).
#endregion
#region Design
// The route and its options live here, so every repo that opts in has the same contract:
//   dev test                                     full suite
//   dev test a.cs b.cs                           only these files, in order, one at a time
//   dev test a.cs --filter-tag ci --exclude-tag slow
// --filter-tag and --exclude-tag repeat: --filter-tag a --filter-tag b. Each one takes one
// value, and other words are files, so files and options mix in any order.
//
// TestCommand is partial. A repo adds its own options in its tools/dev-cli with another
// partial declaration of this class (nuru adds --phase and --coverage), and reads them in
// DevTestRunners.ConfigureRunner. The Nuru generator collects [Option] properties from every
// part.
//
// This file is not compiled by the package's build props: about every TimeWarp repo had its
// own `test` route when this shipped, and two endpoints cannot own one route. A repo opts in
// by deleting its own and compiling content/any/test/*.cs (readme, `dev test`). How tests
// run is the repo's runner; DevTestSession does the rest. A failure sets the exit code; it
// does not throw, like `dev audit` and `dev doctor`.
#endregion

namespace DevCli;

/// <summary>
/// Run the repo's tests: the full suite, or only the named files.
/// </summary>
[NuruRoute("test", Description = "Run the full test suite, or only the named test files one at a time")]
internal sealed partial class TestCommand : ICommand<Unit>
{
  [Parameter(IsCatchAll = true, Description = "Test files to run, each alone, in order (none runs the full suite)")]
  public string[]? Files { get; set; }

  [Option("filter", Description = "The framework's filter expression (Jaribu: the MTP --filter)")]
  public string? Filter { get; set; }

  [Option("filter-tag", IsRepeated = true, Description = "Run tests that carry any of these tags (repeat for more)")]
  public IReadOnlyList<string> FilterTags { get; set; } = [];

  [Option("exclude-tag", IsRepeated = true, Description = "Skip tests that carry any of these tags (repeat for more)")]
  public IReadOnlyList<string> ExcludeTags { get; set; } = [];

  [Option("filter-class", Description = "Run test classes whose full name contains this text")]
  public string? FilterClass { get; set; }

  [Option("filter-method", Description = "Run test methods whose name contains this text")]
  public string? FilterMethod { get; set; }

  /// <summary>The selection options this command carries.</summary>
  public DevTestSelection DevTestSelection => DevTestSelection.Create(Filter, FilterTags, ExcludeTags, FilterClass, FilterMethod);

  internal sealed class Handler : IRequestHandler<TestCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(TestCommand testCommand, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(testCommand);

      DevTestContext devTestContext = new(Git.FindRoot() ?? Environment.CurrentDirectory, testCommand.DevTestSelection);
      int exitCode = await DevTestSession
        .RunAsync(DevTestRunners.For(testCommand), testCommand.Files ?? [], devTestContext, Terminal, cancellationToken)
        .ConfigureAwait(false);

      if (exitCode != 0)
      {
        Environment.ExitCode = exitCode;
      }

      return Unit.Value;
    }
  }
}
