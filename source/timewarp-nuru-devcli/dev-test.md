# Running tests (`dev test`)

Part of [TimeWarp.Nuru.DevCli](readme.md).

DevCli ships one `test` command so every repo that opts in has the same contract:

```bash
dev test                                   # the repo's full suite
dev test tests/a.cs tests/b.cs             # only these files, each alone, in order
dev test tests/a.cs --filter-tag ci        # selection options apply to files and to the full suite
dev test --filter-tag ci --filter-tag smoke --exclude-tag slow
```

- **Named files** run one at a time, in the order given, never in parallel (runfiles that share
  projects would hit MSB3026 file locks). Every file runs even after one fails. Each gets a
  `PASS` or `FAIL` line with its wall time, then a `dev test: N passed, M failed` summary that
  lists the failed files again. The exit code is 1 when any file failed.
- **A missing file** stops the run before anything starts, and the message names it.
- **No files** runs the full suite, and its exit code is the result.

## Selection options

The names and meanings are Jaribu's, so nothing is translated:

| Option | Meaning |
|--------|---------|
| `--filter <expr>` | The framework's own filter expression (Jaribu: the MTP `--filter`) |
| `--filter-tag <tag>` | Run tests that carry any of these tags. Repeat it: `--filter-tag ci --filter-tag smoke` |
| `--exclude-tag <tag>` | Skip tests that carry any of these tags. Repeats like `--filter-tag` |
| `--filter-class <text>` | Run classes whose full name contains this text |
| `--filter-method <text>` | Run methods whose name contains this text |

Each option takes one value, and every other word is a file, so files and options mix in any
order.

**A runner that cannot honour an option refuses the run.** Each runner declares the options it
supports. When a run passes any other, `dev test` names the option and the runner, prints what
the runner does support, runs nothing and exits 1. It never drops the option and runs
everything.

## Opting in

The command is not compiled by the package's build props: most repos had their own `test` route
when it shipped, and two endpoints cannot own one route. To opt in, delete your own
`TestCommand` (it is in the `DevCli` namespace too) and add to your `tools/dev-cli` project:

```xml
<ItemGroup>
  <!-- The shared `dev test` command and its runner seam -->
  <Compile Include="$(NuruDevCliContentDirectory)test/*.cs" />
  <!-- The ready-made Jaribu runner, when the repo's tests are Jaribu runfiles -->
  <Compile Include="$(NuruDevCliContentDirectory)test-runners/jaribu-dev-test-runner.cs" />
</ItemGroup>
```

The Jaribu runner is a separate file because a repo that does not construct it would fail
CA1812 on an internal class it never uses.

## Registering the runner

The package owns the route and its options. How a file and the full suite run is the repo's.
Implement the `ConfigureRunner` partial method once in your `tools/dev-cli`:

```csharp
namespace DevCli;

internal static partial class DevTestRunners
{
  static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner) =>
    devTestRunner = new JaribuDevTestRunner("tests/run-tests.cs");
}
```

With no runner registered, `dev test` says so and exits 1. There is no default runner: not every
repo uses Jaribu.

### The Jaribu runner

`JaribuDevTestRunner(suiteRunfile, environment, configuration)` runs both named files and the
suite runfile from the repo root with `dotnet run --configuration Release --no-cache --file`.
The optional `configuration` defaults to Release to match `dev build`. Pass
`configuration: "Debug"` when registering a runner that needs Debug. The runner bypasses
the SDK runfile cache so edits to projects referenced through `Directory.Build.props`
reach the tests. The optional `environment` applies to every run it starts.

In runfile mode (`return await RunAllTests();`) Jaribu reads its tag filters from
`JARIBU_FILTER_TAG` and `JARIBU_EXCLUDE_TAG`. Those reach a multi-mode suite and the runfiles it
starts, so the runner supports `--filter-tag` and `--exclude-tag` and maps them to those comma
lists. A tag that contains a comma is refused. `--filter`, `--filter-class` and `--filter-method`
are Jaribu's MTP adapter options (`dotnet test`), which `RunAllTests` does not read, so this
runner refuses them. A tag option you do not pass leaves the variable as the environment has it,
so a CI leg's `JARIBU_FILTER_TAG` still applies.

Jaribu fails a standalone run whose tag filter runs no test, even with `allowEmpty`. A named file
with no test carrying the tag therefore fails.

### dotnet test

For a solution using Jaribu on Microsoft.Testing.Platform, remove the local test
route, keep the shared `test/*.cs` include above and replace the Jaribu runfile
runner include with this one.

```xml
<Compile Include="$(NuruDevCliContentDirectory)test-runners/dotnet-dev-test-runner.cs" />
```

Register this runner in place of the runfile registration.

```csharp
namespace DevCli;

internal static partial class DevTestRunners
{
  static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner) =>
    devTestRunner = new DotNetDevTestRunner();
}
```

Reinstall the CLI. Run `dev test` for the Release suite at the repository root or
`dev test --filter-class Example.LoginTests` for a class. Use a unique full name
because Jaribu matches substrings. The runner forwards `-- --filter-class Example.LoginTests`
to the adapter. Other selection options and source file arguments fail without
starting the suite.

### Another framework

Implement `IDevTestRunner`:

```csharp
internal sealed class XunitDevTestRunner : IDevTestRunner
{
  public string Name => "xunit";

  // Only what this runner passes through. Anything else is refused before the run.
  public DevTestOptions SupportedDevTestOptions => DevTestOptions.Filter;

  public ValueTask<int> RunSuiteAsync(DevTestContext devTestContext, CancellationToken cancellationToken) => ...;

  public ValueTask<int> RunFileAsync(string filePath, DevTestContext devTestContext, CancellationToken cancellationToken) => ...;
}
```

`DevTestContext` carries the repo root and the `DevTestSelection` (the option values). Both
methods return the exit code: 0 passed. `RunFileAsync` gets the full path of a file that exists.

## Adding your own options

`TestCommand` is partial. Add a repo's options with another partial declaration in your
`tools/dev-cli`, and read them in `ConfigureRunner`. timewarp-nuru keeps its `--phase` and
`--coverage` this way:

```csharp
// tools/dev-cli/endpoints/test-command.nuru.cs
internal sealed partial class TestCommand
{
  [Option("phase", "p", Description = "Full suite phase: all (default), multi, or standalone")]
  public string? Phase { get; set; }

  [Option("coverage", Description = "Collect a Cobertura report in artifacts/coverage")]
  public bool Coverage { get; set; }
}

// tools/dev-cli/services/nuru-dev-test-runner.cs
internal static partial class DevTestRunners
{
  static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner) =>
    devTestRunner = NuruDevTestRunner.Create(testCommand);   // picks the suite runfile and environment
}
```

`ConfigureRunner` may throw to refuse a combination the repo cannot run. Nuru throws for
`--phase` or `--coverage` with named files, since both pick how the full suite runs.

A caller in the same dev CLI (a `workflow` command) can run `new TestCommand.Handler(terminal)`
directly. The handler sets `Environment.ExitCode` on failure and does not throw, like `dev audit`
and `dev doctor`; check the exit code after the call.
