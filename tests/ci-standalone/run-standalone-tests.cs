#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools

#region Purpose
// Standalone CI test phase: runs each test file that cannot be compiled into the JARIBU_MULTI assembly as
// its own dotnet run.
// Run by tests/ci-tests/run-ci-tests.cs after the multi-mode phase, and as its own CI job; kept outside
// tests/ci-tests so that directory's props do not pull every test file into this compile (task 538).
// JARIBU_COVERAGE=1 runs it inside one dotnet-coverage collection (task 574).
#endregion

#region Design
// Each child needs its own --no-cache so it copies the rebuilt Debug assemblies referenced through
// tests/Directory.Build.props even when the test file itself has not changed.
// Runner progress is process stdout because RS0030 bans System.Console in app code.
// CiTestExcludes in ci-tests/Directory.Build.props supplies every standalone-only file.
// The extra files below also run in multi mode but gate individual cases behind #if !JARIBU_MULTI.
// With JARIBU_COVERAGE=1 this runner relaunches itself under dotnet-coverage before any child starts, so every per-file
// dotnet run is profiled by that one collection. It registers no test classes, hence allowEmpty. The relaunched child
// has JARIBU_COVERAGE_ACTIVE=1 and skips the relaunch.
// The shared ProjectReferences are built once (Debug, serially) so the parallel dotnet run invocations do not race on
// the same obj/bin outputs.
// generator-75 references the daemon and MCP host packages.
// Run the Linux PTY driver after the parallel children so it can rebuild project references safely.
#endregion

using System.Xml.Linq;
using TimeWarp.Amuru;

#pragma warning disable RS0030

string? coverageRequested = Environment.GetEnvironmentVariable(RunfileCoverageOptions.VariableName);
if
(
  (coverageRequested == "1" || string.Equals(coverageRequested, "true", StringComparison.OrdinalIgnoreCase)) &&
  Environment.GetEnvironmentVariable(RunfileCoverageOptions.ActiveVariableName) != "1"
)
{
  return await RunAllTests(allowEmpty: true);
}

string ciDir = AppContext.GetData("EntryPointFileDirectoryPath") as string ?? ".";
string propsDirectory = Path.GetFullPath(Path.Combine(ciDir, "..", "ci-tests"));
XDocument propsXDocument = XDocument.Load(Path.Combine(propsDirectory, "Directory.Build.props"));
string[] standaloneTests =
[
  .. propsXDocument.Descendants("CiTestExcludes")
    .Select(xElement => Path.GetFullPath(xElement.Attribute("Include")!.Value, propsDirectory)),
  Path.Combine(ciDir, "..", "timewarp-nuru-tests", "devcli", "release-03-target-attestation.cs"),
  Path.Combine(ciDir, "..", "timewarp-nuru-tests", "generator", "generator-19-group-filtering.cs"),
  Path.Combine(ciDir, "..", "timewarp-nuru-tests", "generator", "generator-20-parameterized-service-constructor.cs"),
  Path.Combine(ciDir, "..", "timewarp-nuru-tests", "repl", "repl-04-history-persistence.cs"),
  Path.Combine(ciDir, "..", "timewarp-nuru-tests", "routing", "routing-37-unknown-options.cs"),
  Path.Combine(ciDir, "..", "timewarp-nuru-tests", "auto", "operation-endpoint-dispatch.cs"),
  Path.Combine(ciDir, "..", "timewarp-nuru-daemon-tests", "daemon-02-forwarding.cs"),
];

int parallelism = Math.Max(1, Environment.ProcessorCount);
WriteLine();
WriteLine($"Standalone tests: {standaloneTests.Length} files, parallelism {parallelism}");

string ciRepoRoot = Path.GetFullPath(Path.Combine(ciDir, "..", ".."));
string[] sharedProjects =
[
  "source/timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj",
  "source/timewarp-nuru-build/timewarp-nuru-build.csproj",
  "source/timewarp-nuru/timewarp-nuru.csproj",
  "source/timewarp-nuru-daemon/timewarp-nuru-daemon.csproj",
  "source/timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj"
];

foreach (string sharedProject in sharedProjects)
{
  CommandOutput sharedBuildCommandOutput = await DotNet.Build(Path.Combine(ciRepoRoot, sharedProject))
    .WithConfiguration("Debug")
    .WithVerbosity(Verbosity.Quiet)
    .WithNoValidation()
    .CaptureAsync();
  if (sharedBuildCommandOutput.ExitCode != 0)
  {
    WriteLine(sharedBuildCommandOutput.Stdout);
    WriteLine(sharedBuildCommandOutput.Stderr);
    WriteLine($"❌ Shared project build failed: {sharedProject}");
    return 1;
  }
}

int standaloneFailures = 0;
object writeLock = new();
Stopwatch standaloneExecuteStopwatch = Stopwatch.StartNew();
await Parallel.ForEachAsync
(
  standaloneTests,
  new ParallelOptions { MaxDegreeOfParallelism = parallelism },
  async (testFile, cancellationToken) =>
  {
    string fullPath = Path.GetFullPath(testFile);
    string name = Path.GetFileName(fullPath);
    CommandOutput commandOutput = await DotNet.Run()
      .WithNoCache()
      .WithTarget(RunTarget.File(fullPath))
      .WithProperty("BuildProjectReferences", "false")
      .WithWorkingDirectory(Path.GetDirectoryName(fullPath)!)
      .WithEnvironmentVariable("DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER", "1")
      .WithNoValidation()
      .CaptureAsync(cancellationToken);

    lock (writeLock)
    {
      WriteLine();
      WriteLine($"Running standalone: {name}");
      WriteLine(commandOutput.Stdout);
      if (commandOutput.ExitCode != 0)
      {
        standaloneFailures++;
        WriteLine(commandOutput.Stderr);
        WriteLine($"❌ {name} failed with exit code {commandOutput.ExitCode}");
      }
    }
  }
);
if (OperatingSystem.IsLinux())
{
  string script = Path.Combine(ciDir, "linux-shortcuts-pty.cs");
  WriteLine($"Running standalone: {Path.GetFileName(script)}");
  CommandOutput commandOutput = await DotNet.Run()
    .WithNoCache()
    .WithTarget(RunTarget.File(script))
    .WithNoValidation()
    .CaptureAsync();
  WriteLine(commandOutput.Stdout);
  if (commandOutput.ExitCode != 0)
  {
    standaloneFailures++;
    WriteLine(commandOutput.Stderr);
    WriteLine($"❌ {Path.GetFileName(script)} failed with exit code {commandOutput.ExitCode}");
  }
}

standaloneExecuteStopwatch.Stop();
WriteLine
(
  $"Standalone finished in {standaloneExecuteStopwatch.Elapsed.TotalSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}s ({standaloneFailures} failed)"
);

return standaloneFailures > 0 ? 1 : 0;
