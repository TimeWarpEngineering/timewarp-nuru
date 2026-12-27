#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools

#region Purpose
// Legacy entry point for the REPL tests that delegates to the official CI runner, tests/ci-tests/run-ci-
// tests.cs.
#endregion

#region Design
// The runner itself is a legacy entry point that delegates to the official CI runner.
// Prefer: dotnet run tests/ci-tests/run-ci-tests.cs
// REPL tests were folded into tests/timewarp-nuru-tests/; the old repl-tests tree is gone.
#endregion

using TimeWarp.Amuru;
using TimeWarp.Terminal;

string scriptsDir = AppContext.GetData("EntryPointFileDirectoryPath") as string
  ?? Environment.CurrentDirectory;
string testsRoot = Path.GetFullPath(Path.Combine(scriptsDir, ".."));
string repoRoot = Path.GetFullPath(Path.Combine(testsRoot, ".."));
string ciTestRunner = Path.Combine(testsRoot, "ci-tests", "run-ci-tests.cs");

await Terminal.WriteLineAsync("Delegating to tests/ci-tests/run-ci-tests.cs (official CI runner)...");
await Terminal.WriteLineAsync();

return await DotNet.Run()
  .WithTarget(RunTarget.File(ciTestRunner))
  .WithArguments([.. args])
  .WithWorkingDirectory(repoRoot)
  .WithNoValidation()
  .RunAsync();
